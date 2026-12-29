using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>Finds the person who goes.</summary>
public static class Envoys
{
    // In kilograms.
    private const int Strong = 40;
    private const int Weak = 15;

    /// <summary>Somebody can carry goods to another city now. At night, most people are tired.</summary>
    public static bool CanGo(World world, int city) => Find(world, city) != null;

    /// <summary>A healthy, rested adult with free hands goes. It is false when nobody can go now.</summary>
    internal static bool Send(World world, int city, Journey journey, Lookout? lookout = null)
    {
        if (Find(world, city, journey) is not { } person)
        {
            return false;
        }
        Leave(world, person, journey);
        if (lookout != null)
        {
            world.Set(person, lookout);
        }
        return true;
    }

    /// <summary>This person goes, and leaves everything else.</summary>
    internal static void Leave(World world, Entity person, Journey journey)
    {
        world.Remove<Errand>(person);
        world.Remove<Doing>(person);
        world.Remove<Stay>(person);
        world.Set(person, journey);
        world.Remove<Lookout>(person);
    }

    /// <summary>Nothing in the hands and no other duty. Nobody takes a person from the player or out of a fight.</summary>
    internal static bool IsFree(World world, Entity person) => world.Get<Hands>(person) == Hands.Empty && !world.Has<Homes.Basket>(person) && !world.Has<Journey>(person)
        && !world.Has<Families.Leaving>(person) && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Flight>(person);

    private static Entity? Find(World world, int city, Journey? journey = null)
    {
        // A hungry city has only hungry messengers.
        var food = journey is { Purpose: Purpose.AskForFood } or { Topic: Topic.Hungry } ? 250 : 500;
        (Entity Person, bool HasJob)? best = null;

        // A load weighs 45 kg at most. A village of weak people goes too, and brings the goods in more walks.
        var least = Ownership.All<Citizen>(world, city).Any(item => Body.IsAdult(item.Component, world.Now) && Body.MostWeight(item.Component, world.Now) >= Strong) ? Strong : Weak;
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            var citizen = world.Get<Citizen>(person);
            if (needs.Food < food || needs is not { Water: >= 650, Sleep: >= 450, Health: >= 700 } || !Body.IsAdult(citizen, world.Now)
                || Body.MostWeight(citizen, world.Now) < least || !IsFree(world, person))
            {
                continue;
            }
            var hasJob = world.Has<Job>(person);
            if (best is null || (best.Value.HasJob && !hasJob))
            {
                best = (person, hasJob);
            }
        }
        return best?.Person;
    }
}
