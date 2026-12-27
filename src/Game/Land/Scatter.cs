using Godot;

namespace Terra.Game.Land;

/// <summary>One copy of a mesh: a place, a turn, a size and a tint. Only flowers have a petal color.</summary>
internal readonly record struct Copy(Vector3 Place, float Turn, Vector3 Size, Color Tint, Color Petal = default);

/// <summary>Draws many copies of one mesh with one draw call.</summary>
internal static class Scatter
{
    /// <summary>The numbers of one copy: its place, its tint, its petal color and the mark of its change.</summary>
    public const int Values = 20;

    /// <summary>Copies that never change with the distance.</summary>
    public static MultiMeshInstance3D Make(Mesh mesh, Material material, IReadOnlyList<Copy> copies, GeometryInstance3D.ShadowCastingSetting shadow)
    {
        var values = new float[copies.Count * Values];
        for (var i = 0; i < copies.Count; i++)
        {
            Write(copies[i], values.AsSpan(i * Values, Values));
        }
        var many = Many(mesh, copies.Count);
        many.Buffer = values;
        return new MultiMeshInstance3D
        {
            Multimesh = many,
            MaterialOverride = material,
            CustomAabb = Around(copies, mesh.GetAabb()),
            CastShadow = shadow,
        };
    }

    public static MultiMesh Many(Mesh mesh, int count) => new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseColors = true,
        UseCustomData = true,
        Mesh = mesh,
        InstanceCount = count,
    };

    public static void Write(Copy copy, Span<float> values)
    {
        var basis = new Basis(Vector3.Up, copy.Turn);
        var (x, y, z) = (basis.X * copy.Size.X, basis.Y * copy.Size.Y, basis.Z * copy.Size.Z);
        ReadOnlySpan<float> one =
        [
            x.X, y.X, z.X, copy.Place.X,
            x.Y, y.Y, z.Y, copy.Place.Y,
            x.Z, y.Z, z.Z, copy.Place.Z,
            copy.Tint.R, copy.Tint.G, copy.Tint.B, copy.Tint.A,
            copy.Petal.R, copy.Petal.G, copy.Petal.B, 0,
        ];
        one.CopyTo(values);
    }

    /// <summary>An upright cylinder around a copy, however it turns: its middle, and half of its width and of its height.</summary>
    public static (Vector3 Middle, Vector2 Half) Cylinder(Copy copy, Aabb shape)
    {
        var side = new Vector2(Mathf.Max(-shape.Position.X, shape.End.X), Mathf.Max(-shape.Position.Z, shape.End.Z)).Length();
        return (
            copy.Place + (Vector3.Up * shape.GetCenter().Y * copy.Size.Y),
            new(side * Mathf.Max(copy.Size.X, copy.Size.Z), shape.Size.Y / 2 * copy.Size.Y));
    }

    /// <summary>The room that all copies of a shape need.</summary>
    public static Aabb Around(IReadOnlyList<Copy> copies, Aabb shape)
    {
        // The copies turn, so the side of the shape can point to each direction. Each copy has its own room: a box that is
        // too large makes the card draw a whole tile that nobody sees.
        var reach = Mathf.Max(Mathf.Max(-shape.Position.X, shape.End.X), Mathf.Max(-shape.Position.Z, shape.End.Z)) * 1.3f;
        Aabb Room(Copy copy)
        {
            var side = reach * Mathf.Max(copy.Size.X, copy.Size.Z);
            var wide = new Vector3(side, 0, side);
            var low = copy.Place - wide + (Vector3.Up * shape.Position.Y * copy.Size.Y);
            return new(low, copy.Place + wide + (Vector3.Up * shape.End.Y * copy.Size.Y) - low);
        }
        return copies.Skip(1).Aggregate(Room(copies[0]), (box, copy) => box.Merge(Room(copy)));
    }
}
