using Godot;
using Terra.Sim.Terrain;

namespace Terra.Game.Land;

internal enum PlantKind
{
    Bush,
    LowBush,
    Flowers,
    Reeds,
    ThickReeds,
    TallGrass,
    Stone,
    Pebble,
    RiverStone,
}

/// <summary>The shapes of the plants, from near to far.</summary>
/// <param name="Kinds">What the eye sees of each kind.</param>
/// <param name="BushShadows">The shapes that make the shadow of a bush.</param>
/// <param name="StoneShadows">The shapes that make the shadow of a stone.</param>
internal sealed record PlantShapes(IReadOnlyDictionary<PlantKind, DetailShape[][]> Kinds, DetailShape[][] BushShadows, DetailShape[][] StoneShadows);

/// <summary>What somebody needs to draw small plants of its own.</summary>
internal sealed record SmallPlants(DetailWatch Watch, PlantShapes Shapes);

/// <summary>
/// Bushes, flowers, reeds, high grass and stones. They are only for the eye: the rules do not know them. Their places
/// come from the ground, so they do not move when the player opens the same land again.
/// </summary>
internal static class Undergrowth
{
    private const float Slot = 3;
    private const int TileSlots = 21;
    private const int TilesOutside = 3;

    /// <summary>The longest distance between two places of a tile.</summary>
    public const float TileReach = (Slot * TileSlots * 1.42f) + (2 * PlantGroups.Most);

    private const float SmallEnd = 130;

    // Metres of free ground around a ford.
    private const float FordRoom = 2;
    private const float FlowersChange = 62;
    private const float BushEnd = 280;

    // From here, a simple ball makes the shadow of a bush, and a stone with a quarter of the faces makes the one of a stone.
    private const float ShadowChange = 40;

    // From here, a stone or a bush is about 10 pixels high, and a simpler shape is enough.
    private const float SmallChange = 110;

    // The group of the scene with the plants that the low quality leaves out.
    private const string Rich = "rich_plants";

    /// <summary>The number of tiles on each side, with the ones outside the map.</summary>
    public static int Tiles(Relief relief) => Mathf.CeilToInt(relief.MapSize / Slot / TileSlots) + (2 * TilesOutside);

    /// <summary>The area of a tile in metres.</summary>
    public static Rect2 Area(int across, int down) => new(
        new Vector2(across - TilesOutside, down - TilesOutside) * TileSlots * Slot, Vector2.One * TileSlots * Slot);

    /// <summary>A tile covers this place. The land goes on much farther, but nothing small stands there.</summary>
    public static bool Covers(Relief relief, float x, float z) =>
        Mathf.Min(x, z) >= -TilesOutside * TileSlots * Slot && Mathf.Max(x, z) < (Tiles(relief) - TilesOutside) * TileSlots * Slot;

    /// <summary>Finds the plants of a tile. It makes no Godot object, so a thread can call it.</summary>
    public static List<(PlantKind Kind, Copy Copy)> Find(Relief relief, GroundKinds kinds, float[] forest, float[] cleared, int across, int down)
    {
        List<(PlantKind Kind, Copy Copy)> found = [];
        var (left, top) = ((across - TilesOutside) * TileSlots, (down - TilesOutside) * TileSlots);
        for (var i = 0; i < TileSlots * TileSlots; i++)
        {
            Shore(relief, left + (i % TileSlots), top + (i / TileSlots), found);
        }
        new Meadow(relief, kinds, forest, found).Fill(Area(across, down));
        found.RemoveAll(item => IsCleared(relief, cleared, item.Kind, item.Copy));
        // Nobody walks through reeds, a bush or a stone on the way over the river.
        found.RemoveAll(item => relief.IsInFord(item.Copy.Place.X, item.Copy.Place.Z, FordRoom));

        var area = Area(across, down);
        found.AddRange(StonesLeft(relief, cleared).Where(stone => area.HasPoint(new(stone.Place.X, stone.Place.Z)))
            .Select(stone => (PlantKind.RiverStone, CopyOf(stone))));
        return found;
    }

    /// <summary>A plant of a tile can stand this far outside its area.</summary>
    public const float Outside = PlantGroups.Most;

    /// <summary>The stones of the river that no building and no road has cleared. Their foam asks for the same ones.</summary>
    public static IEnumerable<RiverStone> StonesLeft(Relief relief, float[] cleared) =>
        relief.Stones.Where(stone => !IsCleared(relief, cleared, PlantKind.RiverStone, CopyOf(stone)));

    /// <summary>The low quality leaves these out, so that the living bank costs nothing there.</summary>
    public static bool IsRich(PlantKind kind) => kind is PlantKind.RiverStone or PlantKind.ThickReeds;

    /// <summary>Shows or hides the rich plants of a tile that <see cref="Plant"/> made.</summary>
    public static void ShowRich(Node3D tile, bool isShown)
    {
        foreach (var plants in tile.GetChildren().OfType<Node3D>().Where(child => child.IsInGroup(Rich)))
        {
            plants.Visible = isShown;
        }
    }

    private static Copy CopyOf(RiverStone stone) => new(stone.Place, stone.Turn, Vector3.One * stone.Size, Colors.White, default);

    /// <summary>The farthest leaf of a bush from its middle, in metres. A cleared place this near can change a tile.</summary>
    public const float BushReach = 2.6f;

    /// <summary>The bush or the stone as an animal meets it, or null for a plant that it can walk through.</summary>
    public static (Vector2 Place, float Radius)? SolidOf(PlantKind kind, Copy copy)
    {
        var radius = copy.Size.X * (kind is PlantKind.Bush or PlantKind.LowBush ? 1.2f : 1);
        return kind is PlantKind.Bush or PlantKind.LowBush or PlantKind.Stone or PlantKind.RiverStone && radius > 0.25f ? (new(copy.Place.X, copy.Place.Z), radius) : null;
    }

    // A bush is wide. Its middle can be beside a road while its leaves lie on the stones, so its sides count too. The map
    // of the cleared ground has one value for each two metres, so it can miss the last metre of a road.
    private static bool IsCleared(Relief relief, float[] cleared, PlantKind kind, Copy copy)
    {
        var reach = kind switch
        {
            PlantKind.Bush or PlantKind.LowBush => (1.15f * copy.Size.X) + 1,
            PlantKind.Stone or PlantKind.RiverStone => copy.Size.X + 1,
            _ => 0,
        };
        for (var i = 0; i < (reach > 0 ? 9 : 1); i++)
        {
            var side = i == 0 ? Vector2.Zero : Vector2.Right.Rotated(i * Mathf.Tau / 8) * reach;
            if (relief.Sample(cleared, copy.Place.X + side.X, copy.Place.Z + side.Y) > 0.4f)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsBush(PlantKind kind) => kind is PlantKind.Bush or PlantKind.LowBush;

    /// <summary>Draws the plants of a tile.</summary>
    public static Node3D Plant(List<(PlantKind Kind, Copy Copy)> found, PlantShapes shapes, DetailWatch watch)
    {
        var node = new Node3D();
        foreach (var group in found.GroupBy(item => item.Kind))
        {
            float[] limits = group.Key switch
            {
                PlantKind.Bush or PlantKind.LowBush or PlantKind.Stone or PlantKind.RiverStone => [SmallChange, BushEnd],
                PlantKind.Flowers => [FlowersChange, SmallEnd],
                _ => [SmallEnd],
            };
            var details = shapes.Kinds[group.Key];
            void Add(DetailShape[][] shown, float[] ends)
            {
                var plants = new DetailCopies(watch, [.. group.Select(item => item.Copy)], shown, ends, shown[0][0].Mesh);
                if (IsRich(group.Key))
                {
                    plants.AddToGroup(Rich);
                }
                node.AddChild(plants);
            }
            Add(details, limits);
            if (group.Key is PlantKind.Stone or PlantKind.RiverStone)
            {
                Add(shapes.StoneShadows, [ShadowChange, BushEnd]);
            }
        }

        // All bushes throw almost the same shadow, so they share the draw calls for it.
        if (found.Where(item => IsBush(item.Kind)).Select(item => item.Copy).ToList() is { Count: > 0 } bushes)
        {
            node.AddChild(new DetailCopies(watch, bushes, shapes.BushShadows, [ShadowChange, BushEnd], shapes.BushShadows[0][0].Mesh));
        }
        return node;
    }

    /// <summary>The shapes of each kind, from near to far. The last detail is empty: the plant went into the ground.</summary>
    public static PlantShapes Shapes(Material plants, Material changing, Material stone)
    {
        // The stone with fewer faces has the same corners as the whole one and lies inside it, so its shadow never falls on it.
        DetailShape[][] rock = [[new(SmallMeshes.Rock(5, 1, 7), stone)], [new(SmallMeshes.Rock(5, 0, 7), stone)], []];
        DetailShape[][] Bush(int seed) => [[new(SmallMeshes.Bush(seed), plants, changing)], [new(SmallMeshes.Bush(seed, isFar: true), plants, changing)], []];
        DetailShape[][] Small(Mesh mesh, Material material) => [[new(mesh, material)], []];
        DetailShape[] Shadow(Mesh mesh, Material material) => [new(mesh, material, Shadow: GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)];
        Dictionary<PlantKind, DetailShape[][]> kinds = new()
        {
            [PlantKind.Bush] = Bush(3),
            [PlantKind.LowBush] = Bush(14),
            [PlantKind.Flowers] = [[new(SmallMeshes.Flowers(), plants, changing)], [new(SmallMeshes.Flowers(isFar: true), plants, changing)], []],
            [PlantKind.Reeds] = Small(SmallMeshes.Reeds(), plants),
            [PlantKind.ThickReeds] = Small(SmallMeshes.Reeds(), plants),
            [PlantKind.TallGrass] = Small(SmallMeshes.TallGrass(), plants),
            [PlantKind.Stone] = rock,
            [PlantKind.RiverStone] = rock,
            [PlantKind.Pebble] = Small(SmallMeshes.Rock(8, 0, 4), stone),
        };
        return new(
            kinds,
            [Shadow(SmallMeshes.Bush(3), plants), Shadow(SmallMeshes.BushShadow(), plants), []],
            [Shadow(rock[0][0].Mesh, stone), Shadow(rock[1][0].Mesh, stone), []]);
    }

    // Reeds and pebbles beside the water, and the few things on a beach.
    private static void Shore(Relief relief, int column, int row, List<(PlantKind, Copy)> found)
    {
        float Any(int layer) => SoftNoise.Hash(column, row, layer);
        var (x, z) = ((column + Any(200)) * Slot, (row + Any(201)) * Slot);
        var (depth, height, chance) = (relief.DepthAt(x, z), relief.HeightAt(x, z), Any(202));
        void Put(PlantKind kind, float scale, Color tint) => found.Add((kind, new(new(x, height, z), Any(204) * Mathf.Tau, Vector3.One * scale, tint)));
        var size = 0.75f + (Any(203) * 0.6f);
        if (depth > Wet)
        {
            // Reeds stand in groups along the river, not in the salt water.
            var still = SoftNoise.Smooth(x / 19, z / 19, 210) > 0.42f && height + depth > 0.12f && !relief.IsAtFord(x, z);
            if (still && depth < 0.5f)
            {
                Put(chance < 0.75f && depth < 0.45f ? PlantKind.Reeds : PlantKind.ThickReeds, size, Green(Any(205), Any(206), Any(207)));
            }
            else if (chance > 0.93f && depth < 0.3f)
            {
                Put(PlantKind.Pebble, 0.25f + (Any(208) * 0.4f), Colors.White);
            }
        }
        else if (IsBeach(relief, x, z))
        {
            if (chance < 0.03f)
            {
                Put(chance < 0.01f ? PlantKind.Stone : PlantKind.Pebble, 0.2f + (Any(208) * 0.5f), Colors.White);
            }
            else if (height > 1 && chance < 0.45f && SoftNoise.Smooth(x / 13, z / 13, 215) > 0.68f)
            {
                Put(PlantKind.TallGrass, size * 0.9f, Green(Any(205), Any(206), Any(207)));
            }
        }
    }

    /// <summary>The ground is wet above this depth of the water. Nothing of a meadow grows there.</summary>
    public const float Wet = -0.9f;

    public static bool IsBeach(Relief relief, float x, float z) =>
        relief.Land.GroundAt(Mathf.RoundToInt(x * 1000), Mathf.RoundToInt(z * 1000)) is Ground.Sand or Ground.Sea || relief.HeightAt(x, z) < 1.6f;

    /// <summary>A green that is a little different for each plant, from three random numbers.</summary>
    public static Color Green(float light, float warm, float strong)
    {
        var value = 0.85f + (light * 0.28f);
        return new(value * (0.94f + (warm * 0.2f)), value, value * 0.94f, 0.5f + (strong * 0.5f));
    }
}
