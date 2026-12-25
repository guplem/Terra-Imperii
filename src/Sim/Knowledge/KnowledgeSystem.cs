using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Knowledge;

/// <summary>Gives each city its first knowledge, and keeps what the people know. The work itself teaches in <see cref="Discovery"/>.</summary>
public sealed class KnowledgeSystem : ISystem
{
    private const int Interval = 600;

    public void Tick(World world)
    {
        Begin(world);
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (_, known) in world.All<CityKnowledge>())
        {
            if (!Ownership.HasPeople(world, known.City))
            {
                Memory.Wait(world, known);
                continue;
            }
            if (world.Now % Calendar.TicksPerDay == 0)
            {
                Memory.PassOn(world, known.City);
            }
            Memory.Keep(world, known.City);
            Discovery.Think(world, KnowledgeRules.Of(world, known.City)!);
        }
    }

    /// <summary>
    /// Gives its knowledge to each city that has none. The first tick does it, and the opening of a save: the player can
    /// look at an old city in a pause.
    /// </summary>
    public static void Begin(World world)
    {
        if (world.All<CityKnowledge>().Count <= world.All<City>().Count)
        {
            foreach (var city in Ownership.Cities(world).Where(city => KnowledgeRules.Of(world, city) == null))
            {
                Begin(world, city);
            }
        }
    }

    // A new city knows only the open buildings, also a neighbor: it learns with the rules of the player. A city from an old
    // save also knows all that it built.
    private static void Begin(World world, int city)
    {
        var built = Ownership.All<Building>(world, city).SelectMany(item => (Building[])[item.Component,
            .. world.TryGet<Demolition>(item.Entity, out var demolition) && demolition.Next is { } next ? [next] : Array.Empty<Building>()]);
        var people = Culture.Of(world, city);
        var known = Books.WithNeeds(people, built.SelectMany(building => Books.Openers(people, building.Type, building.Builders).Take(1)).Select(kind => kind.Piece));
        var holders = new Holders(Discovery.Youngest(world, city).Order());
        world.Set(world.Create(), new CityKnowledge(city, new([.. known.Select(piece =>
            new Learning(piece, Learning.Full, Way.Old, world.Now, null, holders))])));
    }
}
