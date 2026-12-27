using System.Runtime.CompilerServices;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Water;

/// <summary>What a person finds who digs here.</summary>
public enum WaterBelow : byte
{
    None,
    Deep,
    Near,
}

/// <summary>
/// The water below the land. It is near beside a river and in low ground, and some hidden spots have it too. It is a fixed
/// result of the land and its rain, so no save has it and it never runs out.
/// </summary>
public sealed class GroundWater
{
    // In tenths of a point, so that the border of the wet ground is a soft line and no stair.
    private const int NearFrom = 600;
    private const int DeepFrom = 300;

    // The points of a place: a full river, less for each metre away from it and above it, and more in a hollow.
    private const int River = 1_040;

    /// <summary>From so many points on, the river itself fills the ground.</summary>
    private const int Bank = 700;
    private const int PointsForMetre = 7;
    private const int RisePoints = 20;
    private const int HollowPoints = 60;
    private const int MostHollow = 240;
    private const int Around = 48_000;

    // A place far from a river has no less than this, before the hollow and the hidden streams.
    private const int Least = -140;

    // The rain fills the ground, in points for a land where a field needs no help.
    private const int RainPoints = 140;

    // The hidden streams, in points. No other stage uses these layers.
    private const int WideLayer = 80;
    private const int SmallLayer = 81;
    private const int TurnLayer = 82;
    private const int WideStreams = 840;
    private const int SmallStreams = 400;

    // The spring of the start, in millimetres. The first houses stand nearer to the middle.
    private const int Walk = 56_000;
    private const int SpringAway = 38_000;
    private const int SpringPoints = 1_180;

    private static readonly ConditionalWeakTable<Land, GroundWater> All = [];

    private readonly Land _land;
    private readonly Climate _climate;
    private readonly FixedNoise _noise;
    private readonly int[] _river;
    private readonly int _rain;
    private readonly Position? _spring;

    private GroundWater(Land land, Climate climate)
    {
        (_land, _climate, _noise) = (land, climate, new(climate.Seed));
        _rain = Math.Min(Climate.Enough, climate.UsualSupply(0)) * RainPoints / Climate.Enough;
        _river = RiverHeights(land);
        _spring = HasPlace(land.Start, Walk) ? null : Spring();
    }

    /// <summary>The water of this land, or null for a land with no rain of its own: there a well fits on each flat place.</summary>
    public static GroundWater? Of(World world)
    {
        var climate = Climate.Of(world);
        if (climate == Climate.Wet)
        {
            return null;
        }
        var land = Placement.TheLand(world);
        if (All.TryGetValue(land, out var known) && known._climate == climate)
        {
            return known;
        }
        var made = new GroundWater(land, climate);
        All.AddOrUpdate(land, made);
        return made;
    }

    public static WaterBelow At(World world, Position at) => Of(world)?.At(at) ?? WaterBelow.Near;

    public WaterBelow At(Position at) => PointsAt(at) switch
    {
        >= NearFrom => WaterBelow.Near,
        >= DeepFrom => WaterBelow.Deep,
        _ => WaterBelow.None,
    };

    /// <summary>From 0 to 255 for a picture: a third is the border of the deep water, and two thirds the one of the near water.</summary>
    public byte ShadeAt(Position at)
    {
        var points = PointsAt(at);
        return (byte)Math.Clamp(points * 85 / (NearFrom - DeepFrom), 0, 255);
    }

    /// <summary>Somebody can dig a well in some cells around this place without a long walk.</summary>
    internal bool HasPlace(Position middle, int reach)
    {
        const int step = 6_000;
        const int least = 5;
        var found = 0;
        for (var z = -reach; z <= reach; z += step)
        {
            for (var x = -reach; x <= reach; x += step)
            {
                var at = new Position(middle.X + x, middle.Z + z);
                // The middle belongs to the first houses.
                var apart = Apart(at, middle);
                found += apart <= reach && apart >= 18_000 && IsOpen(at) && At(at) == WaterBelow.Near ? 1 : 0;
            }
        }
        return found >= least;
    }

    /// <summary>Somebody can dig a well here or in a short walk, also a deep one. The reach is in millimetres.</summary>
    public static bool IsAround(World world, Position middle, int reach)
    {
        if (Of(world) is not { } water)
        {
            return true;
        }
        const int step = 6_000;
        for (var z = -reach; z <= reach; z += step)
        {
            for (var x = -reach; x <= reach; x += step)
            {
                var at = new Position(middle.X + x, middle.Z + z);
                if (Apart(at, middle) <= reach && water.IsOpen(at) && water.At(at) != WaterBelow.None)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private bool IsOpen(Position at) => _land.StepCost(Cell.Of(at).C, Cell.Of(at).R) > 0 && _land.GroundAt(at.X, at.Z) == Ground.Grass;

    private int PointsAt(Position at)
    {
        var height = _land.HeightAt(at.X, at.Z);
        var corner = Index(at);
        var away = Math.Min(1_000_000, _land.FreshWaterDistance(at.X, at.Z));
        var rise = _river[corner] == Land.NoWater ? 0 : Math.Max(0, height - _river[corner]) * RisePoints / 1000;
        var ground = Math.Max(Least, River - (away * PointsForMetre / 1000) - rise);
        var hollow = Math.Clamp((Mean(at) - height) * HollowPoints / 1000, -MostHollow, MostHollow);
        var streams = ((_noise.At(WideLayer, at.X, at.Z, 150_000) * WideStreams) + (_noise.At(SmallLayer, at.X, at.Z, 46_000) * SmallStreams)) / WholeMath.One;
        // Beside a river, no dry vein takes the water away.
        var points = ground + hollow + _rain + (ground > Bank ? Math.Max(streams, NearFrom - ground - hollow - _rain) : streams);
        return _spring is { } spring ? Math.Max(points, SpringPoints - (int)(Apart(at, spring) / 45)) : points;
    }

    // The height of the land around, so a hollow is lower than it.
    private int Mean(Position at)
    {
        const int aside = Around * 7 / 10;
        return (_land.HeightAt(at.X + Around, at.Z) + _land.HeightAt(at.X - Around, at.Z) + _land.HeightAt(at.X, at.Z + Around) + _land.HeightAt(at.X, at.Z - Around)
            + _land.HeightAt(at.X + aside, at.Z + aside) + _land.HeightAt(at.X - aside, at.Z + aside) + _land.HeightAt(at.X + aside, at.Z - aside)
            + _land.HeightAt(at.X - aside, at.Z - aside)) / 8;
    }

    // One of eight ways from the start, the first one with open ground.
    private Position Spring()
    {
        var first = _noise.Below(8, TurnLayer, 0, 0);
        Position At(int way)
        {
            var (east, south) = (way % 8) switch
            {
                0 => (10, 0),
                1 => (7, 7),
                2 => (0, 10),
                3 => (-7, 7),
                4 => (-10, 0),
                5 => (-7, -7),
                6 => (0, -10),
                _ => (7, -7),
            };
            return new(_land.Start.X + (east * SpringAway / 10), _land.Start.Z + (south * SpringAway / 10));
        }
        return Enumerable.Range(first, 8).Select(At).OrderByDescending(OpenAround).First();
    }

    private int OpenAround(Position at)
    {
        var open = 0;
        for (var i = 0; i < 25; i++)
        {
            open += IsOpen(new(at.X + (((i % 5) - 2) * 5_000), at.Z + (((i / 5) - 2) * 5_000))) ? 1 : 0;
        }
        return open;
    }

    private int Index(Position at) =>
        (Math.Clamp((at.Z + (Land.CellSize / 2)) / Land.CellSize, 0, _land.Rows) * (_land.Columns + 1)) + Math.Clamp((at.X + (Land.CellSize / 2)) / Land.CellSize, 0, _land.Columns);

    // For each corner, the surface of the river that is nearest to it. Two passes, as in `Distances`.
    private static int[] RiverHeights(Land land)
    {
        var (wide, count) = (land.Columns + 1, (land.Columns + 1) * (land.Rows + 1));
        var (heights, distance) = (new int[count], new int[count]);
        for (var i = 0; i < count; i++)
        {
            var (c, r) = (i % wide, i / wide);
            var isRiver = land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River;
            (heights[i], distance[i]) = isRiver ? (land.CornerWater(c, r), 0) : (Land.NoWater, int.MaxValue / 2);
        }
        for (var pass = 0; pass < 2; pass++)
        {
            var way = pass == 0 ? 1 : -1;
            for (var i = 0; i < count; i++)
            {
                var index = pass == 0 ? i : count - 1 - i;
                var (c, r) = (index % wide, index / wide);
                See(index, c - way, r, 5);
                See(index, c, r - way, 5);
                See(index, c - way, r - way, 7);
                See(index, c + way, r - way, 7);
            }
        }
        return heights;

        void See(int index, int c, int r, int step)
        {
            var other = (r * wide) + c;
            if (c >= 0 && r >= 0 && c < wide && r <= land.Rows && distance[other] + step < distance[index])
            {
                (distance[index], heights[index]) = (distance[other] + step, heights[other]);
            }
        }
    }

    private static long Apart(Position a, Position b)
    {
        long across = a.X - b.X;
        long down = a.Z - b.Z;
        return WholeMath.Root((across * across) + (down * down));
    }
}
