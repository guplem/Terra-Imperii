using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Orders;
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

    /// <summary>A hunt goes on so much farther than it begins, in millimetres.</summary>
    private const int Longer = 50_000;

    /// <summary>A hunter goes home with so many small animals.</summary>
    private const int MostSmall = 4;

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
        if (IsTooFar(world, person, errand, herd))
        {
            return null;
        }
        var animal = Herds.Numbers(herd).Where(number => !Herds.IsYoung(herd, number) && ways.CanReach(world, Cell.Of(at), Cell.Of(Herds.Spot(herd, number, world.Now))))
            .Select(number => (int?)number).MinBy(number => Herds.Apart(Herds.Spot(herd, number!.Value, world.Now), at));
        if (animal is null)
        {
            // They all stand across the water. Some moments later, another one can be on this side.
            return ways.CanReach(world, Cell.Of(at), Cell.Of(Herds.At(herd, world.Now))) ? Act.Wait(World.TicksPerSecond) : null;
        }
        var throwing = Act.Throw(target, animal.Value);
        // The animals take some steps while the arm goes back.
        var spot = Herds.Spot(herd, animal.Value, world.Now + HuntRules.ThrowTicks);
        if (HuntRules.Check(world, person, throwing, at) == Refusal.None && Reach.Near(spot, at, herd.Life.Cast))
        {
            return throwing;
        }
        return Approach(world, ways, at, spot, Reach.Near(at, spot, Look) ? herd.Life.Cast - Nearer : Look - Nearer);
    }

    // The herd ran away from the hunters of a camp or of a family. They go home, and look which one is near now. The player can send somebody farther.
    private static bool IsTooFar(World world, Entity person, Errand errand, WildHerd herd) => errand.ForHome != 0
        ? !world.TryGet<Building>(new(errand.ForHome), out var home) || !Reach.Near(Herds.At(herd, world.Now), home.Middle, HuntRules.Near)
        : !Sent.Is(world, person) && world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var camp) && camp.Role == Role.Hunt
        && !Reach.Near(Herds.At(herd, world.Now), camp.Middle, HuntRules.Near + Longer);

    /// <summary>The hands have room for one more animal of this herd.</summary>
    internal static bool HasRoom(World world, Entity person, Hands hands, WildHerd herd) =>
        (!herd.Life.IsSmall || hands.Holds(Good.Meat) < MostSmall * herd.Life.Meat) &&
        hands.Room(Good.Meat, Body.MostWeight(world.Get<Citizen>(person), world.Now)) >= herd.Life.Meat;

    // The spear first, and then the animal. Both lie near each other.
    internal static Act? Collect(World world, Ways ways, Entity person)
    {
        if (Shots.ToFetch(world, ways, person) is not { } shot)
        {
            return null;
        }
        var spear = world.TryGet<FlyingSpear>(shot, out var flying) ? flying : null;
        var rest = (spear?.Lands ?? world.Get<Prey>(shot).Falls) + AfterThrow - world.Now;
        var pile = world.Get<Pile>(shot);
        return rest > 0 ? Act.Wait((int)rest) : ErrandSteps.GoTo(world, ways, person, shot) ?? Act.Take(shot, pile.Good, pile.Amount);
    }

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
