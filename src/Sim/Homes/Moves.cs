using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Homes;

/// <summary>The player gave this home to the person, so the family does not look for a better one. The grown people have it, and their children go with them.</summary>
public sealed record ChosenHome(int Home);

/// <summary>A family goes to live in the home that the player gives to it.</summary>
public static class Moves
{
    /// <summary>All who go with this person: the couple and its children. An old person who lives with a child goes alone.</summary>
    public static IReadOnlyList<Entity> Family(World world, Entity person) => world.Has<LivesWith>(person) ? [person] : Together(world, person);

    private static IReadOnlyList<Entity> Together(World world, Entity person) =>
        FamilyUnits.All(world, Ownership.Of(world, person)).FirstOrDefault(unit => unit.Contains(person)) ?? [];

    /// <summary>Says why the family cannot live there. The screen asks before the click.</summary>
    public static Refusal Check(World world, Entity person, Entity home)
    {
        if (!world.TryGet<Building>(home, out var building) || !world.Has<Citizens.Citizen>(person))
        {
            return Refusal.Gone;
        }
        if (building.Kind.Home is not { } kind)
        {
            return Refusal.WrongPlace;
        }
        if (!Storage.IsReady(world, home))
        {
            return Refusal.NotReady;
        }
        var family = Family(world, person);
        var others = Ownership.All<Resident>(world, Ownership.Of(world, home)).Count(item => item.Component.Home == home.Id && !family.Contains(item.Entity));
        return family.Count == 0 ? Refusal.WrongPlace : others + family.Count > kind.Beds ? Refusal.NoRoom : Refusal.None;
    }

    /// <summary>The home that the player gave to the family of this person, or 0.</summary>
    public static int ChosenFor(World world, Entity person) => world.TryGet<Resident>(person, out var home)
        && Together(world, person).Any(one => world.TryGet<ChosenHome>(one, out var chosen) && chosen.Home == home.Home) ? home.Home : 0;

    /// <summary>The home of the choice is not ready now, because a better house takes its place.</summary>
    internal static bool ComesBack(World world, int home) => world.TryGet<Building>(new(home), out var place)
        && (world.TryGet<Demolition>(new(home), out var work) ? work.Next?.Kind.Home is not null : place.Kind.Home is not null && world.Has<Site>(new(home)));

    /// <summary>The choice of the player goes on with the house that replaces the home.</summary>
    internal static void Hand(World world, Entity home, Entity site)
    {
        foreach (var (person, chosen) in world.All<ChosenHome>())
        {
            if (chosen.Home == home.Id)
            {
                world.Set(person, new ChosenHome(site.Id));
            }
        }
    }

    /// <param name="world">The world.</param>
    /// <param name="person">Somebody of the family.</param>
    /// <param name="home">The home, or 0: then the family stays, and can look for a better one again.</param>
    internal static Refusal Go(World world, Entity person, Entity home)
    {
        if (home.Id == 0)
        {
            foreach (var one in Together(world, person))
            {
                world.Remove<ChosenHome>(one);
            }
            return Refusal.None;
        }
        var refusal = Check(world, person, home);
        if (refusal == Refusal.None)
        {
            var family = Family(world, person);
            if (world.Has<LivesWith>(person) && world.TryGet<Resident>(person, out var now) && now.Home != home.Id)
            {
                Elders.Leave(world, person);
            }
            foreach (var one in family)
            {
                world.Set(one, new Resident(home.Id));

                // A child has a life of its own later. An orphan has nobody to go with.
                if (Citizens.Body.IsAdult(world.Get<Citizens.Citizen>(one), world.Now) || !family.Any(other => Citizens.Body.IsAdult(world.Get<Citizens.Citizen>(other), world.Now)))
                {
                    world.Set(one, new ChosenHome(home.Id));
                }
                else
                {
                    world.Remove<ChosenHome>(one);
                }
            }
        }
        return refusal;
    }
}
