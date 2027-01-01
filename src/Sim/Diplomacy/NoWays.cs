using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Notices;

namespace Terra.Sim.Diplomacy;

/// <summary>Somebody does not reach the other city, or not the own one. No journey of ours ends without a word.</summary>
internal static class NoWays
{
    /// <summary>The journey ends here. Who is free again looks for food and water, and comes home when the way is open.</summary>
    public static void End(World world, Entity person, Journey journey)
    {
        world.Remove<Journey>(person);
        world.Remove<Lookout>(person);
        if (journey.Stage == Stage.Return)
        {
            Tell(world, NoticeKind.NoWayHome, person, journey);
        }
    }

    /// <summary>The player reads it. Who only looks has no other city.</summary>
    public static void Tell(World world, NoticeKind kind, Entity person, Journey journey)
    {
        if (Ownership.Of(world, person) is Ownership.FirstCity and var city && journey.Purpose != Purpose.Look)
        {
            News.Report(world, kind, Severity.Warning, world.Get<Position>(person), person.Id, city: city, neighbor: journey.Host);
        }
    }
}
