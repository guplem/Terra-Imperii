using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>What the potter makes, from code: round, with a wide neck and a dark line that a hand painted.</summary>
internal static class PotMeshes
{
    private static readonly Color Clay = new("bd6a45");
    private static readonly Color Paint = new("5b3326");
    private static readonly Color Dark = new("3b231b");

    public static void Pot(Sculpt sculpt) => Turned(sculpt, 1, 10);

    /// <summary>For a small button: the same pot, large and round, with a lid.</summary>
    public static void Sign(Sculpt sculpt)
    {
        Turned(sculpt, 2.2f, 20);
        sculpt.Tube(new(0, 0.9f, 0), new(0, 0.97f, 0), 0.31f, 0.2f, 20, Clay.Darkened(0.1f), Clay.Lightened(0.15f));
        sculpt.Tube(new(0, 0.97f, 0), new(0, 1.07f, 0), 0.06f, 0.09f, 12, Clay, Clay.Lightened(0.2f));
        GoodMeshes.Disc(sculpt, new(0, 1.07f, 0), Vector3.Up, 0.09f, 12, Clay.Lightened(0.2f), Clay.Lightened(0.1f));
        GoodMeshes.Disc(sculpt, new(0, 0.97f, 0), Vector3.Up, 0.2f, 20, Clay, Clay.Lightened(0.15f));
    }

    private static void Turned(Sculpt sculpt, float size, int sides)
    {
        (float High, float Wide)[] rings = [(0, 0.09f), (0.07f, 0.15f), (0.17f, 0.19f), (0.21f, 0.192f), (0.29f, 0.165f), (0.35f, 0.115f), (0.4f, 0.14f)];
        for (var i = 1; i < rings.Length; i++)
        {
            var color = i == 3 ? Paint : Clay;
            sculpt.Tube(new(0, rings[i - 1].High * size, 0), new(0, rings[i].High * size, 0), rings[i - 1].Wide * size, rings[i].Wide * size, sides, color.Darkened(0.1f), color.Lightened(0.06f));
        }
        GoodMeshes.Disc(sculpt, new(0, 0.37f * size, 0), Vector3.Up, 0.12f * size, sides, Dark, Clay.Darkened(0.3f));
    }
}
