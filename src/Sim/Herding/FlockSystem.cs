using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Herding;

/// <summary>Moves each flock behind its shepherd, and lets it eat and drink. In the evening it finds the way home alone.</summary>
public sealed class FlockSystem(Ways ways) : ISystem
{
    /// <summary>The ticks between two looks at the buildings and the grass.</summary>
    private const int Interval = 10;

    // In millimetres of one tick. A flock that is behind runs, so it never loses the shepherd.
    private static readonly int Pace = HerdKinds.Of(HerdType.Sheep).Pace;
    private static readonly int Run = HerdKinds.Of(HerdType.Sheep).Run;
    private const int Behind = 5_000;
    private const int FarBehind = 9_000;

    public void Tick(World world)
    {
        if (world.Now % Interval == 0)
        {
            foreach (var (entity, building) in world.All<Building>())
            {
                if (building.Role == Role.Herd && Storage.IsReady(world, entity) && !world.Has<Flock>(entity))
                {
                    // They come with half of their wool.
                    world.Set(entity, new Flock(Flocks.Sheep, building.Middle, Flocks.FullFleece / 2, world.Now, -1, 0));
                }
            }
        }
        foreach (var (fold, flock) in world.All<Flock>())
        {
            var at = Move(world, fold, flock);
            var isDay = Flocks.IsTimeToGraze(world.Now);
            if (at != flock.At || (!isDay && flock.Stop != null))
            {
                // Else the sheep would leave alone in the morning, for the place of yesterday.
                world.Set(fold, flock with { At = at, Stop = isDay ? flock.Stop : null });
            }
            else if (world.Now % Interval == 0 && isDay && !Flocks.IsHome(world, fold))
            {
                Graze(world, fold, flock);
            }
        }
    }

    private static void Graze(World world, Entity fold, Flock flock)
    {
        var cell = Cell.Of(flock.At);
        var next = IsAtRiver(world, flock) || IsAtWell(world, cell) ? flock with { DrankAt = world.Now } : flock;
        if (Pastures.IsGrass(Placement.TheLand(world), cell) && !IsField(world, flock.At))
        {
            var grown = Flocks.IsThirsty(world, next) ? Interval / 2 : Interval;
            next = next with { Fleece = Math.Min(Flocks.FullFleece, next.Fleece + grown) };
        }
        if (next != flock)
        {
            world.Set(fold, next);
        }
    }

    // The shepherd stands at the bank, and the middle of the flock is some steps behind.
    private static bool IsAtRiver(World world, Flock flock) => Springs.IsWater(world, flock.At)
        || (flock.Stop is { } stop && Reach.Near(flock.At, stop, Behind + Land.CellSize) && Springs.IsWater(world, stop));

    private static bool IsAtWell(World world, Cell cell)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            // The flock is wide, so the first sheep drink before its middle is at the well.
            if (building.Role == Role.Water && Storage.IsReady(world, entity)
                && Math.Max(Math.Abs(building.Entrance.C - cell.C), Math.Abs(building.Entrance.R - cell.R)) <= 1 + (Behind / Land.CellSize))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsField(World world, Position at)
    {
        var cell = Cell.Of(at);
        foreach (var (_, field) in world.All<Field>())
        {
            if (field.Cells.Contains(cell))
            {
                return true;
            }
        }
        return false;
    }

    private Position Move(World world, Entity fold, Flock flock)
    {
        var building = world.Get<Building>(fold);
        if (!Flocks.IsTimeToGraze(world.Now))
        {
            return GoHome(world, building, flock.At);
        }
        if (Shepherd(world, fold) is not { } person || !Reach.Near(flock.At, world.Get<Position>(person), Flocks.Call))
        {
            return flock.At;
        }
        var leader = world.Get<Position>(person);
        var isLed = world.Has<Controlled>(person);
        if (isLed && Flocks.CanShear(world, fold))
        {
            // Who comes home to shear must find the sheep there.
            return flock.At;
        }
        if (isLed && !Flocks.IsHome(world, fold) && Reach.At(world, leader, fold))
        {
            return GoHome(world, building, flock.At);
        }
        // The door of the own fold is no reason to go out: the shepherd must lead them away from it.
        if (Reach.Near(flock.At, leader, Behind) || Reach.At(world, leader, fold) || (!isLed && flock.Stop == null))
        {
            return flock.At;
        }
        // The same goal for both: then both share one map of the way.
        var goal = isLed ? Cell.Of(leader) : Cell.Of(flock.Stop!);
        return Walk(world, flock.At, goal, Reach.Near(flock.At, leader, FarBehind) ? Pace : Run);
    }

    private Position GoHome(World world, Building home, Position at) =>
        at == home.Middle ? at
        : home.Holds(at) || Cell.Of(at) == home.Entrance || Doorway.IsAt(home, at) ? Step(at, home.Middle, Pace)
        : Walk(world, at, home.Entrance, Pace);

    private static Entity? Shepherd(World world, Entity fold)
    {
        foreach (var (person, job) in world.All<Job>())
        {
            if (job.Workplace == fold.Id && world.Has<Controlled>(person))
            {
                return person;
            }
        }
        foreach (var (person, errand) in world.All<Errand>())
        {
            if (errand.Kind == ErrandKind.Herd && errand.To == fold.Id && !world.Has<Controlled>(person))
            {
                return person;
            }
        }
        return null;
    }

    private Position Walk(World world, Position from, Cell goal, int pace)
    {
        var here = Cell.Of(from);
        if (here == goal || !ways.CanReach(world, here, goal))
        {
            return from;
        }
        // A road makes the shepherd faster, so it must do the same for the sheep.
        var cost = ways.Cost(world, here) is var ground and > 0 ? Math.Clamp(ground, CostMap.Flat / 2, CostMap.Flat) : CostMap.Flat;
        return Step(from, ways.Next(world, here, goal).Center, pace * CostMap.Flat / cost);
    }

    private static Position Step(Position from, Position to, int pace)
    {
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        return length <= pace ? to : new(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length));
    }
}
