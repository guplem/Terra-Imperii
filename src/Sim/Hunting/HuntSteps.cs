using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Hunting;

/// <summary>The small actions of a hunt: go near, throw, fetch the spear, and take up the animal.</summary>
internal static class HuntSteps
{
    /// <summary>The arm follows the spear for a moment.</summary>
    private const int AfterThrow = 4;

    /// <summary>So much nearer than the longest throw, because the animals take some steps meanwhile.</summary>
    private const int Nearer = 2_500;

    /// <summary>From farther away, the hunter first comes near and then looks where they stand now.</summary>
    private const int Look = 32_000;

    /// <summary>Tries around the animal, in degrees from the side of the hunter.</summary>
    private static readonly int[] Sides = [0, 30, 330, 60, 300, 100, 260, 140, 220, 180];

    /// <summary>The next action, or null when the hunt is over.</summary>
    public static Act? Next(World world, Ways ways, Entity person, Errand errand, Hands hands)
    {
        if (errand.From != 0)
        {
            // The spear is in the hand, so nothing in the store waits for this hunter any more.
            world.Set(person, errand with { From = 0 });
        }
        var target = new Entity(errand.To);
        if (!world.TryGet<WildHerd>(target, out var herd) || Herds.Spare(herd) == 0 || !HasRoom(world, person, hands, herd) || (!HuntRules.HasSpear(hands) && !herd.Life.IsSmall))
        {
            return null;
        }
        var at = world.Get<Position>(person);
        if (herd.IsRunning(world.Now))
        {
            return Act.Wait(World.TicksPerSecond);
        }
        var animal = Herds.Nearest(herd, at, world.Now, onlyGrown: true);
        var throwing = Act.Throw(target, animal);
        if (HuntRules.Check(world, person, throwing, at) == Refusal.None)
        {
            return throwing;
        }
        var spot = Herds.Spot(herd, animal, world.Now);
        return Approach(world, ways, at, spot, Reach.Near(at, spot, Look) ? herd.Life.Cast - Nearer : Look - Nearer);
    }

    /// <summary>The hands have room for one more animal of this herd.</summary>
    internal static bool HasRoom(World world, Entity person, Hands hands, WildHerd herd) =>
        hands.Room(Good.Meat, Body.MostWeight(world.Get<Citizen>(person), world.Now)) >= herd.Life.Meat;

    // The spear first, and then the animal. Both lie near each other.
    internal static Act? Collect(World world, Ways ways, Entity person, Hands hands)
    {
        if (Shots.SpearOf(world, person) is { } spear)
        {
            var lands = world.Get<FlyingSpear>(spear).Lands + AfterThrow - world.Now;
            if (lands > 0)
            {
                return Act.Wait((int)lands);
            }
            if (hands.Tool == Good.None && CanReach(world, ways, person, spear))
            {
                return ErrandSteps.GoTo(world, ways, person, spear) ?? Act.Take(spear, world.Get<Pile>(spear).Good, 1);
            }
        }
        return Shots.PreyOf(world, person) is { } prey && world.Get<Prey>(prey).Falls is var falls && CanReach(world, ways, person, prey) && ActionRules.Units(world, person, Act.Take(prey, Good.Meat, int.MaxValue)) > 0
            ? falls + AfterThrow > world.Now ? Act.Wait((int)(falls + AfterThrow - world.Now))
            : ErrandSteps.GoTo(world, ways, person, prey) ?? Act.Take(prey, Good.Meat, world.Get<Pile>(prey).Amount)
            : null;
    }

    private static bool CanReach(World world, Ways ways, Entity person, Entity pile) =>
        ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, pile));

    // A place at this distance from the animal, on the side from which the hunter comes.
    private static Act? Approach(World world, Ways ways, Position at, Position spot, int apart)
    {
        var land = Placement.TheLand(world);
        var (x, z) = ((long)at.X - spot.X, (long)at.Z - spot.Z);
        var length = Math.Max(1, WholeMath.Root((x * x) + (z * z)));
        foreach (var side in Sides)
        {
            var (sin, cos) = ((long)Compass.Sin(side), (long)Compass.Cos(side));
            var to = new Position(
                spot.X + (int)(((x * cos) - (z * sin)) / Compass.One * apart / length), spot.Z + (int)(((x * sin) + (z * cos)) / Compass.One * apart / length));
            if (to.X >= 0 && to.Z >= 0 && Cell.Of(to) is var cell && land.Has(cell) && ways.CanReach(world, Cell.Of(at), cell) && !Reach.Near(at, to, 300))
            {
                return Act.WalkTo(to);
            }
        }
        return null;
    }
}
