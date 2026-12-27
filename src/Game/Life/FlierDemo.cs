using Godot;
using Terra.Game.Land;

namespace Terra.Game.Life;

/// <summary>A row of birds, dolphins and fish to look at their shapes: `--fliers=30,-12`, in metres from the first village.</summary>
public sealed partial class FlierDemo(LandView land, Vector2 at) : Node3D
{
    // Stands, picks, starts, beats down, beats up, glides, and lands.
    private static readonly Pose[] Looks = [new(0, 0, 1), new(0, 0, 1, -1), new(0.6f, 1, 0.5f, 1), new(-1.2f, 1), new(1.3f, 1), new(0, 0), new(0.9f, 1, 0, 1)];

    private static readonly (BirdKind Kind, float Apart, float High)[] Birds = [(BirdKind.Thrush, 0.95f, 0), (BirdKind.Gull, 2, 1.6f)];

    public FlierDemo()
        : this(null!, default)
    {
    }

    public override void _Ready()
    {
        var floor = new Vector3(at.X, land.HeightAt(at.X, at.Y), at.Y);
        foreach (var (kind, apart, high) in Birds)
        {
            var birds = new Creatures(SmallBirds.Paint(land, kind), BirdShape.Build(kind), Looks.Length);
            AddChild(birds);
            for (var i = 0; i < Looks.Length; i++)
            {
                var place = floor + new Vector3((i - 3) * apart, high + kind.Stands, high * -0.5f);
                birds.Set(i, place, new(0.75f, i == Looks.Length - 1 ? 0.5f : 0, 0.65f), 1, Looks[i]);
            }
        }
        Swimmer(SwimmerShape.Dolphin(), Vector3.Up, floor + new Vector3(-2.2f, 3.2f, -3), 3);
        Swimmer(SwimmerShape.Fish(), Vector3.Right, floor + new Vector3(2.4f, 3.2f, -3), 1.5f);
    }

    private void Swimmer(ArrayMesh mesh, Vector3 beats, Vector3 place, float size)
    {
        var paint = land.Paint("res://Life/swimmer.gdshader");
        paint.SetShaderParameter("beats", beats);
        var animals = new Creatures(paint, mesh, 1);
        AddChild(animals);
        animals.Set(0, place, new(-0.8f, 0.2f, 0.35f), size, new(1, 0.18f, 0.3f));
    }
}
