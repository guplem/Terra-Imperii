using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>The ground below feet and wheels where canals are: the bed of a ditch, or the bridge over it.</summary>
internal sealed record CanalFloor(ChannelShape Shape, HashSet<Cell> Bridges)
{
    // The loose earth of a site lies about one metre over the end of the ditch, so the feet must be up before it. In metres.
    private const float Up = 0.2f;
    private const float Down = 1.2f;

    /// <summary>The clock of the canals. A new cell sinks, and its water comes later.</summary>
    public Func<float> Now { get; init; } = () => float.MaxValue;

    /// <summary>Where people still dig. The earth there is whole, and a little of it lies over the end of the ditch.</summary>
    public IReadOnlySet<Cell> Sites { get; init; } = new HashSet<Cell>();

    /// <summary>The height below a foot.</summary>
    public float At(float x, float z, float ground) => IsBridge(x, z) ? ground
        : (float)(Shape.FloorAt(x, z, ground, Now()) is { } floor ? ground + ((floor - ground) * FromSite(x, z)) : ground);

    /// <summary>The height of the water that the player sees around a foot, or null outside a canal. A dry one has it far below.</summary>
    public float? WaterAt(float x, float z) => IsBridge(x, z) || Shape.At(x, z) is not { Side: < ChannelShape.Edge } ? null
        : (float?)Shape.WaterAt(x, z, Now()) ?? float.MinValue;

    /// <summary>
    /// The heights below a cart. It rolls only on the land and on bridges, and both are as high as the ground. But a wheel
    /// can hang a little over the edge, and then the bed of the ditch beside it must not count.
    /// </summary>
    /// <param name="middle">The middle between the wheels.</param>
    /// <param name="ground">The height of the land at a place.</param>
    public Func<float, float, float> BelowWheels(Vector2 middle, Func<float, float, float> ground) =>
        Shape.Has(CellAt(middle.X, middle.Y)) && !IsBridge(middle.X, middle.Y) ? (x, z) => At(x, z, ground(x, z)) : ground;

    // 0 on the earth of a site and 1 away from it. Between them, the feet climb out of the ditch and do not go through the earth.
    private float FromSite(float x, float z)
    {
        var cell = CellAt(x, z);
        if (Sites.Count == 0 || Sites.Contains(cell))
        {
            return Sites.Count == 0 ? 1 : 0;
        }
        var (left, top) = (x - (cell.C * Relief.Cell), z - (cell.R * Relief.Cell));
        var near = Down;
        foreach (var (c, r, far) in (ReadOnlySpan<(int, int, float)>)[(-1, 0, left), (1, 0, Relief.Cell - left), (0, -1, top), (0, 1, Relief.Cell - top)])
        {
            near = Sites.Contains(new(cell.C + c, cell.R + r)) ? Math.Min(near, far) : near;
        }
        return Mathf.SmoothStep(Up, Down, near);
    }

    public bool IsBridge(float x, float z) => Bridges.Contains(CellAt(x, z));

    private static Cell CellAt(float x, float z) => new(Mathf.FloorToInt(x / Relief.Cell), Mathf.FloorToInt(z / Relief.Cell));
}
