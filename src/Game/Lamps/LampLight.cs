using Godot;
using Terra.Game.Shell;
using Terra.Game.World;

namespace Terra.Game.Lamps;

/// <summary>
/// Lights the lamps in the evening, one after another, and puts them out in the morning. A lamp is a small mesh, and its
/// light is in one picture of the whole land. Every shader of the world reads that picture, so no lamp is a real light. Only an open room has some: <see cref="RoomLights"/>.
/// </summary>
public sealed partial class LampLight(DayLight day, float mapSize) : Node3D
{
    private const int Values = 20;

    private static readonly StringName LampsOn = "lamps_on";
    private readonly LampMap _map = new(mapSize);
    private readonly MultiMeshInstance3D _flames = Many("flame");
    private readonly MultiMeshInstance3D _windows = Many("window");
    private Lamp[] _lamps = [];
    private IReadOnlyDictionary<int, float> _strength = new Dictionary<int, float>();
    private Task<byte[]>? _painting;
    private bool _changed = true;

    public LampLight()
        : this(new(), 1)
    {
    }

    /// <summary>The share of the lamps that are on now, from 0 to 1.</summary>
    public float On { get; private set; }

    /// <summary>How strong the lamps of a building are now, from 0 to 1.</summary>
    public float StrengthOf(int building) => _strength.GetValueOrDefault(building);

    /// <summary>Replaces all lamps. Call it when a building starts or ends, not in each frame.</summary>
    /// <param name="lamps">All lamps of the land.</param>
    /// <param name="strength">The strength of the lamps of each building.</param>
    public void Show(IEnumerable<Lamp> lamps, IReadOnlyDictionary<int, float> strength)
    {
        var before = _lamps.Where(OnGround);
        _lamps = [.. lamps];
        _strength = strength;
        _changed |= !_lamps.Where(OnGround).SequenceEqual(before);
        Fill(_windows, [.. _lamps.Where(lamp => lamp.Kind == LampKind.Window)]);
        Fill(_flames, _lamps);
    }

    public override void _Ready()
    {
        AddChild(_flames);
        AddChild(_windows);
        _map.Show(_map.Paint([.. _lamps.Where(OnGround)]));
        _changed = false;
    }

    public override void _Process(double delta)
    {
        var hour = day.Now.Hour;
        On = hour < 12 ? 1 - Mathf.SmoothStep(4.8f, 6.3f, hour) : Mathf.SmoothStep(18.9f, 20.9f, hour);
        RenderingServer.GlobalShaderParameterSet(LampsOn, On);

        // The card prepares a material when it first shows. So the lamps show at the start too, with no light.
        _flames.Visible = _windows.Visible = On > 0 || WarmUp.IsOn;
        if (_painting is { IsCompleted: true })
        {
            _map.Show(_painting.GetAwaiter().GetResult());
            _painting = null;
        }
        if (_changed && _painting is null)
        {
            var lamps = _lamps.Where(OnGround).ToArray();
            _painting = Closing.Work(() => _map.Paint(lamps));
            _changed = false;
        }
    }

    // The roof keeps the light of a room, so a change there needs no new picture.
    private static bool OnGround(Lamp lamp) => lamp.Kind is not (LampKind.Room or LampKind.Hearth);

    public override void _ExitTree() => _painting?.Wait();

    // The color of a copy is the color of the lamp with its strength. The other data is its turn, its flicker, its kind
    // and its reach.
    private static void Fill(MultiMeshInstance3D node, Lamp[] lamps)
    {
        var values = new float[lamps.Length * Values];
        for (var i = 0; i < lamps.Length; i++)
        {
            var lamp = lamps[i];
            var place = lamp.Place;
            var (x, y, z) = (place.Basis.X * lamp.Size.X, place.Basis.Y * lamp.Size.Y, place.Basis.Z);
            var color = lamp.Color.SrgbToLinear();
            ReadOnlySpan<float> one =
            [
                x.X, y.X, z.X, place.Origin.X,
                x.Y, y.Y, z.Y, place.Origin.Y,
                x.Z, y.Z, z.Z, place.Origin.Z,
                color.R, color.G, color.B, lamp.Strength,
                lamp.Turn, lamp.Flicker, (float)lamp.Kind, lamp.Reach,
            ];
            one.CopyTo(values.AsSpan(i * Values));
        }
        node.Multimesh.InstanceCount = lamps.Length;
        if (lamps.Length > 0)
        {
            node.Multimesh.Buffer = values;
        }
    }

    private static MultiMeshInstance3D Many(string shader) => new()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One },
        },
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>($"res://Lamps/{shader}.gdshader") },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000),
    };
}
