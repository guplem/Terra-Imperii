using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Pastimes;

/// <summary>
/// Children run around a place, each one in an own lane, and then they jump for joy. The lanes are so far apart that no
/// child runs through another one.
/// </summary>
internal static class Game
{
    /// <summary>The most children in one game.</summary>
    public const int Lanes = 3;

    /// <summary>The ticks of one game: some rounds, and the jumps at its end.</summary>
    public const int Ticks = 170;

    private const int Jumps = 48;
    private const int FirstLane = 800;
    private const int NextLane = 700;

    // Twelve points of a circle, in thousandths.
    private static readonly (int X, int Z)[] Circle =
    [
        (1000, 0), (866, 500), (500, 866), (0, 1000), (-500, 866), (-866, 500),
        (-1000, 0), (-866, -500), (-500, -866), (0, -1000), (500, -866), (866, -500),
    ];

    /// <summary>Where a child begins.</summary>
    public static Position Start(Position middle, int lane) => Point(middle, lane, lane * 4);

    /// <summary>
    /// The child is on the nine cells of the game, which are all free. A child that runs has no way around a wall or
    /// water, so it walks until here.
    /// </summary>
    public static bool IsOnField(Position at, Position middle)
    {
        var (here, game) = (Cell.Of(at), Cell.Of(middle));
        return Math.Abs(here.C - game.C) <= 1 && Math.Abs(here.R - game.R) <= 1;
    }

    /// <summary>One tick. A child runs a quarter faster than it walks.</summary>
    public static void Run(World world, Entity child, Position middle, long left)
    {
        if (left <= Jumps)
        {
            return;
        }
        var lane = world.TryGet<Visit>(child, out var visit) ? visit.Number : 0;
        var from = world.Get<Position>(child);
        var to = Point(middle, lane, Nearest(from, middle, lane) + 1);
        var pace = Body.Pace(world.Get<Citizen>(child), world.Get<Hands>(child), world.Now) * 5 / 4;
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = Math.Max(1, WholeMath.Root((dx * dx) + (dz * dz)));
        world.Set(child, length <= pace ? to : new Position(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length)));
    }

    private static Position Point(Position middle, int lane, int number)
    {
        var (x, z) = Circle[number % Circle.Length];
        var radius = FirstLane + (lane * NextLane);
        return new(middle.X + (x * radius / 1_000), middle.Z + (z * radius / 1_000));
    }

    private static int Nearest(Position from, Position middle, int lane)
    {
        var (best, nearest) = (0, long.MaxValue);
        for (var i = 0; i < Circle.Length; i++)
        {
            var point = Point(middle, lane, i);
            long dx = point.X - from.X;
            long dz = point.Z - from.Z;
            if ((dx * dx) + (dz * dz) < nearest)
            {
                (best, nearest) = (i, (dx * dx) + (dz * dz));
            }
        }
        return best;
    }
}
