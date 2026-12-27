using Godot;

namespace Terra.Game.Land;

/// <summary>
/// The leaves of a tree near the camera. They lie on the faces of the crown like the tiles of a roof, so they never
/// float, and the tree keeps its outline when its detail changes. Each kind has its own form of leaf.
/// </summary>
internal static class NearLeaves
{
    /// <summary>Up to here a tree has all its leaves, and up to the end it has the simple ones, in metres.</summary>
    public const float Whole = 25;
    public const float End = 48;

    // A leaf is dark where it begins, because the leaves around it hide the sky there. The same is true between two balls
    // of the crown, and it makes them look like large branches.
    private const float RootDark = 0.72f;
    private const float GapDark = 0.70f;

    // The simple form is darker where leaves lie on it, so a gap between them looks deep.
    private const float InsideDark = 0.88f;

    // A leaf ends at most so far over the crown, so the tree does not grow when it gets its leaves. Under the top, a leaf
    // uses only a part of the room over it. If all of them ended at one height, a cypress would look cut.
    private const float MostOver = 0.2f;
    private const float RoomUsed = 0.75f;

    // A little farther away, a pointed leaf is a single triangle. It is wider, so it covers the same. Light and dark are less
    // different, or they look like spots.
    private const float FarWide = 1.25f;
    private const float FarDepth = 0.75f;

    // The place of the outer corners of a round leaf, and their part of its width.
    private const float RoundEnd = 0.78f;
    private const float RoundWide = 0.76f;

    private static readonly Color SilverBack = new("cdd4b8");

    /// <summary>The form of the leaves of one kind.</summary>
    /// <param name="Dense">The leaves on one square metre of the crown.</param>
    /// <param name="Long">The middle length in metres.</param>
    /// <param name="Wide">The width as a part of the length.</param>
    /// <param name="Shoulder">The place of the widest part: 0 is the root and 1 is the tip.</param>
    /// <param name="Lift">How much the tip stands off from the crown.</param>
    /// <param name="Spread">The largest turn to the side, in radians.</param>
    /// <param name="Rise">1 when the leaves point up the crown, and -1 when they hang.</param>
    /// <param name="Kept">The part of the leaves that a tree still has a little farther away.</param>
    /// <param name="Below">The part of the leaves that also grows on the lower side.</param>
    /// <param name="Silver">The most of the pale back that a leaf shows.</param>
    /// <param name="IsRound">A round leaf has one triangle more than a pointed one, and no root.</param>
    /// <param name="Depth">How different light and dark are: 0 gives all leaves one tone.</param>
    public readonly record struct Form(
        float Dense, float Long, float Wide, float Shoulder, float Lift, float Spread, float Rise, float Kept, float Below = 1, float Silver = 0, bool IsRound = false, float Depth = 1);

    /// <summary>The leaves of a kind of tree.</summary>
    public static Form Of(TreeShape shape) => shape switch
    {
        TreeShape.Oak => new(2.95f, 0.76f, 0.98f, 0.28f, 0.22f, 1.0f, -1, 0.86f, IsRound: true),
        TreeShape.Ash => new(7.0f, 0.60f, 0.50f, 0.42f, 0.22f, 0.45f, -1, 0.60f),
        TreeShape.Olive => new(7.8f, 0.58f, 0.46f, 0.42f, 0.32f, 1.1f, 1, 0.45f, Silver: 0.36f),
        TreeShape.StonePine => new(6.0f, 0.62f, 0.34f, 0.35f, 0.50f, 1.5f, 1, 0.45f, Below: 0.5f),
        TreeShape.Fir => new(4.4f, 0.78f, 0.31f, 0.35f, 0.10f, 0.3f, -1, 0.55f, Below: 0),
        _ => new(9.5f, 1.2f, 0.21f, 0.40f, 0.12f, 0.12f, 1, 0.70f),
    };

    /// <summary>
    /// The distances where the soft look of a near crown begins to go away, and where it is gone. A lower quality of the
    /// picture changes the trees nearer. When a tree gets the plain shader, no point of its crown may still have this look,
    /// or it changes in one step. The top of a tree can be much nearer than its foot, so the end has some room.
    /// </summary>
    /// <param name="reach">The part of the usual distance where plants change.</param>
    public static Vector2 LookAt(float reach)
    {
        var end = Mathf.Min(28 * reach, (End * reach) - 15);
        return new(end * 0.6f, end);
    }

    /// <summary>Puts leaves on all faces of a crown.</summary>
    /// <param name="sculpt">The plant with its trunk and the simple form of its crown.</param>
    /// <param name="form">The leaves.</param>
    /// <param name="open">How free a place is: 0 between two balls, 1 on the outside, and below 0 inside, where nobody sees a leaf.</param>
    /// <param name="isFar">
    /// Leaves out some leaves and makes the others simple. They stay at the same places with the same tips, so nobody
    /// sees when a tree gets the rest.
    /// </param>
    public static void Cover(Sculpt sculpt, Form form, Func<Vector3, float> open, bool isFar = false)
    {
        var (faces, points, colors) = (sculpt.Faces.ToArray(), sculpt.Points, sculpt.Colors.ToArray());
        var top = points.Max(point => point.Y);
        var (rest, count) = (0f, 0);
        if (isFar)
        {
            // A round leaf keeps its corners.
            form = form with { Wide = form.IsRound ? form.Wide : form.Wide * FarWide, Depth = form.IsRound ? 0.45f : FarDepth };
        }
        var under = Mathf.Lerp(1, InsideDark, form.Depth);
        sculpt.Tone(color => color.A < 0.5f ? color : new(color.R * under, color.G * under, color.B * under, color.A));
        for (var i = 0; i < faces.Length; i += 3)
        {
            var (a, b, c) = (faces[i], faces[i + 1], faces[i + 2]);
            if (colors[a].A < 0.5f || colors[b].A < 0.5f || colors[c].A < 0.5f)
            {
                continue;
            }

            // The normals of the points are round, for a soft light. A leaf must follow the face, or it goes into it.
            var flat = (points[b] - points[a]).Cross(points[c] - points[a]);
            var face = flat.Normalized() * (flat.Dot(sculpt.Normals[a] + sculpt.Normals[b] + sculpt.Normals[c]) < 0 ? -1 : 1);

            // The part that is too small for one more leaf goes to the next face, so no face stays bare.
            rest += flat.Length() / 2 * form.Dense;
            for (; rest >= 1; rest--)
            {
                // These two steps fill a square evenly, with no rows. The upper half of the square is folded down.
                count++;
                if (isFar && Mathf.PosMod(count * 0.6180340f, 1) >= form.Kept)
                {
                    continue;
                }
                var (u, v) = (Mathf.PosMod(count * 0.7548777f, 1), Mathf.PosMod(count * 0.5698403f, 1));
                (u, v) = u + v > 1 ? (1 - u, 1 - v) : (u, v);

                Vector3 At(IReadOnlyList<Vector3> values) => values[a] + ((values[b] - values[a]) * u) + ((values[c] - values[a]) * v);
                var place = At(points);
                if (open(place) is >= 0 and var free)
                {
                    var color = (colors[a] + ((colors[b] - colors[a]) * u) + ((colors[c] - colors[a]) * v)) * Mathf.Lerp(1, Mathf.Lerp(GapDark, 1.08f, free), form.Depth);
                    var sway = (sculpt.SwayOf(a) * (1 - u - v)) + (sculpt.SwayOf(b) * u) + (sculpt.SwayOf(c) * v);
                    var round = At(sculpt.Normals).Normalized();
                    Leaf(sculpt, form, isFar, count, place, (face + (round * 0.4f)).Normalized(), round, color, sway, top);
                }
            }
        }
    }

    private static void Leaf(Sculpt sculpt, Form form, bool isFar, int seed, Vector3 root, Vector3 away, Vector3 normal, Color color, float sway, float top)
    {
        float Any(int layer) => SoftNoise.Hash(seed, 7, layer);
        if (away.Y < -0.1f && Any(180) > form.Below)
        {
            return;
        }

        // On the top of a crown there is no up and no down, so the leaves go to all sides.
        var level = Mathf.Abs(away.Y);
        var free = new Vector3(Mathf.Cos(Any(181) * Mathf.Tau), 0, Mathf.Sin(Any(181) * Mathf.Tau));
        var way = (Vector3.Up * form.Rise * (1 - level)) + (free * level * 0.7f);
        way = (way - (away * way.Dot(away))).Normalized().Rotated(away, (Any(182) - 0.5f) * 2 * form.Spread);

        // At the foot of a crown the leaves are shorter, or they look like a skirt.
        var size = form.Long * (0.72f + (Any(183) * 0.56f)) * Mathf.Lerp(0.45f, 1, Mathf.Min(1, sway * 3));
        var forward = (way + (away * form.Lift * (0.6f + (Any(184) * 0.8f)))).Normalized() * size;
        forward *= Mathf.Min(1, (((top - root.Y) * RoomUsed) + MostOver) / Mathf.Max(forward.Y, 0.001f));
        var side = forward.Cross(away).Normalized().Rotated(way, (Any(185) - 0.5f) * 0.9f) * size * form.Wide / 2;

        // The dark roots and gaps take light away, so the rest is brighter.
        var tone = 1 + ((0.20f + ((Any(187) - 0.5f) * 0.35f)) * form.Depth);
        var light = color.Lerp(SilverBack, form.Silver * Mathf.Lerp(0.5f, 1, form.Depth) * Any(186) * Any(186));
        light = new(light.R * tone, light.G * tone, light.B * tone, 1);
        var shade = Mathf.Lerp(1, RootDark, form.Depth);
        var dark = new Color(light.R * shade, light.G * shade, light.B * shade, 1);
        var more = Mathf.Min(1, sway + 0.12f);
        if (isFar && form.IsRound)
        {
            // A fan: it is thin at its root and wide at its end, so it looks round and not like a thorn.
            var end = root + (forward * RoundEnd);
            var (one, two) = (sculpt.Add(end + (side * RoundWide), normal, light, more), sculpt.Add(end - (side * RoundWide), normal, light, more));
            sculpt.Face(one, two, sculpt.Add(root - (away * 0.03f), normal, dark, sway));
            return;
        }
        var tip = sculpt.Add(root + forward, normal, light.Lightened(0.06f), more);
        if (isFar)
        {
            // It begins on the crown, or it would float. Two of its three points are dark, so they are less dark.
            var foot = root - (away * 0.03f);
            var half = dark.Lerp(light, 0.25f);
            sculpt.Face(sculpt.Add(foot + side, normal, half, sway), sculpt.Add(foot - side, normal, half, sway), tip);
            return;
        }
        var low = form.IsRound ? dark.Lerp(light, 0.6f) : light;
        var left = sculpt.Add(root + (forward * form.Shoulder) + side, normal + (side * 0.5f / size), low, more);
        var right = sculpt.Add(root + (forward * form.Shoulder) - side, normal - (side * 0.5f / size), low, more);
        if (form.IsRound)
        {
            var far = root + (forward * RoundEnd);
            var farLeft = sculpt.Add(far + (side * RoundWide), normal + (side * 0.4f / size), light, more);
            var farRight = sculpt.Add(far - (side * RoundWide), normal - (side * 0.4f / size), light, more);
            sculpt.Face(left, farLeft, tip);
            sculpt.Face(left, tip, farRight);
            sculpt.Face(left, farRight, right);
            return;
        }
        var start = sculpt.Add(root - (away * 0.03f), normal, dark, sway);
        sculpt.Face(start, tip, left);
        sculpt.Face(start, right, tip);
    }
}
