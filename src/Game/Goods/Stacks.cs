using Godot;
using Terra.Game.Land;
using Terra.Sim.Goods;

namespace Terra.Game.Goods;

/// <summary>The form of a stack. A full block gets a neighbor along X, so no unit ever goes too high.</summary>
/// <param name="Wide">The units along X. Logs lie along X, so for them it is the logs side by side.</param>
/// <param name="Deep">The units along Z. Logs do not use it.</param>
/// <param name="Layers">The most layers.</param>
/// <param name="HasPosts">Posts hold the sides of the logs, so all layers have almost the same width.</param>
/// <param name="Apart">From one log to the next one, in logs. With more room between them, a rack is lower.</param>
/// <param name="Units">The units that one piece stands for, or 0 for the usual number. A piece that is not full is smaller.</param>
/// <param name="Bend">Not 0: the pieces stand on a part of a circle with this radius, away from its front.</param>
/// <param name="IsStaggered">Each piece stands in the gap of four below it, so a full basket does not press on the heap of another one.</param>
internal readonly record struct Form(
    int Wide, int Deep, int Layers, bool HasPosts = false, float Apart = 1.02f, int Units = 0, float Bend = 0, bool IsStaggered = false);

/// <summary>One piece of a good in a stack.</summary>
/// <param name="Place">Its foot, in the space of the stack. The size is in it too.</param>
/// <param name="Block">The block that it belongs to. Each block stands on its own piece of ground.</param>
internal readonly record struct Unit(Transform3D Place, int Block);

/// <summary>
/// How people put many units of a good together. Each unit lies on the ground or on units below it, and a new unit never
/// moves the old ones. The places are around zero, on flat ground.
/// </summary>
internal static class Stacks
{
    private const float Log = GoodMeshes.LogRadius * 2;
    private const float Post = 0.06f;

    // The smallest piece that is almost empty has more than half of the full size, else nobody sees it.
    private const float Emptiest = 0.5f;

    /// <summary>The place of each unit. It is empty for no units.</summary>
    public static IEnumerable<Unit> Of(GoodLook look, int amount, int seed, Form form)
    {
        var slots = Block(look, form).ToArray();
        var full = PieceUnits(look, form);
        for (var i = 0; i * full < amount; i++)
        {
            var (slot, block) = (slots[i % slots.Length], i / slots.Length);
            var place = Loosely(look, i, seed, slot + Middle(look, form, block));
            yield return new(place * Part(look, Math.Min(amount - (i * full), full) / (float)full), block);
        }
    }

    /// <summary>The units that one full piece stands for.</summary>
    public static int PieceUnits(GoodLook look, Form form) => form.Units > 0 ? form.Units : look.Units;

    /// <summary>The units of one full block.</summary>
    public static int Most(GoodLook look, Form form) => Block(look, form).Count() * PieceUnits(look, form);

    /// <summary>Half of the ground below one block.</summary>
    public static Vector2 Half(GoodLook look, Form form)
    {
        var size = look.Size;
        return look.Heap == Heap.Logs ? new(GoodMeshes.LogLength / 2, Side(form)) : new Vector2(form.Wide * size.X, form.Deep * size.Z) / 2;
    }

    /// <summary>The middle of a block in the space of the stack.</summary>
    public static Vector3 Middle(GoodLook look, Form form, int block) => new(block * Length(look, form), 0, 0);

    /// <summary>The posts beside the logs. X and Z are the foot, and Y is the height.</summary>
    public static IEnumerable<(Vector3 Post, int Block)> Posts(int amount, Form form)
    {
        if (!form.HasPosts || amount == 0)
        {
            yield break;
        }
        var most = Most(GoodLooks.Wood, form);
        var side = Side(form) + (Post / 2) + 0.004f;
        for (var block = 0; block * most < amount; block++)
        {
            for (var i = 0; i < 4; i++)
            {
                yield return (new((block * Length(GoodLooks.Wood, form)) + (i < 2 ? -0.62f : 0.62f), ((form.Layers - 1) * Rise(form)) + 0.36f, i % 2 == 0 ? -side : side), block);
            }
        }
    }

    public static ArrayMesh OnePost()
    {
        var sculpt = new Sculpt();
        var wood = new Color("8a5f3a");
        Buildings.Masonry.BoxOf(sculpt, new(-Post / 2, -0.4f, -Post / 2), new(Post / 2, 1, Post / 2), wood);
        return sculpt.Build();
    }

    // The height that a log in the gap of two logs adds, with a little air.
    private static float Rise(Form form) => Log * (Mathf.Sqrt(1 - (form.Apart * form.Apart / 4)) + 0.02f);

    // From the middle of a row of logs to its side.
    private static float Side(Form form) => ((form.Wide - 1) * form.Apart * Log / 2) + GoodMeshes.LogRadius;

    // A log that is not full is shorter, and a sack or a basket is smaller.
    private static Transform3D Part(GoodLook look, float part) => new(
        Basis.FromScale(
            look.Heap == Heap.Logs ? new(Mathf.Lerp(Emptiest, 1, part), 1, 1)
            : Vector3.One * Mathf.Lerp(Emptiest, 1, part)), Vector3.Zero);

    private static float Length(GoodLook look, Form form) => (look.Heap == Heap.Logs ? 1 : form.Wide) * look.Size.X;

    private static IEnumerable<Vector3> Block(GoodLook look, Form form) => look.Heap switch
    {
        _ when form.Bend > 0 => Arc(form, look.Size.X),
        Heap.Logs => Logs(form),
        Heap.Sacks => Sacks(look, form),
        _ when form.IsStaggered => Sacks(look, form),
        _ => Boxes(form.Wide, form.Deep, form.Layers, look.Size),
    };

    // Each log lies in the gap of two logs below it. At the side, it lies on one log and against a post.
    private static IEnumerable<Vector3> Logs(Form form)
    {
        for (var layer = 0; layer < form.Layers; layer++)
        {
            var count = form.HasPosts ? form.Wide - (layer % 2) : form.Wide - layer;
            for (var i = 0; i < count; i++)
            {
                yield return new(0, layer * Rise(form), (i - ((count - 1) / 2f)) * form.Apart * Log);
            }
        }
    }

    private static IEnumerable<Vector3> Arc(Form form, float size)
    {
        for (var i = 0; i < form.Wide; i++)
        {
            var turn = (i - ((form.Wide - 1) / 2f)) * size / form.Bend;
            yield return new(Mathf.Sin(turn) * form.Bend, 0, -Mathf.Cos(turn) * form.Bend);
        }
    }

    // The necks of four sacks leave room for the foot of the next one.
    private static IEnumerable<Vector3> Sacks(GoodLook look, Form form)
    {
        for (var layer = 0; layer < form.Layers; layer++)
        {
            foreach (var place in Boxes(form.Wide - layer, form.Deep - layer, 1, look.Size))
            {
                yield return place with { Y = layer * look.Size.Y };
            }
        }
    }

    private static IEnumerable<Vector3> Boxes(int wide, int deep, int layers, Vector3 size)
    {
        for (var i = 0; i < wide * deep * layers; i++)
        {
            var (column, row, layer) = (i % wide, i / wide % deep, i / (wide * deep));
            yield return new((column - ((wide - 1) / 2f)) * size.X, layer * size.Y, (row - ((deep - 1) / 2f)) * size.Z);
        }
    }

    // Hands are not exact. The differences are so small that no unit loses its support or goes into another one.
    private static Transform3D Loosely(GoodLook look, int i, int seed, Vector3 place)
    {
        float Any(int kind) => SoftNoise.Hash(i, seed, 330 + kind) - 0.5f;
        if (look.Heap == Heap.Logs)
        {
            // The log turns around its own middle, which is one radius over its foot.
            var spin = new Basis(Vector3.Right, Any(0) * Mathf.Tau);
            var radius = new Vector3(0, GoodMeshes.LogRadius, 0);
            return new(spin, place + radius - (spin * radius) + new Vector3(Any(1) * 0.13f, 0, 0));
        }
        return new(new Basis(Vector3.Up, Any(2) * look.Turn), place + (new Vector3(Any(0), 0, Any(1)) * 0.03f));
    }
}
