using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>The last meal from the pot of a home. It is a component of the building, and the bowls lie in the <see cref="Stock"/> as stew.</summary>
/// <param name="Cooked">The tick when it was ready.</param>
/// <param name="From">The food that is in it.</param>
/// <param name="Share">The bowls for one person, so that something is left for who comes late.</param>
public sealed record Supper(long Cooked, Amounts From, int Share)
{
    /// <summary>The pot stands at the fire and stays hot for six hours of the day.</summary>
    public const int Hot = Calendar.TicksPerDay / 4;

    /// <summary>What a warm meal adds to the mood, beside the food in it.</summary>
    public static int Mood => GoodKinds.Of(Good.Stew).Meal!.Mood;

    /// <summary>There is hot food in the pot.</summary>
    public static bool IsHot(World world, Entity home) => IsWarm(world, home) && world.Get<Stock>(home).Held[Good.Stew] > 0;

    /// <summary>The same when the last bowl is in the hands of somebody.</summary>
    public static bool IsWarm(World world, Entity home) => world.TryGet<Supper>(home, out var supper) && world.Now - supper.Cooked < Hot;

    /// <summary>The food that gives the most in this pot. The body remembers it as the meal.</summary>
    internal Good Main => GoodKinds.Foods.MaxBy(food => From[food] * Needs.FoodIn(food));
}

/// <summary>Why a home cannot cook.</summary>
public enum SupperLack : byte
{
    None,

    /// <summary>The next water is too far away for a jar.</summary>
    Water,

    /// <summary>It is winter, and no log lies there.</summary>
    Fire,
    Food,
}

/// <summary>The person ate a warm meal at home.</summary>
public sealed record WarmMeal(long At)
{
    /// <summary>It is good until some hours after the next supper time.</summary>
    public const int Lasts = Calendar.TicksPerDay * 5 / 4;

    public static bool IsFelt(World world, Entity person) => world.TryGet<WarmMeal>(person, out var meal) && world.Now - meal.At < Lasts;
}

/// <summary>
/// When the keeper of a home cooks, what goes into the pot, and who waits for it. The keeper uses the free time between the work and
/// the bed, so no workplace loses an hour. Nobody waits with real hunger, and a home that lacks something eats as always.
/// </summary>
public static class Suppers
{
    /// <summary>The time at the fire.</summary>
    internal const int CookTicks = 200;

    /// <summary>A jar from farther away, in metres, is no work for an evening.</summary>
    public const int FarWater = 100;

    /// <summary>In the time of work, nobody carries a jar farther than this, in metres.</summary>
    private const int NearHome = 60;

    /// <summary>At this hour, the last families go to bed. Then nobody waits any more.</summary>
    internal const int Latest = Clock.NightStart + (Calendar.TicksPerDay * 3 / 25);

    // Somebody with no job has the pot ready when the first people come home.
    private const int FirstGuests = Clock.NightStart + 100;

    /// <summary>A person with less does not wait. It is more than the hunger that makes somebody sad.</summary>
    private const int CanWait = 250;

    /// <summary>A small hunger so long before the bed waits for the supper. Who is hungry at noon eats at noon.</summary>
    private const int SoonSupper = Clock.NightStart / 4;

    /// <summary>In the evening, somebody with less takes a place at the pot.</summary>
    internal const int TakesAPlace = 850;

    private const int Pace = 200;

    /// <summary>The pot of this evening is ready already, also when it is empty by now.</summary>
    public static bool IsDone(World world, Entity home) => world.TryGet<Supper>(home, out var supper) && world.Now - supper.Cooked < Calendar.TicksPerDay / 2;

    /// <summary>The keeper cooks tonight, or is on the way for it.</summary>
    public static bool IsPlanned(World world, Entity home)
    {
        if (IsDone(world, home) || Cooks.Of(world, home) is not { } person)
        {
            return false;
        }
        if (!world.Has<Hands>(person))
        {
            // The keeper died, and the home gets another one at the next look.
            return false;
        }
        var start = Math.Max(Clock.TimeOfDay(world.Now), world.Has<Job>(person) ? NeedPlan.Bedtime(world, person) : 0);
        return !world.Has<Controlled>(person)
            && ((world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Cook) || (HasAll(world, person, home) && start + Ticks(world, person, home) <= LatestIn(world, home)));
    }

    /// <summary>All that a pot needs lies in the home of this person, apart from the fire. The player can cook at each hour.</summary>
    public static bool CanCook(World world, Entity person, Entity home) =>
        world.TryGet<Resident>(person, out var resident) && resident.Home == home.Id && world.Has<Household>(home) && world.Get<Hands>(person).Load == Good.None
        && !IsDone(world, home) && world.Get<Stock>(home).Held[Good.Water] > 0 && Ingredients(world, home).Total > 0;

    /// <summary>What a home lacks for the next supper.</summary>
    public static SupperLack Lack(World world, Entity home)
    {
        if (!world.TryGet<Household>(home, out var household) || household.People == 0 || IsDone(world, home))
        {
            return SupperLack.None;
        }

        // The keeper can still bring the food before the evening.
        var isLate = Clock.TimeOfDay(world.Now) is > Clock.NightStart - SoonSupper / 2 and < Latest;
        return household.WaterMetres > FarWater && world.Get<Stock>(home).Held[Good.Water] == 0 ? SupperLack.Water
            : !HasFire(world, home) ? SupperLack.Fire
            : isLate && Ingredients(world, home).Total == 0 ? SupperLack.Food : SupperLack.None;
    }

    /// <summary>
    /// The hour when all of the home sit down. People go to bed one after another, so the first ones stay at the fire until the last one
    /// is free. Who works longer in warm clothes comes later.
    /// </summary>
    internal static int Call(World world, Entity home)
    {
        var last = Clock.NightStart;
        foreach (var (person, resident) in world.All<Resident>())
        {
            last = resident.Home == home.Id ? Math.Max(last, NeedPlan.BedtimeOf(person)) : last;
        }
        return last;
    }

    /// <summary>It is time for this keeper to begin with the supper.</summary>
    internal static bool Begins(World world, Entity person, bool isBedtime)
    {
        if (Cooks.HomeOf(world, person) is not { } home || IsDone(world, home) || !HasAll(world, person, home))
        {
            return false;
        }
        var ready = Clock.TimeOfDay(world.Now) + Ticks(world, person, home);
        return ready <= LatestIn(world, home) && (isBedtime || (!world.Has<Job>(person) && ready >= Math.Max(FirstGuests, Call(world, home) - CookTicks)));
    }

    /// <summary>It is late enough to put the pot on the fire. A jar can come home earlier.</summary>
    internal static bool IsHour(World world, Entity home) => Clock.TimeOfDay(world.Now) is >= FirstGuests - (2 * CookTicks) and var hour && hour <= LatestIn(world, home) + CookTicks;

    /// <summary>The same hour for one home. When only people in warm clothes could cook, their family waits longer at the fire.</summary>
    internal static int LatestIn(World world, Entity home) => Latest + (Cooks.Of(world, home) is { } cook && Cooks.WorksLonger(world, cook) ? Garment.LongerDay : 0);

    /// <summary>
    /// A keeper with a job fetches no water in a winter night. So the jar comes home after a drink of the afternoon, when the home
    /// has none, and only when the home is near.
    /// </summary>
    internal static bool NeedsAJar(World world, Entity person) => Clock.IsWinter(world.Now) && Clock.TimeOfDay(world.Now) is > Clock.NightStart / 3 and < Clock.NightStart
        && world.Has<Job>(person) && Cooks.HomeOf(world, person) is { } home && !HasWater(world, person, home) && !IsDone(world, home)
        && world.TryGet<Household>(home, out var household) && household.WaterMetres <= FarWater && HasFire(world, home) && Metres(world, person, home) <= NearHome;

    /// <summary>
    /// This person eats with the family a little later, and is not really hungry until then. At the end of the day, nobody walks to a
    /// store for bread when the pot is soon on the fire.
    /// </summary>
    public static bool Waits(World world, Entity person, Needs needs)
    {
        if (!world.TryGet<Resident>(person, out var resident) || needs is not { Health: >= 700, Sleep: >= 360, Warmth: >= 500 })
        {
            return false;
        }
        var (home, hour, bedtime) = (new Entity(resident.Home), Clock.TimeOfDay(world.Now), NeedPlan.Bedtime(world, person));
        return hour < bedtime
            ? bedtime - hour < SoonSupper && needs.Food - ((bedtime - hour) * NeedSystem.Hunger / NeedSystem.Interval) >= CanWait && (Supper.IsHot(world, home) || IsPlanned(world, home))
            : hour < LatestIn(world, home) && needs.Food >= CanWait && (Supper.IsHot(world, home) ? hour < Call(world, home) && IsExpected(world, person, home) : IsPlanned(world, home));
    }

    /// <summary>The person had no place at the pot of this evening yet.</summary>
    internal static bool IsExpected(World world, Entity person, Entity home) =>
        Supper.IsHot(world, home) && !(world.TryGet<WarmMeal>(person, out var meal) && meal.At >= world.Get<Supper>(home).Cooked);

    /// <summary>This person cooked, and somebody of the family did not eat yet. So the cook stays at the fire and goes nowhere.</summary>
    internal static bool Tends(World world, Entity person) => Cooks.HomeOf(world, person) is { } home && Supper.IsHot(world, home) && Reserved(world, person, home) > 0;

    /// <summary>The bowls of the others who did not sit at this pot yet.</summary>
    internal static int Reserved(World world, Entity person, Entity home)
    {
        var bowls = 0;
        foreach (var (other, resident) in world.All<Resident>())
        {
            if (resident.Home == home.Id && other != person && IsExpected(world, other, home) && IsHere(world, other)
                && !(world.TryGet<Errand>(other, out var errand) && errand is { Kind: ErrandKind.Eat, Good: Good.Stew }))
            {
                bowls += world.Get<Needs>(other).Appetite(Good.Stew);
            }
        }
        return bowls;
    }

    /// <summary>In winter, the fire needs a log. In the warm months, some twigs are enough for a pot, and no rule counts them.</summary>
    internal static bool HasFire(World world, Entity home) => !Clock.IsWinter(world.Now) || Hearth.HasFuel(world, home);

    internal static bool HasWater(World world, Entity person, Entity home) =>
        world.Get<Stock>(home).Held[Good.Water] > 0 || world.Get<Hands>(person).Load == Good.Water;

    /// <summary>
    /// One or two foods for the pot: first one that does not keep, then the daily food. Together they give full bowls, so no food
    /// comes from nothing and none is lost. It is empty when there is not one bowl for each person.
    /// </summary>
    internal static Amounts Ingredients(World world, Entity home)
    {
        var held = world.Get<Stock>(home).Held;
        var food = (Appetite(world, home) - held[Good.Stew]) * Needs.FoodIn(Good.Stew);
        var list = Amounts.Empty;
        foreach (var isFresh in (ReadOnlySpan<bool>)[true, false])
        {
            foreach (var good in GoodKinds.Foods)
            {
                if (good == Good.Stew || GoodKinds.Of(good).IsFresh != isFresh || Full(held[good], food, good) is not (> 0 and var units))
                {
                    continue;
                }
                (list, food) = (list.With(good, units), food - (units * Needs.FoodIn(good)));
                break;
            }
        }
        return world.TryGet<Household>(home, out var household) && Bowls(list) + held[Good.Stew] >= household.People ? list : Amounts.Empty;
    }

    internal static int Bowls(Amounts food) => (int)(Needs.FoodIn(food) / Needs.FoodIn(Good.Stew));

    /// <summary>The pot is ready. The caller looked at all that it needs.</summary>
    internal static Supper Cook(World world, Entity home, Amounts from)
    {
        var stock = world.Get<Stock>(home).Held;
        var bowls = Bowls(from);
        world.Set(home, new Stock(stock.Minus(from).With(Good.Water, -1).With(Good.Stew, bowls)));
        var people = Math.Max(1, world.Get<Household>(home).People);
        var supper = new Supper(world.Now, from, (bowls + stock[Good.Stew] + people - 1) / people);
        world.Set(home, supper);
        return supper;
    }

    /// <summary>The family is gone. Its jar of water dries out, and the food stays there for everybody, as in each empty home.</summary>
    internal static void Leave(World world, Entity home)
    {
        world.Remove<Supper>(home);
        if (Storage.Held(world, home, Good.Water) is > 0 and var jars)
        {
            Storage.Change(world, home, Good.Water, -jars);
            GoodsLog.Use(world, Cities.Ownership.Of(world, home), Good.Water, jars);
        }
    }

    // Units that fill whole bowls: two loaves are three bowls, so one loaf alone stays on the shelf. The daily food fills the pot up, so
    // it can be a little too much. That is cold food for the next morning.
    private static int Full(int held, int food, Good good)
    {
        var (each, set) = (Needs.FoodIn(good), 1);
        while (each * set % Needs.FoodIn(Good.Stew) != 0)
        {
            set++;
        }
        var wanted = Math.Max(0, food + (GoodKinds.Of(good).IsFresh ? 0 : each * set / 2)) / (each * set);
        return Math.Min(held / set, wanted) * set;
    }

    // The bowls that the family eats at sunset, or now when it is later. Who is away tonight does not count.
    private static int Appetite(World world, Entity home)
    {
        var (bowls, hunger) = (0, Math.Max(0, FirstGuests - Clock.TimeOfDay(world.Now)) * NeedSystem.Hunger / NeedSystem.Interval);
        foreach (var (person, resident) in world.All<Resident>())
        {
            if (resident.Home == home.Id && world.TryGet<Needs>(person, out var needs) && IsHere(world, person))
            {
                bowls += (Needs.Full - needs.Food + hunger) / Needs.FoodIn(Good.Stew);
            }
        }
        return bowls;
    }

    private static bool IsHere(World world, Entity person) =>
        world.Has<Needs>(person) && !world.Has<Journey>(person) && !world.Has<Duty>(person) && !world.Has<Leaving>(person);

    private static bool HasAll(World world, Entity person, Entity home) =>
        world.TryGet<Household>(home, out var household) && HasFire(world, home)
        && Ingredients(world, home).Total > 0
        && (HasWater(world, person, home) || (household.WaterMetres <= FarWater && !(Clock.IsWinter(world.Now) && world.Has<Job>(person))));

    // An estimate: to the water, home and the time at the fire.
    private static int Ticks(World world, Entity person, Entity home)
    {
        var metres = Metres(world, person, home) + (HasWater(world, person, home) ? 0 : 2L * world.Get<Household>(home).WaterMetres);
        return CookTicks + (int)(metres * 1_000 / Pace);
    }

    private static long Metres(World world, Entity person, Entity home)
    {
        var (at, door) = (world.Get<Position>(person), world.Get<Building>(home).Middle);
        long dx = at.X - door.X;
        long dz = at.Z - door.Z;
        return WholeMath.Root((dx * dx) + (dz * dz)) / 1_000;
    }
}
