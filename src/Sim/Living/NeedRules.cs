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
            case Deed.Drink when act.Target == 0:
                return Springs.IsWater(world, at) ? Refusal.None : Refusal.NothingThere;
            case Deed.Sleep when act.Target == 0:
                return Refusal.None;
        }
        if (!world.TryGet<Building>(target, out var building))
        {
            return Refusal.Gone;
        }
        // A guest can drink, but the beds and the fires are for the own people.
        if (act.Deed != Deed.Drink && Ownership.Of(world, target) != Ownership.Of(world, person))
        {
            return Refusal.NotOurs;
        }
        if (!Storage.IsReady(world, target))
        {
            return Refusal.NotReady;
        }
        if (act.Deed == Deed.Drink)
        {
            return building.Role != Role.Water
                ? Refusal.WrongPlace
                : Reach.At(world, at, target) ? Refusal.None : Refusal.TooFar;
        }
        if (building.Kind.Home == null || !Reach.Inside(world, at, target))
        {
            return Refusal.WrongPlace;
        }
        return act.Deed == Deed.Kindle && world.Get<Stock>(target).Held[Good.Wood] == 0
            ? Refusal.NothingThere
            : Refusal.None;
    }

    public static int Ticks(Act act) => act.Deed switch
    {
        Deed.Eat => EatTicks,
        Deed.Drink => DrinkTicks,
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
                Table.Eat(world, person, act.Good);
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
}
