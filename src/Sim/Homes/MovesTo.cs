using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Living;

namespace Terra.Sim.Homes;

/// <summary>
/// The better home of these people stands at another place, because the street has no room for it. They live here until it is ready. Then
/// they go there at once, and people take this one down. So nobody waits outside, and no newcomer takes the beds first.
/// </summary>
/// <param name="Next">The home that comes, exactly as the city ordered it.</param>
public sealed record MovesTo(Building Next)
{
    /// <summary>A building is ready. When it is the home that somebody waits for, they move.</summary>
    internal static void Open(World world, Entity ready)
    {
        if (world.All<MovesTo>().Count == 0 || world.Get<Building>(ready) is not { Kind.Home: not null } home)
        {
            return;
        }
        foreach (var (old, move) in world.All<MovesTo>().Where(item => item.Component.Next == home).ToArray())
        {
            world.Remove<MovesTo>(old);
            if (Demolishing.Start(world, old, null) != Refusal.None)
            {
                continue;
            }
            foreach (var (person, _) in world.All<Resident>().Where(item => item.Component.Home == old.Id).ToArray())
            {
                world.Set(person, new Resident(ready.Id));
            }
            Moves.Hand(world, old, ready);
        }
    }
}
