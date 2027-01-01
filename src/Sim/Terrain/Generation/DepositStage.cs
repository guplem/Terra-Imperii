using Terra.Sim.Core;
using Terra.Sim.Deposits;

namespace Terra.Sim.Terrain.Generation;

/// <summary>One zone on the land: its material, its richest place, and its corners from there to the border.</summary>
internal readonly record struct ZoneDraft(int Number, MaterialKind Kind, Position Heart, IReadOnlyList<int> Corners, int Units);

/// <summary>
/// Finds the places where nature puts each material, and grows a zone there. A zone follows the slope of the land, so it
/// is long on a hillside and wide on a plain.
/// </summary>
internal sealed class DepositStage(LandDraft draft, FixedNoise noise)
{
    private const int One = WholeMath.One;
    private const int Block = 16_000;

    /// <summary>The village needs its flat ground, so no zone comes so near to the start.</summary>
    private const int Village = 46_000;

    /// <summary>The empty ground between two zones, so that they stay two places.</summary>
    private const int Between = 40_000;

    /// <summary>No zone lies so near to the edge of the map, in cells.</summary>
    private const int Margin = 16;

    /// <summary>The first zone is a short walk away on each land, in millimetres.</summary>
    private const int ShortWalk = 190_000;

    /// <summary>The trees of a thick forest count as much as 200 metres of the way.</summary>
    private const int ForestWeight = 40;

    /// <summary>The far zones that each step of the size of the land adds.</summary>
    private const int FarZones = 3;

    // The random layers. No other stage uses these numbers.
    private const int EdgeLayer = 20;
    private const int LedgeLayer = 21;

    private readonly List<ZoneDraft> _zones = [];

    /// <summary>For each corner, the number of its zone or 0.</summary>
    public int[] Zone { get; } = new int[draft.Count];

    /// <summary>For each corner, from 1 to 100 inside a zone.</summary>
    public int[] Rich { get; } = new int[draft.Count];

    public IReadOnlyList<ZoneDraft> Zones => _zones;

    /// <summary>A zone at a known place, such as a famous quarry.</summary>
    public void Add(MaterialKind kind, ZoneSize size, int x, int z, Position? start = null)
    {
        var corners = Grow(size.Corners, draft.Nearest(x, z), start);
        if (corners.Count < size.Corners / 4)
        {
            return; // The sea or a river leaves no room for a building.
        }
        var number = _zones.Count + 1;
        var units = 0L;
        for (var i = 0; i < corners.Count; i++)
        {
            // The place in the list goes up with the square of the distance to the heart.
            var away = WholeMath.Root(i * 100_000_000L / corners.Count);
            var rich = (int)Math.Max(1, size.Heart - ((size.Heart - size.Edge) * away / 10_000));
            (Zone[corners[i]], Rich[corners[i]]) = (number, rich);
            draft.Ground[corners[i]] = kind.Ground;
            units += rich;
            Shape(kind, corners[i], 10_000 - away);
        }
        _zones.Add(new(number, kind, new(x, z), corners, (int)(units * kind.Yield / 10_000)));
    }

    /// <summary>The zones of one material that the land still lacks.</summary>
    public void Fill(MaterialKind kind, Position start, Walks walks)
    {
        if (kind.IsFar)
        {
            FillFar(kind, start, walks);
            return;
        }
        var isNear = _zones.Any(zone => zone.Kind == kind && walks.To(zone.Heart.X, zone.Heart.Z) <= ShortWalk);
        var known = _zones.Count(zone => zone.Kind == kind);
        // A famous quarry takes the place of a large zone.
        foreach (var size in kind.Zones.Take(1).Where(_ => !isNear).Concat(kind.Zones.Skip(1 + known)).Concat(kind.FarZones.Take(FarZones * (int)draft.Scale)))
        {
            var isFirst = size == kind.Zones[0];
            if (Site(kind, size, start, walks, kind.LeavesTheFields && !isFirst ? size.Walk * 500 : 0, isFirst ? ShortWalk : int.MaxValue) is { } site)
            {
                Add(kind, size, site.X, site.Z, start);
            }
        }
    }

    // Each size of the land puts the first zones half of their way farther out.
    private void FillFar(MaterialKind kind, Position start, Walks walks)
    {
        var known = _zones.Count(zone => zone.Kind == kind);
        foreach (var size in kind.Zones.Skip(known).Select(size => size with { Walk = size.Walk * (2 + (int)draft.Scale) / 2 }).Concat(kind.FarZones.Take(FarZones * (int)draft.Scale)))
        {
            if (Site(kind, size, start, walks, size.Walk * 700, int.MaxValue) is { } site)
            {
                Add(kind, size, site.X, site.Z, start);
            }
        }
    }

    // The best block of the land for a zone. Each easier habitat comes only when the one before has no place.
    private Position? Site(MaterialKind kind, ZoneSize size, Position start, Walks walks, int nearest, int farthest)
    {
        const int cells = Block / Land.CellSize;
        foreach (var habitat in kind.Habitats)
        {
            var best = long.MinValue;
            Position? site = null;
            for (var r = Margin; r <= draft.Rows - Margin; r += cells)
            {
                for (var c = Margin; c <= draft.Columns - Margin; c += cells)
                {
                    var at = new Position(c * Land.CellSize, r * Land.CellSize);
                    if (walks.To(at.X, at.Z) is { } walk && walk >= nearest && walk <= farthest && Score(kind, habitat, c, r) is { } score
                        && Apart(at, start) >= Village + Radius(size.Corners) && IsAlone(at, size))
                    {
                        // Ten metres of the way count as much as one percent of slope. And no tree grows on rock, so a zone in
                        // the forest would take the wood of the first winters.
                        var all = score - (Math.Abs(walk - (size.Walk * 1_000L)) / 10_000)
                            - (ForestStage.Thickness(draft, noise, at, Radius(size.Corners) / 2, start) / ForestWeight);
                        if (all > best)
                        {
                            (best, site) = (all, at);
                        }
                    }
                }
            }
            if (site != null)
            {
                return site;
            }
        }
        return null;
    }

    // How well the block fits, or null when nature does not put the material there.
    private long? Score(MaterialKind kind, Habitat habitat, int c, int r)
    {
        var index = draft.At(c, r);
        var slope = 0;
        for (var i = 0; i < 9; i++)
        {
            slope += draft.Slope(c + (((i % 3) - 1) * 3), r + (((i / 3) - 1) * 3));
        }
        slope /= 9;
        var (height, river) = (draft.Height[index], draft.Fresh[index]);
        if (draft.Ground[index] != Ground.Grass || height < habitat.Lowest || height > habitat.Highest || slope < habitat.Flattest || slope > habitat.Steepest
            || river < habitat.NearestRiver || river > habitat.FarthestRiver)
        {
            return null;
        }
        var wished = kind.Habitats[0];
        return -Math.Abs(slope - ((wished.Flattest + Math.Min(wished.Steepest, 100)) / 2));
    }

    private bool IsAlone(Position at, ZoneSize size) =>
        _zones.All(zone => Apart(at, zone.Heart) >= Radius(size.Corners) + Radius(zone.Corners.Count) + Between);

    // The corners in the order in which the zone reaches them: a step up or down costs more than a step along the slope.
    private List<int> Grow(int most, int heart, Position? start)
    {
        List<int> found = [];
        var isDone = new bool[draft.Count];
        var open = new PriorityQueue<(int Index, long Cost), long>();
        open.Enqueue((heart, 0), heart);
        while (found.Count < most && open.TryDequeue(out var at, out _))
        {
            if (isDone[at.Index])
            {
                continue;
            }
            isDone[at.Index] = true;
            found.Add(at.Index);
            var (c, r) = (at.Index % (draft.Columns + 1), at.Index / (draft.Columns + 1));
            for (var i = 0; i < 9; i++)
            {
                var (dc, dr) = ((i % 3) - 1, (i / 3) - 1);
                if ((dc == 0 && dr == 0) || !IsFree(c + dc, r + dr, start))
                {
                    continue;
                }
                var next = draft.At(c + dc, r + dr);
                long rise = Math.Abs(draft.Height[next] - draft.Height[at.Index]);
                // The border bends in and out, as on real rock.
                var rough = One + (noise.At(EdgeLayer, (c + dc) * Land.CellSize, (r + dr) * Land.CellSize, 28_000) * 7L / 10);
                var cost = at.Cost + ((dc == 0 || dr == 0 ? 5 : 7) * (1_000 + rise) * rough / One);
                // Two corners with the same cost come in the order of their numbers, on each computer.
                open.Enqueue((next, cost), (cost * draft.Count) + next);
            }
        }
        return found;
    }

    private bool IsFree(int c, int r, Position? start)
    {
        if (c < 4 || r < 4 || c > draft.Columns - 4 || r > draft.Rows - 4)
        {
            return false;
        }
        var index = draft.At(c, r);
        return draft.Ground[index] == Ground.Grass && Zone[index] == 0 && draft.Height[index] > 0
            && (start is null || Apart(new(c * Land.CellSize, r * Land.CellSize), start) >= Village);
    }

    // Flat shelves with short steep faces between them. They end softly at the border.
    private void Shape(MaterialKind kind, int index, long inside)
    {
        if (kind.Ledge == 0)
        {
            return;
        }
        var (x, z) = (index % (draft.Columns + 1) * Land.CellSize, index / (draft.Columns + 1) * Land.CellSize);
        var height = draft.Height[index] + (int)(1_500L * noise.At(LedgeLayer, x, z, 20_000) / One);
        var shelf = height / kind.Ledge * kind.Ledge;
        var ledged = shelf + (int)((long)kind.Ledge * WholeMath.Smooth(height - shelf, kind.Ledge / 2, kind.Ledge) / One);
        var share = WholeMath.Smooth(inside, 0, 2_500) * 6L / 10;
        draft.Height[index] += (int)((ledged - draft.Height[index]) * share / One);
    }

    /// <summary>Places for the large rocks, spread over all zones that have some.</summary>
    public IEnumerable<Position> Rocks(Reach reach)
    {
        const int spacing = 7_000;
        foreach (var zone in _zones.Where(zone => zone.Kind.CornersForRock > 0))
        {
            var rings = (Radius(zone.Corners.Count) * 2 / spacing) + 1;
            var found = new List<(ulong Order, int X, int Z)>();
            for (var row = -rings; row <= rings; row++)
            {
                for (var column = -rings; column <= rings; column++)
                {
                    var x = zone.Heart.X + (column * spacing) + noise.Below(3_000, 22, column, row + (zone.Number * 1_000)) - 1_500;
                    var z = zone.Heart.Z + (row * spacing) + noise.Below(3_000, 23, column, row + (zone.Number * 1_000)) - 1_500;
                    if (x >= 0 && z >= 0 && x <= draft.Width && z <= draft.Depth && Zone[draft.Nearest(x, z)] == zone.Number && reach.Beside(x, z))
                    {
                        found.Add((noise.Hash(24, column, row + (zone.Number * 1_000)), x, z));
                    }
                }
            }
            foreach (var (_, x, z) in found.OrderBy(rock => rock.Order).Take(zone.Corners.Count / zone.Kind.CornersForRock))
            {
                yield return new(x, z);
            }
        }
    }

    // Of a circle with so many corners, in millimetres.
    private static int Radius(int corners) => (int)WholeMath.Root((long)corners * Land.CellSize * Land.CellSize * 100 / 314);

    private static long Apart(Position a, Position b)
    {
        long across = a.X - b.X;
        long down = a.Z - b.Z;
        return WholeMath.Root((across * across) + (down * down));
    }
}
