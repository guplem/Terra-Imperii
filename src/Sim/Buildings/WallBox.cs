using Terra.Sim.Core;

namespace Terra.Sim.Buildings;

/// <summary>
/// The outline of a building at any angle, in millimetres. It has its own two lines: aside goes along the front, and ahead
/// goes from the middle out of the front.
/// </summary>
internal readonly struct WallBox
{
    private readonly Position _middle;
    private readonly long _sin;
    private readonly long _cos;

    public WallBox(Position middle, int degrees, int width, int depth)
    {
        (_middle, _sin, _cos) = (middle, Compass.Sin(degrees), Compass.Cos(degrees));
        (HalfWide, HalfDeep) = (width / 2, depth / 2);
    }

    public int HalfWide { get; }

    public int HalfDeep { get; }

    public (long Aside, long Ahead) Into(Position at)
    {
        var (x, z) = ((long)at.X - _middle.X, (long)at.Z - _middle.Z);
        return (Whole((x * _cos) + (z * _sin)), Whole((z * _cos) - (x * _sin)));
    }

    public Position Out(long aside, long ahead) =>
        new(_middle.X + (int)Whole((aside * _cos) - (ahead * _sin)), _middle.Z + (int)Whole((aside * _sin) + (ahead * _cos)));

    /// <summary>Between the walls. A place on the line of a wall is outside.</summary>
    public bool Holds(Position at) => Into(at) is var (aside, ahead) && Math.Abs(aside) < HalfWide && Math.Abs(ahead) < HalfDeep;

    /// <summary>From the nearest wall to a place inside. It is 0 or less outside.</summary>
    public long Deep(Position at) => Into(at) is var (aside, ahead) ? Math.Min(HalfWide - Math.Abs(aside), HalfDeep - Math.Abs(ahead)) : 0;

    /// <summary>From the nearest wall to a place outside. It is 0 inside.</summary>
    public long Far(Position at)
    {
        var (aside, ahead) = Into(at);
        var (x, z) = (Math.Max(0, Math.Abs(aside) - HalfWide), Math.Max(0, Math.Abs(ahead) - HalfDeep));
        return WholeMath.Root((x * x) + (z * z));
    }

    /// <summary>The place itself, or the nearest one outside with this much air to the walls.</summary>
    public Position Clear(Position at, int air)
    {
        var (aside, ahead) = Into(at);
        var (x, z) = (Math.Abs(aside) - HalfWide, Math.Abs(ahead) - HalfDeep);
        if (x >= air || z >= air)
        {
            return at;
        }
        if (x > 0 && z > 0)
        {
            // Around a corner, everybody keeps the same distance from it.
            var far = WholeMath.Root((x * x) + (z * z));
            if (far >= air)
            {
                return at;
            }
            (x, z) = (((x * air) + far - 1) / far, ((z * air) + far - 1) / far);
        }
        else if (x > z)
        {
            x = air;
        }
        else
        {
            z = air;
        }
        return Out(aside < 0 ? -HalfWide - x : HalfWide + x, ahead < 0 ? -HalfDeep - z : HalfDeep + z);
    }

    /// <summary>The two outlines have ground together. Two walls that only touch have none.</summary>
    public bool Overlaps(WallBox other) => !IsApart(this, other) && !IsApart(other, this);

    // One of the four walls has all of the other outline on its far side. A table of whole numbers is only nearly exact, so
    // two walls side by side may share some millimetres.
    private static bool IsApart(WallBox one, WallBox other)
    {
        const int touch = 20;
        var (aside, ahead) = one.Into(other._middle);
        var cos = Math.Abs((one._cos * other._cos) + (one._sin * other._sin));
        var sin = Math.Abs((one._sin * other._cos) - (one._cos * other._sin));
        long Reach(long wide, long deep) => ((other.HalfWide * wide) + (other.HalfDeep * deep)) / Compass.One / Compass.One;
        return Math.Abs(aside) + touch >= one.HalfWide + Reach(cos, sin) || Math.Abs(ahead) + touch >= one.HalfDeep + Reach(sin, cos);
    }

    private static long Whole(long value) => (value + (Compass.One / 2)) >> 16;
}
