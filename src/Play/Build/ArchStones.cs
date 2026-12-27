using System.Numerics;

namespace Terra.Play.Build;

/// <summary>One stone of a bridge: its place in the ready bridge, and its size to the side, up and along when it lies flat.</summary>
public sealed record ArchStone(DeckItem Item, DeckPose Rest, Vector3 Size)
{
    public Vector3 Middle { get; } = (Rest.Tail + Rest.Front) / 2;
}

/// <summary>
/// Where each stone of `stone-bridge.py` lies. A test compares the numbers with the model. In the model, a piece goes from
/// 0 along the bridge, and the last ramp is the first one turned around.
/// </summary>
public static class ArchStones
{
    public const float Arch = 6;
    public const float Ramp = 4;
    public const int Wedges = 13;
    public const int Courses = 6;
    public const int Rows = 6;

    /// <summary>The courses of the sharp ends of a pier. They stand higher than the river.</summary>
    public const int Noses = 8;

    /// <summary>The height at which an arch begins.</summary>
    public const float Spring = -3.02f;

    private const float Side = 2.12f;
    private const float Round = 2.3f;
    private const float Thick = 0.46f;
    private const float Deep = -6.4f;
    private const float Course = (Spring + 0.05f - Deep) / Courses;
    private const float High = 0.47f;
    private const float WallTop = -0.16f;
    private const float Quarter = Side / 2;

    /// <summary>The stones of one part of a span, in the order of the work.</summary>
    /// <param name="work">The parts of the bridge.</param>
    /// <param name="part">The part.</param>
    /// <param name="span">The number of the span.</param>
    public static IReadOnlyList<ArchStone> Of(DeckWork work, DeckPart part, int span)
    {
        var (from, to) = (work.Ends[span], work.Ends[span + 1]);
        var isRamp = work.IsRamp(span);
        var isBack = work.IsLast(span);
        var stretch = (to - from) / (isRamp ? Ramp : Arch);
        ArchStone At(int number, Vector3 middle, Vector3 size, Vector3? along = null)
        {
            var half = (along ?? Vector3.UnitZ) * (size.Z / 2);
            Vector3 Put(Vector3 point) => isBack ? new(-point.X, point.Y, to - (point.Z * stretch))
                : part == DeckPart.Pier || (part == DeckPart.Abutment && isRamp) ? new(point.X, point.Y, to + point.Z)
                : new(point.X, point.Y, from + (point.Z * stretch));
            var (tail, front) = (Put(middle - half), Put(middle + half));
            if (isBack && part == DeckPart.Abutment)
            {
                (tail, front) = (new(tail.X, tail.Y, from - (middle - half).Z), new(front.X, front.Y, from - (middle + half).Z));
            }

            // The thing goes with its front ahead, also on the last ramp.
            return new(new(part, span, number), isBack ? new(front, tail) : new(tail, front), size);
        }
        var cells = (int)(isRamp ? Ramp : Arch);
        return part switch
        {
            DeckPart.Pier => [.. PierStones().OrderBy(stone => stone.Number).Select(stone => At(stone.Number, stone.Middle, stone.Size))],
            DeckPart.Abutment => [.. AbutmentStones().Select(stone => At(stone.Number, stone.Middle, stone.Size))],
            DeckPart.Ring => [.. Enumerable.Range(0, Wedges).Select(Inward).SelectMany(wedge => Enumerable.Range(0, 4).Select(k =>
                At((wedge * 4) + k, Curve(wedge) with { X = (k - 1.5f) * Quarter }, new(Quarter, Thick, 0.6f), Turn(wedge))))],
            DeckPart.Wall => [.. WallStones(cells, isRamp, span == 1, isRamp || work.IsLast(span + 1)).Select(stone => At(stone.Number, stone.Middle, stone.Size))],
            DeckPart.Band => [.. Sides(cells).Select(at => At((at.Side * 10) + at.I, new(Sign(at.Side) * (Side - 0.13f), -0.06f, at.I + 0.5f), new(0.62f, 0.19f, 1)))],
            DeckPart.Fill => [.. Enumerable.Range(0, cells).Select(i => At(i, new(0, -0.24f, i + 0.5f), new(3.2f, 0.3f, 1)))],
            DeckPart.Paving => [.. Enumerable.Range(0, cells).SelectMany(row => Enumerable.Range(0, 5).Select(i =>
                At((row * 5) + i, new((i + 0.5f + (row % 2 == 0 ? -0.2f : 0.2f) - 2.5f) * 0.69f, -0.05f, row + 0.5f), new(0.69f, 0.08f, 1))))],
            DeckPart.Parapet => [.. ParapetStones(cells).Select(stone => At(stone.Number, stone.Middle, stone.Size))],
            DeckPart.Head => [.. Enumerable.Range(0, 2).SelectMany(side => Enumerable.Range(0, 3).Select(k =>
                At((side * 3) + k, new(Sign(side) * 2.24f, HeadHeight(k), 0), new(0.6f, k == 0 ? 1 : k == 1 ? 0.78f : 0.48f, 0.6f))))],
            _ => [],
        };
    }

    /// <summary>The number of the stone at a place of the model. A thing of one piece has the number 0.</summary>
    /// <param name="part">The part of the piece.</param>
    /// <param name="middle">The middle of the stone in the piece of the model.</param>
    public static int NumberAt(DeckPart part, Vector3 middle)
    {
        var (x, y, z) = (middle.X, middle.Y, middle.Z);
        var side = x < 0 ? 0 : 1;
        var column = Math.Clamp((int)MathF.Floor((x + Side) / Quarter), 0, 3);
        switch (part)
        {
            case DeckPart.Pier:
                var course = Math.Clamp((int)((y - Deep) / Course), 0, Noses) * 10;
                return Math.Abs(x) > Side ? course + 8 + side : course + (column * 2) + (z < 0 ? 0 : 1);
            case DeckPart.Abutment:
                return y < Spring + 0.05f ? (Math.Clamp((int)((y - Deep) / Course), 0, Courses - 1) * 4) + column
                    : (Courses * 4) + (Row(y) * 4) + Math.Clamp((int)MathF.Floor((x + 1.61f) / 0.805f), 0, 3);
            case DeckPart.Ring:
                var angle = MathF.Atan2(y - Spring, (Arch / 2) - z);
                return (Math.Clamp((int)(angle / MathF.PI * Wedges), 0, Wedges - 1) * 4) + column;
            case DeckPart.Wall:
                var row = Row(y);
                return (side * 100) + (row * 10) + (int)MathF.Floor(row % 2 == 0 ? z : z + 0.5f);
            case DeckPart.Band:
                return (side * 10) + (int)z;
            case DeckPart.Fill:
                return (int)z;
            case DeckPart.Paving:
                var line = Math.Max(0, (int)z);
                return (line * 5) + Math.Clamp((int)MathF.Floor((x / 0.69f) + 2.5f - (line % 2 == 0 ? -0.2f : 0.2f)), 0, 4);
            case DeckPart.Parapet:
                return (side * 20) + (y > 0.61f ? 12 + (int)(z / 1.34f) : ((y > 0.32f ? 1 : 0) * 6) + (int)z);
            case DeckPart.Head:
                return (side * 3) + (y < 0.1f ? 0 : y < 0.85f ? 1 : 2);
            case DeckPart.Stage:
                return y < 0.12f ? (z < ArchPlan.StageLength / 2 ? 0 : 4) + (x < -0.5f ? 0 : x < 0 ? 1 : x < 0.5f ? 2 : 3) : 8 + (int)(z * 8 / ArchPlan.StageLength);
            default:
                return 0;
        }
    }

    private static int Sign(int side) => (side * 2) - 1;

    private static int Row(float y) => Math.Clamp((int)((y - (WallTop - (Rows * High))) / High), 0, Rows - 1);

    private static float HeadHeight(int k) => k switch { 0 => -0.4f, 1 => 0.49f, _ => 1.12f };

    private static IEnumerable<(int Side, int I)> Sides(int count) => Enumerable.Range(0, 2).SelectMany(side => Enumerable.Range(0, count).Select(i => (side, i)));

    // From both feet to the last stone in the middle.
    private static int Inward(int i) => i % 2 == 0 ? i / 2 : Wedges - 1 - (i / 2);

    private static float Angle(int wedge) => (wedge + 0.5f) * MathF.PI / Wedges;

    private static Vector3 Curve(int wedge) =>
        new(0, Spring + (MathF.Sin(Angle(wedge)) * (Round + (Thick / 2))), (Arch / 2) - (MathF.Cos(Angle(wedge)) * (Round + (Thick / 2))));

    private static Vector3 Turn(int wedge) => new(0, MathF.Cos(Angle(wedge)), MathF.Sin(Angle(wedge)));

    private static IEnumerable<(int Number, Vector3 Middle, Vector3 Size)> PierStones()
    {
        for (var course = 0; course < Courses; course++)
        {
            var y = Deep + ((course + 0.5f) * Course);
            for (var k = 0; k < 8; k++)
            {
                yield return ((course * 10) + k, new(((k / 2) - 1.5f) * Quarter, y, k % 2 == 0 ? -0.365f : 0.365f), new(Quarter, Course, 0.73f));
            }
        }
        for (var i = 0; i < (Noses + 1) * 2; i++)
        {
            // The last one on each side is the hat.
            var isHat = i / 2 == Noses;
            var y = Deep + (((i / 2) + 0.5f) * Course) + (isHat ? 0.16f : 0);
            yield return ((i / 2 * 10) + 8 + (i % 2), new(Sign(i % 2) * (isHat ? 2.5f : 2.58f), y, 0), new(1.1f, isHat ? 0.9f : Course, 1.4f));
        }
    }

    private static IEnumerable<(int Number, Vector3 Middle, Vector3 Size)> AbutmentStones()
    {
        for (var i = 0; i < Courses * 4; i++)
        {
            yield return (i, new(((i % 4) - 1.5f) * Quarter, Deep + (((i / 4) + 0.5f) * Course), 0.165f), new(Quarter, Course, 1.13f));
        }
        for (var i = 0; i < Rows * 4; i++)
        {
            yield return ((Courses * 4) + i, new(((i % 4) - 1.5f) * 0.805f, WallTop - ((Rows - (i / 4) - 0.5f) * High), -0.22f), new(0.8f, High, 0.4f));
        }
    }

    // The same blocks as `_walls` and `_teeth`: in each second row they begin half a block later.
    private static IEnumerable<(int Number, Vector3 Middle, Vector3 Size)> WallStones(int cells, bool isRamp, bool isFirst, bool isLast)
    {
        for (var row = 0; row < Rows; row++)
        {
            var low = WallTop - ((Rows - row) * High);
            for (var slot = 0; slot <= (row % 2 == 0 ? cells - 1 : cells); slot++)
            {
                var (from, to) = row % 2 == 0 ? (slot, slot + 1f) : (slot - 0.5f, slot + 0.5f);
                from = isRamp || isFirst ? Math.Max(from, 0) : from;
                if (to > cells && !isLast)
                {
                    continue;
                }
                to = Math.Min(to, cells);
                if (isRamp || Shows(from, to, low))
                {
                    for (var side = 0; side < 2; side++)
                    {
                        yield return ((side * 100) + (row * 10) + slot, new(Sign(side) * 1.87f, low + (High / 2), (from + to) / 2), new(0.5f, High, to - from));
                    }
                }
            }
        }
    }

    // The arch cuts the blocks beside it, and takes the place of some.
    private static bool Shows(float from, float to, float low)
    {
        const int steps = 8;
        const float over = Round + (Thick * 0.8f);
        var (first, last) = (float.NaN, float.NaN);
        for (var i = 0; i <= steps; i++)
        {
            var at = from + 0.003f + ((to - from - 0.006f) * i / steps);
            var apart = Math.Min(Math.Abs(at - (Arch / 2)), Math.Min(Math.Abs(at + (Arch / 2)), Math.Abs(at - (Arch * 1.5f))));
            var foot = apart < over ? Spring + MathF.Sqrt((over * over) - (apart * apart)) : low;
            if (Math.Max(foot, low) < low + High - 0.043f)
            {
                (first, last) = (float.IsNaN(first) ? at : first, at);
            }
        }
        return last - first >= 0.12f;
    }

    private static IEnumerable<(int Number, Vector3 Middle, Vector3 Size)> ParapetStones(int cells)
    {
        var tops = cells == 4 ? 3 : 4;
        for (var side = 0; side < 2; side++)
        {
            for (var i = 0; i < 2 * cells; i++)
            {
                yield return ((side * 20) + (i / cells * 6) + (i % cells), new(Sign(side) * 2.1f, 0.177f + (i / cells * 0.29f), (i % cells) + 0.5f), new(0.32f, 0.29f, 1));
            }
            for (var i = 0; i < tops; i++)
            {
                var size = (float)cells / tops;
                yield return ((side * 20) + 12 + i, new(Sign(side) * 2.1f, 0.69f, (i + 0.5f) * size), new(0.46f, 0.17f, size));
            }
        }
    }
}
