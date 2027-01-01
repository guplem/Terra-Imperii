using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Knowledge;

/// <summary>
/// The buildings of a city together with those that it learned from others. Who asks only the list of the own people forgets the
/// second ones: an Egyptian city with the temple of Rome needs blocks, and builds the quarry for them.
/// </summary>
public static class OpenDesigns
{
    // Only these can come from others, and there are few.
    private static readonly Design[] OfInventors = [.. PieceKinds.All.SelectMany(kind => kind.Opens).Where(design => design.People is not null).Distinct()];

    /// <summary>The simplest building of the role that this city can ever have, or null when it knows none.</summary>
    public static Design? For(World world, Role role, int city = Ownership.FirstCity) =>
        Culture.PeopleOf(world, city).All(role) is [var own, ..] ? own
        : Learned(world, city).Where(design => BuildingKinds.RoleOf(design.Type) == role).Select(design => (Design?)design).FirstOrDefault();

    /// <summary>The city knows how to build something with this good, and its stage is open.</summary>
    public static bool Need(World world, Good good, int city = Ownership.FirstCity)
    {
        var people = Culture.PeopleOf(world, city);
        return people.Buildings.Any(type => people.Of(type).Cost[good] > 0 && KnowledgeRules.Check(world, type, city) == Refusal.None)
            || Learned(world, city).Any(design => KindOf(world, design, city).Cost[good] > 0);
    }

    /// <summary>The same for a good that a workshop works on, such as ore.</summary>
    public static bool NeedForWork(World world, Good good, int city = Ownership.FirstCity)
    {
        var people = Culture.PeopleOf(world, city);
        return people.Buildings.Any(type => people.Of(type).In[good] > 0 && KnowledgeRules.Check(world, type, city) == Refusal.None);
    }

    /// <summary>All buildings that this city can ever have, as it would make them now.</summary>
    public static IEnumerable<BuildingKind> Kinds(World world, int city = Ownership.FirstCity) =>
        Culture.PeopleOf(world, city).Buildings.Select(type => new Design(type)).Concat(Learned(world, city)).Select(design => KindOf(world, design, city));

    /// <summary>The numbers of a building as this city makes it.</summary>
    public static BuildingKind KindOf(World world, Design design, int city = Ownership.FirstCity) =>
        BuildingKinds.Of(design.Type, design.People ?? Culture.Of(world, city));

    private static IEnumerable<Design> Learned(World world, int city) =>
        OfInventors.Where(design => design.People != Culture.Of(world, city) && KnowledgeRules.Check(world, design, city) == Refusal.None);
}
