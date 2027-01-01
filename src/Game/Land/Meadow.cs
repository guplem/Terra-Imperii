using Godot;
using Terra.Sim.Terrain;

namespace Terra.Game.Land;

/// <summary>
/// The bushes, the stones, the flowers and the high grass of one tile, in groups. The kind of the ground says how many
/// there are: high grass stands where the ground shows it, and the stones lie on the hills.
/// </summary>
/// <param name="relief">The shape of the land.</param>
/// <param name="kinds">The kinds of the ground.</param>
/// <param name="forest">How much ground is under trees.</param>
/// <param name="found">The list that gets the plants.</param>
internal sealed class Meadow(Relief relief, GroundKinds kinds, float[] forest, List<(PlantKind Kind, Copy Copy)> found)
{
    private static readonly Color[] Petals =
        [new("f4ead2"), new("e8574a"), new("f2c94c"), new("b48ad6"), new("f0a6b8"), new("7f9be0")];

    // A hard thing of a tile and one of the next tile can come this near to each other, in areas of a group.
    private static readonly int Beside = Mathf.CeilToInt(((2 * PlantGroups.Most) + 3) / PlantGroups.Slot);

    // The bushes and the stones: their middle and their radius. Nothing else stands in them.
    private readonly List<(Vector2 Place, float Radius)> _solid = [];

    // The groups of the next tile are here only for their hard things. That tile draws them itself.
    private bool _isBeside;

    /// <summary>Fills an area in metres. Its plants can stand up to <see cref="PlantGroups.Most"/> outside.</summary>
    public void Fill(Rect2 area)
    {
        var (left, top) = (Mathf.RoundToInt(area.Position.X / PlantGroups.Slot), Mathf.RoundToInt(area.Position.Y / PlantGroups.Slot));
        var side = Mathf.RoundToInt(area.Size.X / PlantGroups.Slot);
        void Each(int around, Action<int, int> plant)
        {
            for (var row = -around; row < side + around; row++)
            {
                for (var column = -around; column < side + around; column++)
                {
                    _isBeside = row < 0 || column < 0 || row >= side || column >= side;
                    plant(left + column, top + row);
                }
            }
        }

        // The large things come first, because the small ones go around them.
        Each(Beside, Shrubs);
        Each(Beside, Stones);
        Each(0, Flowers);
        Each(0, Grass);
    }

    private void Shrubs(int column, int row)
    {
        float Chance(Vector2 at)
        {
            // Most bushes stand at the border of a wood, where they get light.
            var wood = Wood(at);
            var border = Mathf.SmoothStep(0.05f, 0.35f, wood) * (1 - (0.6f * Mathf.SmoothStep(0.5f, 0.9f, wood)));
            return 0.036f + (relief.Sample(kinds.Bare, at.X, at.Y) * 0.07f) + (border * 0.30f) + (relief.Sample(kinds.Gravel, at.X, at.Y) * 0.16f);
        }
        foreach (var member in PlantGroups.Of(column, row, 240, Chance, (1, 5), 2.6f))
        {
            var any = Any(member, 248);
            var size = member.Size * (1.05f + (any * 0.35f));
            Put(member.Number > 0 && any < 0.6f ? PlantKind.LowBush : PlantKind.Bush, member, size, Green(member), radius: size * 0.8f);
        }
    }

    private void Stones(int column, int row)
    {
        float Chance(Vector2 at) => IsStone(at) ? 0.34f : 0.02f + (relief.Sample(kinds.Bare, at.X, at.Y) * 0.07f) + (relief.Sample(kinds.Gravel, at.X, at.Y) * 0.45f);
        foreach (var member in PlantGroups.Of(column, row, 260, Chance, (3, 9), 2.7f))
        {
            var any = Any(member, 268);
            var size = member.Size * (0.55f + (Any(member, 269) * 0.45f));

            // A stone that lies long in the grass is a bit warm and not blue.
            var light = 0.88f + (any * 0.14f);
            Put(size > 0.4f ? PlantKind.Stone : PlantKind.Pebble, member, size, new(light, light * 0.96f, light * 0.88f), radius: size * 0.75f);
        }
    }

    private void Flowers(int column, int row)
    {
        float Chance(Vector2 at) => Mathf.SmoothStep(0.56f, 0.74f, SoftNoise.Rough(at.X / 46, at.Y / 46, 211)) * (1 - (Wood(at) * 0.8f)) * (1 - relief.Sample(kinds.Bare, at.X, at.Y)) * 0.29f;
        var tone = SoftNoise.Hash(column, row, 280);
        foreach (var member in PlantGroups.Of(column, row, 281, Chance, (4, 11), 3.6f))
        {
            // One group has one color, with a few others in it.
            var own = SoftNoise.Smooth(member.Place.X / 30, member.Place.Y / 30, 212) + ((tone - 0.5f) * 0.4f) + (Any(member, 289) > 0.86f ? 0.3f : 0);
            Put(PlantKind.Flowers, member, 0.62f + (member.Size * 0.6f), Green(member), Petals[(int)(Mathf.PosMod(own, 1) * Petals.Length)]);
        }
    }

    private void Grass(int column, int row)
    {
        float Chance(Vector2 at) => IsStone(at)
            ? 0.03f
            : (0.18f + (relief.Sample(kinds.High, at.X, at.Y) * 0.52f)) * (1 - (0.3f * relief.Sample(kinds.Bare, at.X, at.Y))) * (1 - (0.6f * Wood(at)));
        foreach (var member in PlantGroups.Of(column, row, 300, Chance, (2, 9), 3.4f))
        {
            // The grass of a green place is fresh, and that of a dry one is straw.
            var fresh = Mathf.SmoothStep(0.2f, 0.75f, relief.Sample(kinds.Green, member.Place.X, member.Place.Y) + ((Any(member, 308) - 0.5f) * 0.3f));
            Put(PlantKind.TallGrass, member, 0.5f + (member.Size * 0.75f), Green(member) * Colors.White.Lerp(new(0.66f, 0.80f, 0.56f), fresh));
        }
    }

    private void Put(PlantKind kind, Member member, float size, Color tint, Color petal = default, float radius = 0)
    {
        var (x, z) = (member.Place.X, member.Place.Y);
        if (relief.DepthAt(x, z) > Undergrowth.Wet || Undergrowth.IsBeach(relief, x, z) || (kind is not (PlantKind.Stone or PlantKind.Pebble or PlantKind.TallGrass) && IsStone(member.Place)) || (kind != PlantKind.TallGrass && IsClay(member.Place)))
        {
            return;
        }
        var isFree = !_solid.Any(other => other.Place.DistanceTo(member.Place) < other.Radius + radius);
        if (radius > 0)
        {
            // Also one with no room counts. Else its place depends on things far away, and two tiles do not agree.
            _solid.Add((member.Place, radius));
        }
        if (!isFree || _isBeside)
        {
            return;
        }
        found.Add((kind, new(new(x, relief.HeightAt(x, z), z), Any(member, 320) * Mathf.Tau, Vector3.One * size, tint, petal)));
    }

    private float Wood(Vector2 at) => Mathf.Min(relief.Sample(forest, at.X, at.Y), 1);

    private bool IsStone(Vector2 at) => relief.Land.GroundAt(Mathf.RoundToInt(at.X * 1000), Mathf.RoundToInt(at.Y * 1000)) == Ground.Stone;

    private bool IsClay(Vector2 at) => relief.Land.GroundAt(Mathf.RoundToInt(at.X * 1000), Mathf.RoundToInt(at.Y * 1000)) is Ground.Clay or Ground.Ore;

    private static float Any(Member member, int layer) => SoftNoise.Hash(Mathf.FloorToInt(member.Place.X * 97), Mathf.FloorToInt(member.Place.Y * 97), layer);

    private static Color Green(Member member) => Undergrowth.Green(Any(member, 205), Any(member, 206), Any(member, 207));
}
