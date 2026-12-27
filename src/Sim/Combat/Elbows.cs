using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;

namespace Terra.Sim.Combat;

/// <summary>The room between two enemies who stand. Nobody steps into the body or the shield of the other one.</summary>
public static class Elbows
{
    private const int Bodies = 700;

    /// <summary>
    /// Two shields. Each one is 0.5 m before its body, and in the eyes of the player the own one is 0.2 m farther. Also a
    /// thrust and a cut from above still meet the body from here.
    /// </summary>
    private const int Shields = 1_400;

    /// <summary>In ticks. After this time nobody goes around any more, so nobody can stay between two enemies.</summary>
    private const int LongestWayAround = 10 * World.TicksPerSecond;

    /// <summary>In millimetres from the middle of one body to the middle of the other one.</summary>
    public static int Room(World world, Entity person, Entity other)
    {
        var (mine, hands) = (world.Get<Hands>(person), world.TryGet<Hands>(other, out var known) ? known : null);
        // Who has only a tool with the shield must come nearer, or it would never hit.
        return mine.HasShield && hands is { HasShield: true } ? Math.Clamp(AttackTimes.Farthest(Weapons.Of(mine)), Bodies, Shields) : Bodies;
    }

    /// <summary>
    /// Where a short step ends: at its place, or at the edge of the room of an enemy. Someone who already stands too near
    /// can only go out.
    /// </summary>
    internal static Position Around(World world, Entity person, Position from, Position to)
    {
        // In peace this costs nothing.
        if (world.All<War>().Count == 0 && world.All<Aggressor>().Count == 0)
        {
            return to;
        }
        var city = Ownership.Of(world, person);
        foreach (var (other, _) in world.All<Hands>())
        {
            var at = world.Get<Position>(other);
            if (other == person || !Reach.Near(to, at, Shields) || !AreEnemies(world, city, person, other))
            {
                continue;
            }
            var least = Math.Min(Room(world, person, other), Aim.Apart(from, at));
            var apart = Aim.Apart(to, at);
            if (apart < least)
            {
                to = apart == 0 ? from : new(at.X + Out(to.X - at.X, least, apart), at.Z + Out(to.Z - at.Z, least, apart));
            }
        }
        return to;
    }

    /// <summary>
    /// The next place of somebody who runs. When an enemy stands in the way, the feet go around on the shorter side. The far
    /// goal says which one, so nobody goes back and forth. With no room at that side, the way goes on straight.
    /// </summary>
    internal static Position Past(World world, Entity person, Position from, Position to, Position goal, Func<Position, bool> isFree)
    {
        if (world.Now - world.Get<Flight>(person).Since > LongestWayAround || Around(world, person, from, to) == to)
        {
            return to;
        }
        var city = Ownership.Of(world, person);
        var enemy = world.All<Hands>().Where(item => item.Entity != person && AreEnemies(world, city, person, item.Entity))
            .Select(item => world.Get<Position>(item.Entity)).MinBy(at => Aim.Apart(at, from))!;
        long x = from.X - enemy.X;
        long z = from.Z - enemy.Z;
        var side = Aim.From(enemy, from).Side;
        var way = (x * (goal.Z - enemy.Z)) - (z * (goal.X - enemy.X)) >= 0 ? side : side.Back;
        var next = Around(world, person, from, way.Ahead(from, Aim.Apart(from, to)));
        return next != from && isFree(next) ? next : to;
    }

    // Who strikes in peace is an enemy only for the city of the other one.
    private static bool AreEnemies(World world, int city, Entity person, Entity other) =>
        Targets.IsEnemy(world, city, other) || Targets.IsEnemy(world, Ownership.Of(world, other), person);

    // Rounded to the outside. Else somebody who pushes would come nearer by a millimetre in each picture.
    private static int Out(long way, int least, int apart) => (int)(((way * least) + (Math.Sign(way) * (apart - 1))) / apart);
}
