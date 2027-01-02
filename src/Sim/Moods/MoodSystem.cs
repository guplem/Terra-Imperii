using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;

namespace Terra.Sim.Moods;

/// <summary>Finds the reasons of each person again. A person has a turn every 10 seconds.</summary>
public sealed class MoodSystem : ISystem
{
    internal const int Interval = 100;
    private const int IdleTime = Calendar.TicksPerDay;

    // Below these values, the need is a reason. They are lower than the values where a person looks for a remedy.
    public const int Hungry = 200;
    public const int Thirsty = 200;
    public const int Cold = 300;
    public const int Tired = 250;

    // The health falls only when a need is at zero, so a low health means days of trouble.
    private const int Ill = 700;
    private const int VeryIll = 400;

    // In metres.
    public const int NearWater = 60;
    public const int FarWater = 150;
    private const int LongWalk = 100;

    /// <summary>Less than any food or any better home.</summary>
    private const int PotAtHome = 3;
    private const int NewClothes = 4;

    public void Tick(World world)
    {
        foreach (var (person, needs) in world.All<Needs>())
        {
            if ((world.Now + person.Id) % Interval != 0 || world.Has<Leaving>(person))
            {
                continue;
            }
            var before = Mood.Of(world, person);
            var idle = IdleSince(world, person, before.IdleSince);
            var reasons = Reasons(world, person, needs, idle);
            var value = reasons.Sum(reason => reason.Value);
            var low = LowSince(world, person, before, reasons);
            world.Set(person, new Mood(value, new(reasons), low, idle));
        }
    }

    // Since when the person wants to go away, or -1. The pay is a reason of its own, and it ends as soon as the pay is good again.
    private static long LowSince(World world, Entity person, Mood before, List<MoodReason> reasons)
    {
        var (value, hadWorry) = (reasons.Sum(reason => reason.Value), world.Has<PayWorry>(person));
        var isUnpaid = Body.IsAdult(world.Get<Citizen>(person), world.Now) && FeltPay.IsUnpaid(world, person);
        var wasLow = before.ThinksOfLeaving && !hadWorry;
        var isRepaired = value < Mood.Bearable && reasons.Any(reason => reason.Cause is MoodCause.LowPay or MoodCause.LessPay) && FeltPay.IsGoodNow(world, person);
        if (isRepaired)
        {
            // People still remember the bad days, and the player repaired them already.
            value -= reasons.Where(reason => reason.Cause is MoodCause.LowPay or MoodCause.LessPay).Sum(reason => reason.Value);
        }
        var isLow = value < (wasLow && !isRepaired ? Mood.Bearable : Mood.VeryLow);
        if (isUnpaid && !isLow && !hadWorry)
        {
            world.Set(person, new PayWorry(world.Now));
        }
        else if (!isUnpaid && hadWorry)
        {
            // A mood that is very low without the pay begins its own time now.
            world.Remove<PayWorry>(person);
            return isLow ? world.Now : -1;
        }
        return !isLow && !isUnpaid ? -1 : before.LowSince >= 0 ? before.LowSince : world.Now;
    }

    private static List<MoodReason> Reasons(World world, Entity person, Needs needs, long idle)
    {
        List<MoodReason> reasons = [];
        void Add(MoodCause cause, int value) => reasons.Add(new(cause, value));

        if (needs.Food < Hungry)
        {
            Add(MoodCause.Hungry, needs.Food == 0 ? -50 : -35);
        }
        else if (GoodKinds.Of(needs.LastMeal).Meal is { } meal)
        {
            Add(meal.Cause, meal.Mood);
        }
        if (needs.Sleep < Tired)
        {
            Add(MoodCause.Tired, -6);
        }
        if (needs.Warmth < Cold)
        {
            Add(MoodCause.Cold, needs.Warmth == 0 ? -40 : -15);
        }
        if (needs.Water < Thirsty)
        {
            Add(MoodCause.Thirsty, needs.Water == 0 ? -40 : -15);
        }
        if (needs.Health < Ill)
        {
            Add(MoodCause.Ill, needs.Health < VeryIll ? -25 : -10);
        }
        AddHome(world, person, needs, Add);
        AddVisits(world, person, Add);
        AddWork(world, person, idle, Add);
        AddCoins(world, person, IsHard(world, person, reasons), Add);
        if (Garment.IsNew(world, person))
        {
            Add(MoodCause.NewClothes, NewClothes);
        }
        if (world.TryGet<Grief>(person, out var grief))
        {
            if (world.Now - grief.Since < Grief.Lasts)
            {
                Add(MoodCause.Grief, -8);
            }
            else
            {
                world.Remove<Grief>(person);
            }
        }
        // A temple does not comfort a person who freezes. So only the bad reasons count until the danger is over.
        return IsInDanger(needs) ? [.. reasons.Where(reason => reason.Value < 0)] : reasons;
    }

    private static bool IsInDanger(Needs needs) =>
        needs.Food == 0 || needs.Water == 0 || needs.Warmth == 0 || needs.Health < VeryIll;

    private static void AddHome(World world, Entity person, Needs needs, Action<MoodCause, int> add)
    {
        if (!world.TryGet<Resident>(person, out var resident)
            || !world.TryGet<Household>(new(resident.Home), out var household))
        {
            add(MoodCause.Homeless, -15);
            return;
        }
        var home = new Entity(resident.Home);
        var comfort = world.Get<Building>(home).Kind.Home!.Comfort;
        if (comfort > 0)
        {
            add(MoodCause.GoodHome, comfort);
        }
        if (world.Get<Stock>(home).Held[Good.Pot] > 0)
        {
            add(MoodCause.Pots, PotAtHome);
        }
        if (household.WaterMetres <= NearWater)
        {
            add(MoodCause.WaterNear, 10);
        }
        else if (household.WaterMetres > FarWater && needs.Water >= Thirsty)
        {
            add(MoodCause.WaterFar, -8);
        }
        if (Clock.IsWinter(world.Now) && needs.Warmth >= Cold && world.Get<Stock>(home).Held[Good.Wood] > 0)
        {
            add(MoodCause.WarmHome, 10);
        }
        if (WarmMeal.IsFelt(world, person) && needs.Food >= Hungry)
        {
            add(MoodCause.WarmMeal, Supper.Mood);
        }
        if (Table.Mood(world, home) is var foods and > 0 && needs.Food >= Hungry)
        {
            add(MoodCause.DifferentFoods, foods);
        }
        if (LivesWithFamily(world, person, resident))
        {
            add(MoodCause.WithFamily, 5);
        }
    }

    // A long way to the work, or a home that gives no joy.
    private static bool IsHard(World world, Entity person, List<MoodReason> reasons) => reasons.Any(reason => reason.Cause is MoodCause.LongWalk or MoodCause.Homeless)
        || (world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home) && home.Kind.Home is { Comfort: <= 0 });

    private static void AddCoins(World world, Entity person, bool isHard, Action<MoodCause, int> add)
    {
        foreach (var reason in CoinMood.Of(world, person, isHard))
        {
            add(reason.Cause, reason.Value);
        }
        if (Joys.Best(world, person, MoodCause.Feast) is { } feast && Joys.Value(feast, world.Now) is var joy and > 0)
        {
            add(MoodCause.Feast, joy);
        }
    }

    // A temple that nobody of the home enters gives nothing. The visit counts, and it fades.
    private static void AddVisits(World world, Entity person, Action<MoodCause, int> add)
    {
        foreach (var pastime in PastimeKinds.Of(Culture.OfThing(world, person)))
        {
            if (pastime.Cause is { } cause && Joys.Best(world, person, cause) is { } joy && Joys.Value(joy, world.Now) is var value and > 0)
            {
                add(joy.Metres > Joys.Near ? pastime.FarCause ?? cause : cause, value);
            }
        }
    }

    private static bool LivesWithFamily(World world, Entity person, Resident home)
    {
        var family = Family.Of(world, person);
        return IsHere(family.Partner) || IsHere(family.Mother) || IsHere(family.Father)
            || (world.TryGet<LivesWith>(person, out var with) && IsHere(with.Child));

        bool IsHere(int other) => other != 0 && world.TryGet<Resident>(new(other), out var its) && its == home;
    }

    private static void AddWork(World world, Entity person, long idle, Action<MoodCause, int> add)
    {
        if (world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var workplace))
        {
            // The way to a site is not the way of each day.
            if (!Crews.IsSite(world, new(job.Workplace)) && world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home))
            {
                var isLong = HomeSystem.Metres(home, workplace) > LongWalk;
                add(isLong ? MoodCause.LongWalk : MoodCause.WorkNear, isLong ? -6 : 5);
            }
        }
        else if (idle >= 0 && world.Now - idle >= IdleTime)
        {
            // The city keeps some people free on purpose. So this alone, with plain food, makes nobody leave.
            add(MoodCause.NoWork, -4);
        }
    }

    // To keep the home is work too. Nobody works at night, so the night changes nothing. The player gives work to a led person with each key.
    private static long IdleSince(World world, Entity person, long before)
    {
        var hasWork = world.Has<Job>(person) || Keepers.HomeOf(world, person) != null || world.Has<Controlled>(person) || world.Has<Duty>(person)
            || (world.TryGet<Errand>(person, out var errand) && errand.Kind < ErrandKind.Eat);
        return hasWork || !Body.IsAdult(world.Get<Citizen>(person), world.Now) ? -1
            : before < 0 && !Clock.IsNight(world.Now) ? world.Now
            : before;
    }
}
