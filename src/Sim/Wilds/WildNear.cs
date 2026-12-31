using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Wilds;

/// <summary>A thing of the land that people can gather.</summary>
/// <param name="Cell">Where it grows.</param>
/// <param name="Good">What the hands take.</param>
/// <param name="Now">The units to take now.</param>
/// <param name="Later">The units when it is full again, for a source that is empty now.</param>
/// <param name="Back">The tick of the next harvest, for a source that is empty now.</param>
public readonly record struct WildSource(Cell Cell, Good Good, int Now, int Later, long? Back)
{
    /// <summary>The side of the square that <see cref="WildNear.Shine"/> fills.</summary>
    public const int Side = WoodNear.Side;
}

/// <summary>
/// The things that the people of a gatherers' camp find, as <see cref="Foraging"/> finds them: near enough on a true way, on land
/// where they may take, and known to the city. It changes nothing in the world.
/// </summary>
public sealed class WildNear(Ways ways)
{
    private readonly KnownBorders _borders = new();

    /// <summary>The good that the city lacks most and that the land can give in this season, or <see cref="Good.None"/>.</summary>
    public static Good Lacking(World world, int city)
    {
        var season = Clock.SeasonOf(world.Now);
        return WildNeeds.Of(world, city).FirstOrDefault(good => Enum.GetValues<WildType>().Any(type => WildKinds.Of(type) is var kind && kind.Good == good && kind.IsRipe(season)));
    }

    /// <summary>The sources of this camp, or of the plan of one.</summary>
    public IReadOnlyList<WildSource> Of(World world, Building camp, int city)
    {
        var door = camp.Entrance;
        var isFree = Woods.FreeFor(world, city, Cell.Of(camp.Middle), _borders);
        var wayTo = ways.CostsFrom(world, door, Foraging.Farthest);
        // The building takes away what grows below it.
        var covered = camp.Cells().ToHashSet();
        List<WildSource> found = [];
        foreach (var (entity, wild) in world.All<Wild>())
        {
            var cell = Cell.Of(world.Get<Position>(entity));
            if (Woods.MayReach(cell, door) && !covered.Contains(cell) && !Sights.IsHidden(world, city, entity.Id) && isFree(cell) && wayTo(cell) is not null
                && Source(world, wild, cell) is { } source)
            {
                found.Add(source);
            }
        }
        return found;
    }

    /// <summary>All sources that the city knows and can walk to from home, for a picture of the good places.</summary>
    public IEnumerable<WildSource> All(World world, int city)
    {
        var buildings = Cities.Ownership.All<Building>(world, city);
        var home = buildings.Count > 0 ? buildings[0].Component.Entrance : Cell.Of(Placement.TheLand(world).Start);
        var isFree = Woods.FreeFor(world, city, home, _borders);
        foreach (var (entity, wild) in world.All<Wild>())
        {
            var cell = Cell.Of(world.Get<Position>(entity));
            if (!Sights.IsHidden(world, city, entity.Id) && isFree(cell) && ways.CanReach(world, cell, home) && Source(world, wild, cell) is { } source)
            {
                yield return source;
            }
        }
    }

    /// <summary>
    /// The sources as a picture: a square of <see cref="WildSource.Side"/> cells with the door in its middle. A source with
    /// something now is 255, and an empty one that fills again is weaker.
    /// </summary>
    public static byte[] Shine(Building camp, IReadOnlyList<WildSource> sources)
    {
        const int side = WildSource.Side;
        var shine = new byte[side * side];
        foreach (var source in sources)
        {
            var (c, r) = (source.Cell.C - camp.Entrance.C + (side / 2), source.Cell.R - camp.Entrance.R + (side / 2));
            if (c >= 0 && r >= 0 && c < side && r < side)
            {
                shine[(r * side) + c] = Math.Max(shine[(r * side) + c], (byte)(source.Now > 0 ? 255 : 100));
            }
        }
        return shine;
    }

    // A source that is empty for ever is no source.
    private static WildSource? Source(World world, Wild wild, Cell cell)
    {
        var now = WildRules.Left(wild, world.Now);
        return now > 0 ? new(cell, wild.Kind.Good, now, 0, null)
            : wild.Kind.Comes == Regrowth.Never ? null
            : new(cell, wild.Kind.Good, 0, wild.Kind.Most, WildRules.NextHarvest(wild, world.Now));
    }
}
