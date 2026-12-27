using Godot;
using Terra.Game.World;

namespace Terra.Game.Life;

/// <summary>Rings and drops where an animal goes through the water.</summary>
internal sealed partial class Splashes : MultiMeshInstance3D
{
    private const int Drops = 14;
    private const float Seconds = 1.6f;
    private readonly float[] _ages;
    private int _next;

    public Splashes()
        : this(16)
    {
    }

    /// <param name="most">After this number at one time, a new splash takes the place of the oldest one.</param>
    public Splashes(int most)
    {
        _ages = new float[most];
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = Shape(),
            InstanceCount = most,
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Life/splash.gdshader") };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
        Array.Fill(_ages, Seconds);
        for (var i = 0; i < most; i++)
        {
            Multimesh.SetInstanceCustomData(i, new(1, 0, 0));
        }
    }

    public void Add(Vector3 place, float size)
    {
        Multimesh.SetInstanceTransform(_next, new(Basis.FromScale(Vector3.One * size), place + new Vector3(0, 0.04f, 0)));
        _ages[_next] = 0;
        _next = (_next + 1) % _ages.Length;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        var some = false;
        for (var i = 0; i < _ages.Length; i++)
        {
            if (_ages[i] < Seconds)
            {
                _ages[i] += (float)delta;
                some = true;
                Multimesh.SetInstanceCustomData(i, new(Mathf.Min(_ages[i] / Seconds, 1), i * 0.37f % 1, 0));
            }
        }
        Visible = some || WarmUp.IsOn;
    }

    // A flat square for the ring, and small drops. The second UV pair of a drop is its direction.
    private static ArrayMesh Shape()
    {
        List<Vector3> points = [];
        List<Vector2> places = [];
        List<Vector2> ways = [];
        void Three(Vector3 a, Vector3 b, Vector3 c, Vector2 way)
        {
            foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                points.Add(point);
                places.Add(new(point.X, point.Z));
                ways.Add(way);
            }
        }
        Three(new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), Vector2.Zero);
        Three(new(-1, 0, -1), new(1, 0, 1), new(-1, 0, 1), Vector2.Zero);
        for (var i = 0; i < Drops; i++)
        {
            var way = new Vector2(i * 2.4f, 0.35f + (i * 0.618f % 1 * 0.65f));
            Three(new(-0.06f, 0, 0), new(0.06f, 0, 0), new(0, 0.13f, 0), way);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = places.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = ways.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
