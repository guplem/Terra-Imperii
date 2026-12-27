using Godot;

namespace Terra.Game.Land;

/// <summary>The meshes of the ground. They have less detail with more distance from the map and from the camera.</summary>
internal static class TerrainMesh
{
    // The distances where the ground of the map changes its detail.
    private const float NearEnd = 220;
    private const float RimEnd = 420;

    // Farther than the camera goes away from the city. A coarse ground would cover parts of the roads.
    private const float MapEnd = 1100;

    /// <summary>A piece of the ground, with the corners that it covers.</summary>
    public readonly record struct Piece(int Column, int Row, int Cells, MeshInstance3D Node);

    /// <summary>Makes the ground, on any thread. The pieces are children of the node.</summary>
    public static (Node3D Ground, List<Piece> Pieces) Build(Relief relief, Material material)
    {
        var parent = new Node3D();
        List<Piece> made = [];
        var map = relief.Land.Columns;
        const int near = 64;
        List<(int Column, int Row, int Cells, int Step, float Begin, float End)> pieces = [];
        void Square(int from, int to, int holeFrom, int holeTo, int cells, int step, float begin, float end)
        {
            for (var row = from; row < to; row += cells)
            {
                for (var column = from; column < to; column += cells)
                {
                    if (column < holeFrom || row < holeFrom || column >= holeTo || row >= holeTo)
                    {
                        pieces.Add((column, row, cells, step, begin, end));
                    }
                }
            }
        }
        const int rim = 2 * near;
        Square(0, map, 0, 0, near, 1, 0, NearEnd);
        Square(0, map, 0, 0, near, 2, NearEnd, MapEnd);
        Square(0, map, 0, 0, near, 4, MapEnd, 0);
        Square(-rim, map + rim, 0, map, near, 2, 0, RimEnd);
        Square(-rim, map + rim, 0, map, near, 4, RimEnd, 0);
        Square(-4 * rim, map + (4 * rim), -rim, map + rim, 2 * near, 8, 0, 0);
        var middle = map + (8 * rim);
        Square((-4 * rim) - middle, map + (4 * rim) + middle, -4 * rim, map + (4 * rim), middle, 32, 0, 0);

        var arrays = new Godot.Collections.Array[pieces.Count];
        Parallel.For(0, pieces.Count, i => arrays[i] = Shape(relief, pieces[i].Column, pieces[i].Row, pieces[i].Cells, pieces[i].Step));
        for (var i = 0; i < pieces.Count; i++)
        {
            var mesh = new ArrayMesh();
            const Mesh.ArrayFormat next = (Mesh.ArrayFormat)((int)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays[i], flags: next);
            var box = Around(relief, pieces[i].Column, pieces[i].Row, pieces[i].Cells);
            var isFar = pieces[i].Begin == NearEnd;
            var castsItself = !isFar && pieces[i].End != NearEnd && pieces[i].Begin != MapEnd && pieces[i].Step <= 4;
            if (isFar)
            {
                // One detail makes the shadow from all distances, so the shadow never jumps. It is a little lower, so it
                // shades no flat ground.
                var shadow = new MeshInstance3D
                {
                    Mesh = mesh,
                    MaterialOverride = material,
                    CustomAabb = box,
                    Position = new(0, -0.15f, 0),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
                };
                parent.AddChild(shadow);
                made.Add(new(pieces[i].Column, pieces[i].Row, pieces[i].Cells, shadow));
            }
            var piece = new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = material,
                CustomAabb = box,
                VisibilityRangeBegin = pieces[i].Begin,
                VisibilityRangeEnd = pieces[i].End,
                CastShadow = castsItself ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            };
            if (pieces[i].End > 0)
            {
                // Godot measures the distance from the middle of the box, so the shader must use the same place.
                var center = box.GetCenter();
                piece.SetInstanceShaderParameter("change_at", new Vector4(center.X, center.Y, center.Z, pieces[i].End));
            }
            parent.AddChild(piece);
            made.Add(new(pieces[i].Column, pieces[i].Row, pieces[i].Cells, piece));
        }
        return (parent, made);
    }

    // Two details of one piece need the same box, because Godot measures the distance from its middle.
    private static Aabb Around(Relief relief, int column, int row, int cells)
    {
        var (low, high) = (float.MaxValue, float.MinValue);
        for (var i = 0; i < 17 * 17; i++)
        {
            var height = relief.Height(column + (i % 17 * cells / 16), row + (i / 17 * cells / 16));
            (low, high) = (Mathf.Min(low, height), Mathf.Max(high, height));
        }
        var length = cells * Relief.Cell;
        var margin = cells * 0.12f;
        return new(new(column * Relief.Cell, low - margin, row * Relief.Cell), new(length, high - low + (2 * margin), length));
    }

    private static Godot.Collections.Array Shape(Relief relief, int column, int row, int cells, int step)
    {
        var side = cells / step;
        var wide = side + 3;
        var points = new Vector3[wide * wide];
        var normals = new Vector3[wide * wide];
        var coarse = new float[wide * wide * 4];
        var faces = new int[(side + 2) * (side + 2) * 6];

        // The first and the last line are a skirt: they go down, and hide the gap to a piece with other detail.
        for (var i = 0; i < points.Length; i++)
        {
            var (across, down) = ((i % wide) - 1, (i / wide) - 1);
            var (x, z) = (Math.Clamp(across, 0, side), Math.Clamp(down, 0, side));
            var (c, r) = (column + (x * step), row + (z * step));
            var skirt = x != across || z != down ? 1.5f * step : 0;
            points[i] = new(c * Relief.Cell, Low(relief, c, r, step) - skirt, r * Relief.Cell);
            normals[i] = relief.Normal(c, r, step);

            // The same place on the ground with half the corners. The shader goes to it before the next detail comes.
            var (height, normal) = Coarse(relief, column, row, x, z, step);
            (coarse[i * 4], coarse[(i * 4) + 1], coarse[(i * 4) + 2], coarse[(i * 4) + 3]) = (normal.X, normal.Y, normal.Z, height - skirt);
        }
        var next = 0;
        for (var down = 0; down < side + 2; down++)
        {
            for (var across = 0; across < side + 2; across++)
            {
                var (a, b) = ((down * wide) + across, (down * wide) + across + 1);
                var (c, d) = (a + wide, b + wide);
                (faces[next], faces[next + 1], faces[next + 2]) = (a, b, c);
                (faces[next + 3], faces[next + 4], faces[next + 5]) = (b, d, c);
                next += 6;
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Custom0] = coarse;
        arrays[(int)Mesh.ArrayType.Index] = faces;
        return arrays;
    }

    // A corner that the next detail does not have is in the middle of one of its lines. The lines across go from the
    // north-east to the south-west, as in all pieces.
    private static (float Height, Vector3 Normal) Coarse(Relief relief, int column, int row, int x, int z, int step)
    {
        var (oddX, oddZ) = (x % 2, z % 2);
        (int C, int R) one = (column + ((x + oddX) * step), row + ((z - oddZ) * step));
        (int C, int R) other = (column + ((x - oddX) * step), row + ((z + oddZ) * step));
        return (
            (Low(relief, one.C, one.R, step * 2) + Low(relief, other.C, other.R, step * 2)) / 2,
            (relief.Normal(one.C, one.R, step * 2) + relief.Normal(other.C, other.R, step * 2)).Normalized());
    }

    // With few corners, the ground can cover the river between them. So a corner next to water takes the lowest height.
    private static float Low(Relief relief, int column, int row, int step)
    {
        var height = relief.Height(column, row);
        if (step is 1 or > 8)
        {
            return height;
        }
        var (lowest, wet) = (height, false);
        for (var r = row - (step / 2); r <= row + (step / 2); r++)
        {
            for (var c = column - (step / 2); c <= column + (step / 2); c++)
            {
                wet |= relief.Depth(c, r) > 0;
                lowest = Mathf.Min(lowest, relief.Height(c, r));
            }
        }
        return wet ? lowest : height;
    }
}
