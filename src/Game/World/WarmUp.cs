using Godot;

namespace Terra.Game.World;

/// <summary>
/// Shows things for the first frames, too small to see, and then removes them. So the card knows their materials
/// before the game needs them, and the picture does not stop later.
/// </summary>
internal sealed partial class WarmUp : Node3D
{
    private const ulong Frames = 8;
    private static ulong _until = Frames;

    /// <summary>These are the first frames of a city. All that appears later in the game shows once, with no size or no light.</summary>
    public static bool IsOn => Engine.GetProcessFrames() < _until;

    /// <summary>The parts of a city wake one after another now. All of them wait for <see cref="Begin"/>.</summary>
    public static void Hold() => _until = ulong.MaxValue;

    /// <summary>The first frame of a whole city comes.</summary>
    public static void Begin() => _until = Engine.GetProcessFrames() + Frames;

    public WarmUp(params GeometryInstance3D[] things)
    {
        foreach (var thing in things)
        {
            thing.CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
            AddChild(thing);
        }
        Transform = new(Basis.FromScale(Vector3.One * 1e-4f), Vector3.Down * 50);
    }

    public override void _Process(double delta)
    {
        if (!IsOn)
        {
            QueueFree();
        }
    }
}
