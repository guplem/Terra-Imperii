using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Sight;

/// <summary>
/// The one question about what somebody knows: "does this viewer see, remember or not know this?" The viewer is the
/// number of a city, or of a person who travels. All rules, the screen and the computer players ask it here.
/// </summary>
public static class Sights
{
    public static View Of(World world, int viewer, Position place)
    {
        var vision = Vision.Of(world);
        if (vision.IsAbsolute)
        {
            return View.Seen;
        }
        var map = MapOf(world, viewer);
        var isLooked = map?.LastLook(place, world.Now) != null;
        return isLooked && (!vision.HasFog || map!.Sees(place)) ? View.Seen
            : isLooked || vision.IsMapKnown ? View.Remembered
            : View.Unknown;
    }

    /// <summary>
    /// The same for a thing. A city always knows its own people, buildings, goods and graves. The trees and the rocks are a part of the
    /// land. A remembered building can be gone: <see cref="Remembered"/> says how it was. People and goods of others
    /// out of sight are unknown.
    /// </summary>
    public static View Of(World world, int viewer, Entity thing)
    {
        if (world.TryGet<Plot>(thing, out var plot))
        {
            return Of(world, viewer, new Entity(plot.Farm));
        }
        if (!world.TryGet<Position>(thing, out var at))
        {
            return Find(world, viewer, thing) is { } gone && Of(world, viewer, gone.Building.Middle) != View.Seen ? View.Remembered : View.Unknown;
        }
        var isBuilding = world.Has<Building>(thing);
        if ((isBuilding || world.Has<Citizen>(thing) || world.Has<Pile>(thing) || world.Has<Lives.Grave>(thing)) && Ownership.Of(world, thing) == viewer)
        {
            return View.Seen;
        }
        var place = Of(world, viewer, at);
        return place == View.Seen || world.Has<Tree>(thing) || world.Has<StoneOutcrop>(thing) || world.Has<Wilds.Wild>(thing) ? place
            : isBuilding && Find(world, viewer, thing) != null ? View.Remembered
            : View.Unknown;
    }

    /// <summary>The tick of the last look at the place, or null if the viewer never saw it. So the screen can say how old the news is.</summary>
    public static long? LastLook(World world, int viewer, Position place) =>
        Vision.Of(world).IsAbsolute ? world.Now : MapOf(world, viewer)?.LastLook(place, world.Now);

    /// <summary>
    /// The buildings of others, as they were at the last look. Without fog there are none, because nobody needs a memory:
    /// read the world, and ask <see cref="Of(World, int, Entity)"/>.
    /// </summary>
    public static IReadOnlyList<KnownBuilding> Remembered(World world, int viewer) =>
        Vision.Of(world).HasFog && MapOf(world, viewer) is { } map ? map.Buildings : [];

    /// <summary>
    /// The buildings of others that a computer city can think about: the true ones when it sees them always, or else the
    /// remembered ones.
    /// </summary>
    public static IReadOnlyList<KnownBuilding> Buildings(World world, int viewer)
    {
        var vision = Vision.Of(world);
        var map = vision.IsAbsolute ? null : MapOf(world, viewer);
        if (vision.HasFog)
        {
            return map?.Buildings ?? [];
        }
        List<KnownBuilding> all = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            if (Ownership.Of(world, entity) is var owner && owner != viewer && Of(world, viewer, building.Middle) == View.Seen)
            {
                all.Add(Look(world, entity, owner, building, map?.Find(entity.Id)?.Told ?? Teller.Eyes));
            }
        }
        return all;
    }

    /// <summary>It is another object when <see cref="Buildings"/> can give another answer for the same buildings of the world.</summary>
    internal static object? News(World world, int viewer)
    {
        var vision = Vision.Of(world);
        return vision.IsAbsolute ? null : vision.HasFog ? MapOf(world, viewer)?.Buildings : MapOf(world, viewer);
    }

    /// <summary>The building as somebody sees it now.</summary>
    internal static KnownBuilding Look(World world, Entity entity, int owner, Building building, Teller teller) =>
        new(entity.Id, owner, building, !world.Has<Site>(entity), Territory.Age(world, entity), teller);

    /// <summary>Somebody told the city that this building is gone, and which one stands in its place now.</summary>
    internal static void Forget(World world, int city, KnownBuilding gone)
    {
        if (MapOf(world, city) is not { } map || map.Find(gone.Id) == null)
        {
            return;
        }
        var next = Ownership.All<Building>(world, gone.City)
            .Where(item => !item.Component.Kind.Open && item.Component.Covers(Cell.Of(gone.Building.Middle)))
            .Select(item => Look(world, item.Entity, gone.City, item.Component, gone.Told));
        world.Set(Holder(world, city), map.Without(gone.Id).With(next));
    }

    /// <summary>
    /// One city tells another one everything that it knows, and also about its own buildings. A map has no own buildings, so
    /// without them the other city would believe that they are gone.
    /// </summary>
    internal static void Tell(World world, int from, int to, Teller teller)
    {
        if (MapOf(world, from) is { } story)
        {
            var map = MapOf(world, to) ?? SightMap.Of(Placement.TheLand(world));
            var own = Ownership.All<Building>(world, from).Select(item => Look(world, item.Entity, from, item.Component, teller));
            world.Set(Holder(world, to), map.Hear(story.With(own), world.Now, to, teller));
        }
    }

    /// <summary>The viewer knows where the other city lives.</summary>
    public static bool Knows(World world, int viewer, int city)
    {
        var vision = Vision.Of(world);
        return viewer == city || vision.IsAbsolute || (vision.HasFog
            ? Remembered(world, viewer).Any(item => item.City == city)
            : Ownership.All<Building>(world, city).Any(item => Of(world, viewer, item.Entity) == View.Seen));
    }

    /// <summary>The thing is there, but the city knows nothing about it. So nobody can go to it by order.</summary>
    public static bool IsHidden(World world, int city, int thing) =>
        world.Has<Position>(new(thing)) && Of(world, city, new Entity(thing)) == View.Unknown;

    internal static bool IsUnknown(World world, int city, Cell cell) =>
        !Vision.Of(world).IsMapKnown && Of(world, city, cell.Center) == View.Unknown;

    /// <summary>Gives a new game its choice, and each city its first look.</summary>
    internal static void Begin(World world, Vision vision)
    {
        if (!vision.IsAbsolute)
        {
            world.Set(world.All<Land>()[0].Entity, vision);
            new SightSystem().LookAll(world);
        }
    }

    /// <summary>The save of another person can hold a map of another size.</summary>
    public static bool IsWhole(World world) =>
        world.All<SightMap>().All(item => item.Component.IsWhole(world.All<Land>()[0].Component));

    /// <summary>The first city has no entity, so its map is on the land.</summary>
    internal static Entity Holder(World world, int viewer) =>
        viewer == Ownership.FirstCity ? world.All<Land>()[0].Entity : new(viewer);

    private static SightMap? MapOf(World world, int viewer) =>
        world.TryGet<SightMap>(Holder(world, viewer), out var map) ? map : null;

    private static KnownBuilding? Find(World world, int viewer, Entity thing) =>
        Vision.Of(world).HasFog ? MapOf(world, viewer)?.Find(thing.Id) : null;
}
