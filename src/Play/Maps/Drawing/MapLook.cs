using System.Globalization;
using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>A line of water beside the coast.</summary>
/// <param name="Away">The units from the coast.</param>
/// <param name="Width">The units of its width.</param>
/// <param name="Cover">How strong it is, from 0 to 1.</param>
/// <param name="Lift">How often the pen lifts from the paper, from 0 to 1. Null draws the whole line at once.</param>
internal sealed record WaterLine(float Away, float Width, float Cover, float? Lift = null);

/// <summary>What the map is drawn on.</summary>
/// <param name="Fibers">How clear the strips and fibers of papyrus are, from 0 to 1.</param>
/// <param name="Skin">How clear the clouds and grains of parchment are, from 0 to 1.</param>
internal sealed record MapGround(float Fibers, float Skin);

/// <summary>All values of a <see cref="MapStyle"/>. The same hand draws with each row of this table.</summary>
internal sealed record MapLook
{
    private static readonly Dictionary<MapStyle, MapLook> _all = new()
    {
        [MapStyle.Atlas] = new()
        {
            Ground = new(1, 0),
            Border = MapBorder.Meander,
            Paper = Color("efdcb2"),
            Ink = Color("43291c"),
            SeaNear = Color("7fa9a6"),
            SeaFar = Color("55858f"),
            SeaOfCard = Color("55858f"),
            SeaCover = (0.9f, 0.9f),
            Water = Color("dbe5d8"),
            WaterLines = [new(8, 1.5f, 0.75f), new(18, 1.5f, 0.6f)],
            Waves = 0.5f,
            River = Color("66969b"),
            Plain = Color("b9c07a"),
            Slope = Color("d9a45e"),
            Shade = Color("96592f"),
            Leaf = Color("748f4c"),
            Needle = Color("4f7550"),
            LeafShade = Color("4a6034"),
            Rock = Color("cdc5b8"),
            Red = Color("a94634"),
            OtherWinds = Color("d0a24a"),
            Paint = 0.72f,
        },
        [MapStyle.Papyrus] = new()
        {
            Ground = new(1, 0),
            Border = MapBorder.Wave,
            Paper = Color("ecd9ae"),
            Ink = Color("4a2c1a"),
            SeaNear = Color("9fc3bb"),
            SeaFar = Color("c3d0b4"),
            SeaOfCard = Color("7fb0ae"),
            SeaCover = (0.75f, 0.35f),
            Water = Color("425f63"),
            WaterLines = Wide(0.85f),
            Waves = 0,
            River = Color("84aeab"),
            Plain = Color("c3c583"),
            Slope = Color("dfb878"),
            Shade = Color("a8713f"),
            Leaf = Color("8f9f58"),
            Needle = Color("6f8a5a"),
            LeafShade = Color("5d6e3c"),
            Rock = Color("cfc6b4"),
            Red = Color("a8432a"),
            OtherWinds = Color("3f7480"),
            Paint = 0.62f,
        },
        [MapStyle.Ink] = new()
        {
            Ground = new(0, 1),
            Border = MapBorder.Scale,
            Paper = Color("eedfc0"),
            Ink = Color("54331f"),
            SeaNear = Color("c9d2c0"),
            SeaFar = Color("e6dcc0"),
            SeaOfCard = Color("b3c5b9"),
            SeaCover = (0.6f, 0.27f),
            Water = Color("5a6868"),
            WaterLines = Wide(0.8f),
            Waves = 0,
            River = Color("a5b7ae"),
            Plain = Color("dcd4a4"),
            Slope = Color("e6cfa2"),
            Shade = Color("b08a60"),
            Leaf = Color("c0be8c"),
            Needle = Color("a9b088"),
            LeafShade = Color("8c8a5c"),
            Rock = Color("dcd2bf"),
            Red = Color("9c4530"),
            OtherWinds = Color("5d7d84"),
            Paint = 0.45f,
        },
    };

    public required MapGround Ground { get; init; }

    public required MapBorder Border { get; init; }

    public required Vector3 Paper { get; init; }

    public required Vector3 Ink { get; init; }

    public required Vector3 SeaNear { get; init; }

    public required Vector3 SeaFar { get; init; }

    /// <summary>The sea in a picture for a card. It is stronger, because a small picture has no room for lines of water.</summary>
    public required Vector3 SeaOfCard { get; init; }

    /// <summary>How much of the paper the paint of the sea covers, at the coast and far from it.</summary>
    public required (float Near, float Far) SeaCover { get; init; }

    /// <summary>The lines of the water.</summary>
    public required Vector3 Water { get; init; }

    public required IReadOnlyList<WaterLine> WaterLines { get; init; }

    /// <summary>How strong the small waves of the open sea are. 0 leaves them out.</summary>
    public required float Waves { get; init; }

    public required Vector3 River { get; init; }

    public required Vector3 Plain { get; init; }

    public required Vector3 Slope { get; init; }

    public required Vector3 Shade { get; init; }

    public required Vector3 Leaf { get; init; }

    public required Vector3 Needle { get; init; }

    public required Vector3 LeafShade { get; init; }

    public required Vector3 Rock { get; init; }
    public Vector3 Clay { get; init; } = Color("b9633f");

    /// <summary>The sail, the flag and the main winds.</summary>
    public required Vector3 Red { get; init; }

    public required Vector3 OtherWinds { get; init; }

    /// <summary>How strong the paint of the land is.</summary>
    public required float Paint { get; init; }

    public static MapLook Of(MapStyle style) => _all[style];

    public static Vector3 Color(string name)
    {
        var value = int.Parse(name, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector3(value >> 16, (value >> 8) & 255, value & 255) / 255;
    }

    // Lines that go far into the sea. Each one is thinner and has more gaps than the one before.
    private static WaterLine[] Wide(float cover) =>
        [new(7, 1.3f, cover, 0), new(15.5f, 1.2f, cover * 0.9f, 0.17f), new(26, 1.1f, cover * 0.8f, 0.33f), new(39, 1, cover * 0.7f, 0.5f), new(55, 1, cover * 0.6f, 0.67f), new(74, 0.9f, cover * 0.5f, 0.83f)];
}
