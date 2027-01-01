using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.History;
using Terra.Sim.Homes;

namespace Terra.Sim.Living;

/// <summary>The rules of the actions that serve the body: eat, drink, sleep, dress and light the fire at home.</summary>
internal static class NeedRules
{
    private const int EatTicks = 60;
    private const int DrinkTicks = 40;
    private const int SleepTicks = 200;
    private const int KindleTicks = 30;
    private const int DressTicks = 40;

    /// <summary>A hot meal at the own fire is no quick bite, so the family sits there together.</summary>
    private const int SupperTicks = 240;

    /// <summary>Says if the person can do it from this place.</summary>
    public static Refusal Check(World world, Entity person, Act act, Position at)
    {
        if (!world.TryGet<Needs>(person, out var needs))
        {
            return Refusal.NotReady;
        }
        var target = new Entity(act.Target);
        switch (act.Deed)
        {
            case Deed.Eat:
                return world.Get<Hands>(person).Holds(act.Good) == 0
                    ? Refusal.HandsEmpty
                    : needs.Appetite(act.Good) > 0 && act.Amount > 0 ? Refusal.None : Refusal.NotReady;
            case Deed.Dress:
                return !GoodKinds.Of(world.Get<Hands>(person).Load).IsWorn ? Refusal.HandsEmpty
                    : Garment.IsWarm(world, person) ? Refusal.NotReady : Refusal.None;
            case Deed.Fill when world.Get<Hands>(person).Room(Good.Water, Body.MostWeight(world.Get<Citizen>(person), world.Now)) == 0:
                return Refusal.HandsFull;
            case Deed.Drink or Deed.Fill when act.Target == 0:
                return Springs.IsWater(world, at) ? Refusal.None : Refusal.NothingThere;
            case Deed.Sleep when act.Target == 0:
                return Refusal.None;
        }
        if (!world.TryGet<Building>(target, out var building))
        {
            return Refusal.Gone;
        }
        // A guest can drink, but the beds and the fires are for the own people.
        if (act.Deed is not (Deed.Drink or Deed.Fill) && Ownership.Of(world, target) != Ownership.Of(world, person))
        {
            return Refusal.NotOurs;
        }
        if (!Storage.IsReady(world, target))
        {
            return Refusal.NotReady;
        }
        if (act.Deed is Deed.Drink or Deed.Fill)
        {
            return building.Role != Role.Water
                ? Refusal.WrongPlace
                : Reach.At(world, at, target) ? Refusal.None : Refusal.TooFar;
        }
        if (building.Kind.Home == null || !Reach.Inside(world, at, target))
        {
            return Refusal.WrongPlace;
        }
        if (act.Deed == Deed.Cook)
        {
            return CheckCook(world, person, target);
        }
        return act.Deed == Deed.Kindle && world.Get<Stock>(target).Held[Good.Wood] == 0
            ? Refusal.NothingThere
            : Refusal.None;
    }

    public static int Ticks(Act act) => act.Deed switch
    {
        Deed.Eat => act.Good == Good.Stew ? SupperTicks : EatTicks,
        Deed.Drink or Deed.Fill => DrinkTicks,
        Deed.Cook => Suppers.CookTicks,
        Deed.Sleep => SleepTicks,
        Deed.Dress => DressTicks,
        _ => KindleTicks,
    };

    public static void Finish(World world, Entity person, Act act)
    {
        var needs = world.Get<Needs>(person);
        switch (act.Deed)
        {
            case Deed.Eat:
                var hands = world.Get<Hands>(person);
                var eaten = Math.Min(Math.Min(act.Amount, hands.Holds(act.Good)), needs.Appetite(act.Good));
                world.Set(person, hands.With(act.Good, -eaten));
                GoodsLog.Use(world, Ownership.Of(world, person), act.Good, eaten);
                Statistics.Add(world, Ownership.Of(world, person), act.Deed, act.Good, eaten, person);
                world.Set(person, needs with { Food = needs.Food + (eaten * Needs.FoodIn(act.Good)), LastMeal = act.Good });
                if (act.Good == Good.Stew)
                {
                    Taste(world, person, needs.LastMeal);
                    break;
                }
                Table.Eat(world, person, act.Good);
                break;
            case Deed.Fill:
                world.Set(person, world.Get<Hands>(person).With(Good.Water, 1));
                GoodsLog.Make(world, Ownership.Of(world, person), Good.Water, 1);
                break;
            case Deed.Cook:
                Cook(world, person, new(act.Target));
                break;
            case Deed.Drink:
                world.Set(person, needs with { Water = Needs.Full });
                break;
            case Deed.Dress:
                var clothes = world.Get<Hands>(person);
                world.Set(person, clothes.With(clothes.Load, -1));
                GoodsLog.Use(world, Ownership.Of(world, person), clothes.Load, 1);
                world.Set(person, new Garment(world.Now + Garment.Lasts));
                Dreams.ComeTrue(world, person);
                break;
            // The whole family comes home together. Only the first one of them puts a log on the fire.
            case Deed.Kindle when !Hearth.IsLit(world, new(act.Target)):
                Storage.Change(world, new(act.Target), Good.Wood, -1);
                GoodsLog.Use(world, Ownership.Of(world, new(act.Target)), Good.Wood, 1);
                world.Set(new(act.Target), new Hearth(world.Now + Hearth.LogTicks));
                break;
        }
    }

    private static Refusal CheckCook(World world, Entity person, Entity home) =>
        !world.TryGet<Resident>(person, out var resident) || resident.Home != home.Id || !world.Has<Household>(home) ? Refusal.WrongPlace
        : world.Get<Hands>(person).Load != Good.None ? Refusal.HandsFull
        : Suppers.IsDone(world, home) || (Clock.IsWinter(world.Now) && !Hearth.IsLit(world, home)) ? Refusal.NotReady
        : world.Get<Stock>(home).Held[Good.Water] == 0 || Suppers.Ingredients(world, home).Total == 0 ? Refusal.NothingThere : Refusal.None;

    private static void Cook(World world, Entity person, Entity home)
    {
        var (city, from) = (Ownership.Of(world, home), Suppers.Ingredients(world, home));
        Suppers.Cook(world, home, from);
        GoodsLog.Use(world, city, from.With(Good.Water, 1));
        GoodsLog.Make(world, city, Good.Stew, Suppers.Bowls(from));
        foreach (var good in GoodKinds.Foods)
        {
            Statistics.Add(world, city, Deed.Cook, good, from[good], person);
        }
    }

    // The body remembers the food that is in the bowl. Only a hot one is a warm meal. A bowl of somebody else has no known food.
    private static void Taste(World world, Entity person, Good before)
    {
        var supper = world.TryGet<Resident>(person, out var resident) && world.TryGet<Supper>(new(resident.Home), out var known) ? known : null;
        world.Set(person, world.Get<Needs>(person) with { LastMeal = supper?.Main ?? before });
        if (supper is null)
        {
            return;
        }
        foreach (var good in GoodKinds.Foods)
        {
            if (supper.From[good] > 0)
            {
                Table.Eat(world, person, good);
            }
        }
        if (world.Now - supper.Cooked < Supper.Hot)
        {
            world.Set(person, new WarmMeal(world.Now));
        }
    }
}
