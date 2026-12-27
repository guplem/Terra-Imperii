using Godot;
using Terra.Game.Land;

namespace Terra.Game.Buildings;

/// <summary>
/// The stone base below a building on a slope, with steps at the door. Its floor is trodden earth, and the edge stones lie
/// around it.
/// </summary>
internal static class Masonry
{
    private const float Course = 0.42f;
    private const float Step = 0.24f;
    private const float HighestStep = 0.37f;
    private const float Edge = 0.3f; // the width of the stones at the edge of the floor
    private const float Dust = 0.22f; // feet carry the earth over them

    /// <summary>The way from one step to the next one.</summary>
    public const float Tread = 0.36f;

    /// <summary>Half of the width of the stair.</summary>
    public const float HalfStair = 0.95f;

    private const int UsualSteps = 24;
    private const int MostSteps = 80;
    private static readonly Color Light = new("cdbf9f");
    private static readonly Color Shade = new("9c8c72");

    // The light tone of `Paints.Yard`. The alpha says that the floor is earth under the open sky: see `floors.gdshaderinc`.
    private static readonly Color Earth = new(new Color("b08d58"), 0.25f);

    /// <summary>The base in the space of the site. Its top is the floor, at 0.</summary>
    /// <param name="ground">The ground that it carries.</param>
    /// <param name="door">The middle of the stair.</param>
    /// <param name="under">Where the stones end at a place, below the land.</param>
    public static Sculpt Base(Rect2 ground, float door, Func<float, float, float> under, Color? tone = null)
    {
        var floor = tone ?? Earth;
        var sculpt = new Sculpt();
        Vector2[] corners = [ground.Position, new(ground.End.X, ground.Position.Y), ground.End, new(ground.Position.X, ground.End.Y)];
        for (var side = 0; side < 4; side++)
        {
            Wall(sculpt, corners[side], corners[(side + 1) % 4], side, under);
        }
        var top = corners.Select(corner => sculpt.Add(new(corner.X, -0.01f, corner.Y), Vector3.Up, floor with { A = Earth.A })).ToArray();
        sculpt.Face(top[0], top[1], top[2]);
        sculpt.Face(top[0], top[2], top[3]);
        Stairs(sculpt, new Vector3(door, 0, ground.End.Y), under);
        return sculpt;
    }

    // Rows of blocks. Each block is one flat face with its own shade, and it stands out a little more or less.
    private static void Wall(Sculpt sculpt, Vector2 from, Vector2 to, int side, Func<float, float, float> under)
    {
        var along = (to - from).Normalized();
        var way = new Vector3(along.Y, 0, -along.X);
        var length = from.DistanceTo(to);
        var lowest = 0f;
        for (var at = 0f; at <= length; at += 0.5f)
        {
            var place = from + (along * at);
            lowest = Mathf.Min(lowest, under(place.X, place.Y));
        }
        for (var row = 0; row * Course < -lowest; row++)
        {
            var (high, low) = (-row * Course, -(row + 1) * Course);
            var at = -0.05f;
            for (var block = 0; at < length + 0.04f; block++)
            {
                var wide = 0.7f + (SoftNoise.Hash(block, (row * 7) + side, 410) * 0.6f) - (block == 0 ? row % 2 * 0.3f : 0);
                var end = Mathf.Min(at + wide, length + 0.05f);
                var middle = from + (along * (at + end) / 2);
                if (high > under(middle.X, middle.Y))
                {
                    var out1 = 0.03f + (SoftNoise.Hash(block, (row * 5) + side, 411) * 0.05f);
                    var color = Shade.Lerp(Light, 0.25f + (SoftNoise.Hash(block, row + (side * 31), 412) * 0.75f));
                    Block(sculpt, from, along, way, at + 0.02f, end - 0.02f, high - (row == 0 ? -0.004f : 0.015f), low + 0.015f, out1, color);
                    if (row == 0)
                    {
                        EdgeStone(sculpt, from, along, way, at + 0.02f, end - 0.02f, length, color);
                    }
                }
                at = end;
            }
        }
        Block(sculpt, from, along, way, -0.02f, length + 0.02f, -0.02f, lowest, 0, Shade.Darkened(0.35f));
    }

    // The top of a stone at the edge. Two sides meet in a slanted line.
    private static void EdgeStone(Sculpt sculpt, Vector2 from, Vector2 along, Vector3 way, float start, float end, float length, Color color)
    {
        int At(float x, float away) => sculpt.Add(new Vector3(from.X + (along.X * x), 0.004f, from.Y + (along.Y * x)) + (way * away), Vector3.Up, color);
        color = color.Lerp(Earth with { A = 1 }, Dust);
        var (a, b) = (Mathf.Max(start, 0), Mathf.Min(end, length));
        List<int> around = [At(a, 0), At(b, 0)];
        around.AddRange(((float[])[b, length - Edge, Edge, a]).Where(x => x >= a && x <= b).Distinct().Select(x => At(x, -Mathf.Min(Edge, Mathf.Min(x, length - x)))));
        for (var i = 2; i < around.Count; i++)
        {
            sculpt.Face(around[0], around[i - 1], around[i]);
        }
    }

    private static void Block(Sculpt sculpt, Vector2 from, Vector2 along, Vector3 way, float start, float end, float high, float low, float proud, Color color)
    {
        Vector3 At(float x, float y, float away) => new Vector3(from.X + (along.X * x), y, from.Y + (along.Y * x)) + (way * away);
        const float slant = 0.03f;
        var front = (int[])
        [
            sculpt.Add(At(start + slant, high - slant, proud), way, color), sculpt.Add(At(end - slant, high - slant, proud), way, color),
            sculpt.Add(At(end - slant, low + slant, proud), way, color.Darkened(0.1f)), sculpt.Add(At(start + slant, low + slant, proud), way, color.Darkened(0.1f)),
        ];
        sculpt.Face(front[0], front[1], front[2]);
        sculpt.Face(front[0], front[2], front[3]);
        if (proud <= 0)
        {
            return;
        }
        var crown = (int[])
        [
            sculpt.Add(At(start, high, 0), Vector3.Up, color.Lightened(0.1f)), sculpt.Add(At(end, high, 0), Vector3.Up, color.Lightened(0.1f)),
            sculpt.Add(At(end - slant, high - slant, proud), Vector3.Up, color.Lightened(0.1f)), sculpt.Add(At(start + slant, high - slant, proud), Vector3.Up, color.Lightened(0.1f)),
        ];
        sculpt.Face(crown[0], crown[1], crown[2]);
        sculpt.Face(crown[0], crown[2], crown[3]);
    }

    public static void Stairs(Sculpt sculpt, Vector3 door, Func<float, float, float> under)
    {
        foreach (var (near, high, ground, i) in Steps(door, under))
        {
            var color = Shade.Lerp(Light, 0.5f + (SoftNoise.Hash(i, 3, 413) * 0.5f));

            // Each step is a little wider than the one above it, else their sides lie in one plane and flicker.
            var wide = HalfStair + (i * 0.008f);
            BoxOf(sculpt, new(door.X - wide, ground - 0.4f, near - 0.02f), new(door.X + wide, high, near + Tread + 0.06f), color);
        }
    }

    /// <summary>
    /// The steps from the door to the land. On a hill that falls almost as fast as the stair, the steps are higher, so
    /// that the stair is not too long. It never ends in the air.
    /// </summary>
    public static IReadOnlyList<(float Near, float High, float Ground, int Number)> Steps(Vector3 door, Func<float, float, float> under)
    {
        List<(float, float, float, int)> steps = [];
        for (var rise = Step; rise <= HighestStep; rise += 0.03f)
        {
            steps.Clear();
            for (var i = 0; i < MostSteps; i++)
            {
                var (near, high) = (door.Z + (i * Tread), (-(i + 1) * rise) + 0.1f);
                var ground = under(door.X, near + Tread) + 0.35f;
                if (high < ground - 0.05f)
                {
                    break;
                }
                steps.Add((near, high, ground, i));
            }
            if (steps.Count <= UsualSteps)
            {
                break;
            }
        }
        return steps;
    }

    /// <summary>A box with five visible sides.</summary>
    public static void BoxOf(Sculpt sculpt, Vector3 low, Vector3 high, Color color)
    {
        void Side(Vector3 way, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint)
        {
            var (p, q, r, s) = (sculpt.Add(a, way, paint), sculpt.Add(b, way, paint), sculpt.Add(c, way, paint), sculpt.Add(d, way, paint));
            sculpt.Face(p, q, r);
            sculpt.Face(p, r, s);
        }
        var dark = color.Darkened(0.12f);
        Side(Vector3.Up, new(low.X, high.Y, low.Z), new(high.X, high.Y, low.Z), high, new(low.X, high.Y, high.Z), color.Lightened(0.06f));
        Side(Vector3.Back, new(low.X, low.Y, high.Z), new(high.X, low.Y, high.Z), high, new(low.X, high.Y, high.Z), color);
        Side(Vector3.Forward, low, new(high.X, low.Y, low.Z), new(high.X, high.Y, low.Z), new(low.X, high.Y, low.Z), dark);
        Side(Vector3.Right, new(high.X, low.Y, low.Z), new(high.X, low.Y, high.Z), high, new(high.X, high.Y, low.Z), dark);
        Side(Vector3.Left, low, new(low.X, low.Y, high.Z), new(low.X, high.Y, high.Z), new(low.X, high.Y, low.Z), dark);
    }
}
