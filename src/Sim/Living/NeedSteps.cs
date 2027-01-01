using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>Turns an errand for a need into small actions, like the errands of the work.</summary>
internal static class NeedSteps
{
    private const int RestTicks = 100;

    /// <summary>The next action, or null when the need is served or nothing helps.</summary>
    public static Act? Next(World world, Ways ways, Springs springs, Entity person, Errand errand)
    {
        var needs = world.Get<Needs>(person);
        var home = new Entity(errand.To);
        return errand.Kind switch
        {
            ErrandKind.Dress => Dress(world, ways, person, errand),
            ErrandKind.Eat => Eat(world, ways, person, errand, needs),
            ErrandKind.Cook => Cook(world, ways, springs, person, home),
            ErrandKind.Drink => needs.Water >= Needs.Full * 9 / 10 ? null : Drink(world, ways, springs, person, errand),
            ErrandKind.Sleep => !NeedPlan.StaysInBed(world, person, needs) ? null
                : errand.To == 0 ? Leisure.Aside(world, ways, person) ?? new Act(Deed.Sleep)
                : GoIn(world, ways, person, home) ?? Kindle(world, home) ?? new Act(Deed.Sleep, home.Id),
            _ => !NeedPlan.StaysAtTheFire(world, person, home, needs) ? null
                : GoIn(world, ways, person, home) ?? Kindle(world, home) ?? Act.Wait(RestTicks),
        };
    }

    private static Act? Eat(World world, Ways ways, Entity person, Errand errand, Needs needs)
    {
        var held = world.Get<Hands>(person).Holds(errand.Good);
        if (held > 0)
        {
            if (errand.From != 0)
            {
                // From now on, the food is only in the hands.
                world.Set(person, errand with { From = 0, Amount = held });
            }
            var meal = Math.Min(held, needs.Appetite(errand.Good));
            return meal > 0 ? new Act(Deed.Eat, 0, errand.Good, meal) : null;
        }
        if (errand.From == 0)
        {
            return null;
        }
        var from = new Entity(errand.From);
        var isHome = world.TryGet<Resident>(person, out var resident) && resident.Home == errand.From;
        return (isHome ? GoIn(world, ways, person, from) : ErrandSteps.GoTo(world, ways, person, from))
            ?? Act.Take(from, errand.Good, Money.Sales.AtShelf(world, person, from, errand.Good, errand.Amount));
    }

    // First the jar, when the home has none, and then the pot. A jar of the afternoon waits for the evening.
    private static Act? Cook(World world, Ways ways, Springs springs, Entity person, Entity home)
    {
        var load = world.Get<Hands>(person).Load;
        if (Cooks.HomeOf(world, person) != home || !Storage.IsReady(world, home) || load is not (Good.None or Good.Water) || Suppers.IsDone(world, home))
        {
            return null;
        }
        if (load == Good.Water)
        {
            return Storage.Room(world, home, Good.Water) <= 0 ? null : GoIn(world, ways, person, home) ?? Act.Put(home, Good.Water, 1);
        }
        if (Storage.Held(world, home, Good.Water) == 0)
        {
            var at = world.Get<Position>(person);
            // Who stands at the water drinks first, or the thirst comes before the meal.
            var deed = world.Get<Needs>(person).Water < Needs.Full * 9 / 10 ? Deed.Drink : Deed.Fill;
            return Springs.IsWater(world, at) ? new Act(deed)
                : springs.Nearest(world, Reach.Goal(world, home), Ownership.Of(world, person)) is not { } water ? null
                : water.Well == default ? Act.WalkTo(water.At.Center)
                : ErrandSteps.GoTo(world, ways, person, water.Well) ?? new Act(deed, water.Well.Id);
        }
        return !Suppers.IsHour(world, home) || Suppers.Ingredients(world, home).Total == 0 ? null
            : GoIn(world, ways, person, home) ?? Kindle(world, home) ?? new Act(Deed.Cook, home.Id);
    }

    private static Act? Dress(World world, Ways ways, Entity person, Errand errand)
    {
        if (GoodKinds.Of(world.Get<Hands>(person).Load).IsWorn)
        {
            return Garment.IsWarm(world, person) ? null : new Act(Deed.Dress);
        }
        var from = new Entity(errand.From);
        return errand.From == 0 ? null : ErrandSteps.GoTo(world, ways, person, from)
            ?? (Money.Sales.AtShelf(world, person, from, errand.Good, 1) > 0 ? Act.Take(from, errand.Good, 1) : null);
    }

    private static Act? Drink(World world, Ways ways, Springs springs, Entity person, Errand errand)
    {
        if (errand.To != 0)
        {
            var well = new Entity(errand.To);
            return ErrandSteps.GoTo(world, ways, person, well) ?? new Act(Deed.Drink, well.Id);
        }
        var at = world.Get<Position>(person);
        if (Springs.IsWater(world, at))
        {
            return new Act(Deed.Drink);
        }
        return springs.Nearest(world, Cell.Of(at), Ownership.Of(world, person)) is { } water && water.Well == default ? Act.WalkTo(water.At.Center) : null;
    }

    internal static Act? GoIn(World world, Ways ways, Entity person, Entity home) =>
        ErrandSteps.GoTo(world, ways, person, home)
        ?? (Reach.Inside(world, world.Get<Position>(person), home) ? null : Act.Enter(home));

    internal static Act? Kindle(World world, Entity home) =>
        Clock.IsWinter(world.Now) && !Hearth.IsLit(world, home) && world.Get<Stock>(home).Held[Good.Wood] > 0
            ? new Act(Deed.Kindle, home.Id)
            : null;
}
