using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Homes;

/// <summary>The player gave this home to the person, so the family does not look for a better one.</summary>
public sealed record ChosenHome(int Home);

/// <summary>A family goes to live in the home that the player gives to it.</summary>
public static class Moves
{
    /// <summary>All who go with this person: the couple and its children.</summary>
    public static IReadOnlyList<Entity> Family(World world, Entity person) =>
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

    internal static Refusal Go(World world, Entity person, Entity home)
    {
        var refusal = Check(world, person, home);
        if (refusal == Refusal.None)
        {
            foreach (var one in Family(world, person))
            {
                world.Set(one, new Resident(home.Id));
                world.Set(one, new ChosenHome(home.Id));
            }
        }
        return refusal;
    }
}
