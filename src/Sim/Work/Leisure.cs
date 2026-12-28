using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// A person with nothing to do stands, or walks a little near the own home or the closest one. Children do this too. Who
/// waits for the goods of a site does it beside the site.
/// </summary>
internal static class Leisure
{
    private const int Around = 12_000;

    /// <summary>A corner of the square around a site is so far from it. From farther away, the person walks there first.</summary>
    private const int Far = 2 * Around;

    // Cells. Who stands nearer to an entrance is in the way of all who go in and out.
    private const int FromDoor = 2;

    // Who is in the way looks so many times for a place near the door, in millimetres to each side.
    private const int Tries = 12;
    private const int Beside = 8_000;

    public static void Start(World world, Ways ways, Entity person)
    {
        var at = world.Get<Position>(person);
        var site = Crews.SiteOf(world, person) is { } own ? world.Get<Building>(own).Entrance.Center : null;
        if (world.Random.Next(3) == 0 || (site is not null && !Reach.Near(at, site, Far)))
        {
            var center = site ?? OwnHome(world, person) ?? Home(world, Ownership.Of(world, person), at) ?? at;
            if (Walk(world, ways, person, center, Around) is { } walk)
            {
                ActionRules.Start(world, person, walk);
                return;
            }
        }
        if (Aside(world, ways, person) is { } aside)
        {
            ActionRules.Start(world, person, aside);
            return;
        }
        ActionRules.Start(world, person, Act.Wait(20 + world.Random.Next(40)));
    }

    /// <summary>
    /// Some steps away from an entrance, for a person who wants to rest there. Null when the person is not in the way.
    /// </summary>
    internal static Act? Aside(World world, Ways ways, Entity person)
    {
        var at = world.Get<Position>(person);
        if (IsBeforeDoor(world, Cell.Of(at)))
        {
            for (var i = 0; i < Tries; i++)
            {
                if (Walk(world, ways, person, at, Beside) is { } walk)
                {
                    return walk;
                }
            }
        }
        return null;
    }

    // To a random place around the middle, or null when nobody can rest there.
    private static Act? Walk(World world, Ways ways, Entity person, Position middle, int far)
    {
        var place = new Position(middle.X + world.Random.Next((2 * far) + 1) - far, middle.Z + world.Random.Next((2 * far) + 1) - far);
        return ActionRules.Check(world, person, Act.WalkTo(place)) == Refusal.None && !IsBeforeDoor(world, Cell.Of(place))
            && ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Cell.Of(place)) ? Act.WalkTo(place) : null;
    }

    private static bool IsBeforeDoor(World world, Cell at)
    {
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open && Math.Abs(building.Entrance.C - at.C) < FromDoor && Math.Abs(building.Entrance.R - at.R) < FromDoor)
            {
                return true;
            }
        }
        return false;
    }

    private static Position? OwnHome(World world, Entity person) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home)
            ? home.Entrance.Center
            : null;

    private static Position? Home(World world, int city, Position at)
    {
        Position? best = null;
        var nearest = int.MaxValue;
        foreach (var (_, building) in Ownership.All<Building>(world, city))
        {
            var home = building.Entrance.Center;
            var apart = Math.Abs(home.X - at.X) + Math.Abs(home.Z - at.Z);
            if (building.Role == Role.Home && apart < nearest)
            {
                (best, nearest) = (home, apart);
            }
        }
        return best;
    }
}
