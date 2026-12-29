using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Knowledge;

/// <summary>Gives each city its first knowledge, and keeps what the people know. The work itself teaches in <see cref="Discovery"/>.</summary>
public sealed class KnowledgeSystem : ISystem
{
    // The youngest piece that opens a building of older games.
    private const Piece Newest = Piece.Carpentry;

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
            // Here each city gets all that it built, so an opening has nothing to add later.
            if (world.All<CityKnowledge>().Count == 0)
            {
                world.Set(world.Create(), new BuildingsKnown(Newest));
            }
            foreach (var city in Ownership.Cities(world).Where(city => KnowledgeRules.Of(world, city) == null))
            {
                Begin(world, city);
            }
        }
    }

    /// <summary>
    /// A new version can ask for a piece that opens an old building. A city with a ready one knows how, so its menu keeps it.
    /// It happens one time, at the first opening of a save from an older game: later a city can forget the piece.
    /// </summary>
    public static void Remember(World world)
    {
        Begin(world);
        if (world.All<BuildingsKnown>().Any(item => item.Component.Newest == Newest))
        {
            return;
        }
        foreach (var city in Ownership.Cities(world))
        {
            var ready = Ownership.All<Building>(world, city).Where(item => !world.Has<Site>(item.Entity)).Select(item => item.Component);
            KnowledgeRules.Teach(world, Needed(world, city, ready).Where(piece => piece == Newest), city);
        }
        world.Set(world.Create(), new BuildingsKnown(Newest));
    }

    // A new city knows only the open buildings, also a neighbor: it learns with the rules of the player. A city from an old
    // save also knows all that it built.
    private static void Begin(World world, int city)
    {
        var known = Books.WithNeeds(Culture.Of(world, city), Needed(world, city, Built(world, city)));
        var holders = new Holders(Discovery.Youngest(world, city).Order());
        world.Set(world.Create(), new CityKnowledge(city, new([.. known.Select(piece =>
            new Learning(piece, Learning.Full, Way.Old, world.Now, null, holders))])));
    }

    // The sites and the coming buildings too.
    private static IEnumerable<Building> Built(World world, int city) => Ownership.All<Building>(world, city).SelectMany(item => (Building[])[item.Component,
        .. world.TryGet<Demolition>(item.Entity, out var demolition) && demolition.Next is { } next ? [next] : Array.Empty<Building>()]);

    // What the city had to know for these buildings. One piece is enough for each.
    private static Piece[] Needed(World world, int city, IEnumerable<Building> buildings)
    {
        var people = Culture.Of(world, city);
        return [.. buildings.Select(building => Books.Openers(people, building.Type, building.Builders))
            .Where(openers => openers.Count > 0 && !openers.Any(kind => KnowledgeRules.Knows(world, kind.Piece, city))).Select(openers => openers[0].Piece)];
    }
}
