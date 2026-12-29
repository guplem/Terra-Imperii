using System.Numerics;

namespace Terra.Play.Herding;

/// <summary>
/// The yard of a sheepfold, for the sheep of the picture. All places are in the plan of <c>art/buildings/sheepfold.py</c> and of <c>timber/sheepfold.py</c>:
/// x to the right and y to the back, in metres. A change of the yard in one of them needs the same change in the other one and here.
/// </summary>
/// <param name="ToWorld">From the plan to the land.</param>
/// <param name="Middle">The middle of the site, where the rules have the flock at home. The plan has its own middle near it.</param>
/// <param name="Width">The width of the site, in metres of the land.</param>
/// <param name="Depth">The depth of the site.</param>
public sealed class Pen(Matrix3x2 ToWorld, Vector2 Middle, float Width, float Depth)
{
    /// <summary>A sheep keeps its middle this far from a wall.</summary>
    private const float Half = 0.4f;

    /// <summary>In the gate, a sheep goes nearer to the posts.</summary>
    private const float GateHalf = 0.9f;

    /// <summary>The wall and the posts of the gate end here.</summary>
    private const float Outside = -5.6f;

    // From here a sheep sees each place of the yard and the gate.
    private static readonly Vector2 Hub = new(0.9f, 0);
    private static readonly Vector2 GateOut = new(0, -6.9f);

    /// <summary>The places where the sheep rest. Two have a roof over them.</summary>
    private static readonly Vector2[] Spots =
    [
        new(-0.4f, 3), new(2.2f, 3.1f), new(3.9f, -0.9f), new(-3.6f, 0), new(-3.9f, -1.7f), new(-4, -3.5f),
        new(-2.1f, -2.6f), new(-1.9f, -0.6f), new(2.3f, -0.9f), new(2.9f, -3.5f), new(4.1f, -2.5f), new(-0.5f, 1.5f),
    ];

    // The room, the barrel, the trough, the bench with the fleece, the baskets, the open gate, the line with wool, the rack and the straw in the corner.
    private static readonly (float Left, float Low, float Right, float High)[] Things =
    [
        (-9, 1, -2.2f, 9), (-2.2f, 1.5f, -1.45f, 2.2f), (-5.8f, -2.9f, -4.95f, -0.3f), (3.05f, 0, 3.65f, 1.5f), (4, 0.15f, 4.85f, 1.7f),
        (1.15f, -4.9f, 1.65f, -2.45f), (5, -4.1f, 9, -0.7f), (-1.9f, 4.1f, 9, 9), (4.7f, 3.7f, 9, 9),
        (-1.8f, 2.2f, -1.6f, 2.4f), (0.8f, 2.2f, 1, 2.4f), (3.3f, 2.2f, 3.5f, 2.4f), (5.8f, 2.2f, 6, 2.4f),
    ];

    private readonly Matrix3x2 _toPlan = Matrix3x2.Invert(ToWorld, out var back) ? back : throw new ArgumentException("A yard needs a size.");
    private readonly float _reach = MathF.Max(Width, Depth) / 2;

    public Vector2 Middle { get; } = Middle;

    public static int Places => Spots.Length;

    public Vector2 Spot(int number) => Vector2.Transform(Spots[number % Spots.Length], ToWorld);

    /// <summary>The place is on the ground of the sheepfold or in its gate.</summary>
    public bool Covers(Vector2 at)
    {
        if (Vector2.Distance(at, this.Middle) > _reach * 1.5f)
        {
            return false;
        }
        var place = Vector2.Transform(at, _toPlan);
        return MathF.Abs(place.X) < 6.8f && place.Y is > -6.7f and < 5.8f;
    }

    /// <summary>A sheep can stand here: in the yard with nothing in the way, or in the gate.</summary>
    public bool IsFree(Vector2 at)
    {
        var place = Vector2.Transform(at, _toPlan);
        if (place.Y < -5.2f)
        {
            // Before the wall, where the way from the gate begins.
            return place.Y < Outside || MathF.Abs(place.X) < GateHalf;
        }
        var isInside = MathF.Abs(place.X) < 6 - Half && place.Y > -4.6f + Half;
        return (isInside || MathF.Abs(place.X) < GateHalf)
            && !Things.Any(thing => place.X > thing.Left - Half && place.X < thing.Right + Half && place.Y > thing.Low - Half && place.Y < thing.High + Half);
    }

    /// <summary>
    /// The next point on the way through the yard, for a sheep that does not see its goal. It is null for a sheep that is
    /// out of the gate and does not come in.
    /// </summary>
    public Vector2? Toward(Vector2 from, Vector2 goal, Func<Vector2, Vector2, bool> sees)
    {
        var (hub, gate) = (Vector2.Transform(Hub, ToWorld), Vector2.Transform(GateOut, ToWorld));
        return Covers(goal) ? (sees(from, hub) ? hub : Covers(from) ? gate : null)
            : !Covers(from) || Vector2.Transform(from, _toPlan).Y < Outside ? null
            : sees(from, gate) ? gate : hub;
    }
}
