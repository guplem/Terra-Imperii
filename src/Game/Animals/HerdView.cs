using System.Runtime.InteropServices;
using Godot;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Game.World;
using static Godot.GeometryInstance3D;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.Animals;

/// <summary>
/// Draws a herd of animals with bones. Give it what each animal does with <see cref="Set"/> in each picture. An animal
/// that nobody sees costs nothing.
/// </summary>
internal sealed partial class HerdView : Node3D
{
    private const float Reach = 6; // metres around the picture, because a shadow comes in from outside

    // The shadow of a near body is thinner, so it makes no spots on it. A share of its height.
    private const float Thinner = 0.011f;

    // An animal that is lower than this gets a shadow nearer to the sun, in metres: see `animal.gdshaderinc`.
    private const float Small = 0.5f;
    private const float ToSun = 0.08f;

    // An animal whose withers are this tall in pixels, or taller, gets the level.
    private static readonly float[] Pixels = [80, 30, 15];

    private readonly LandView _land;
    private readonly Func<float, float, float> _ground;
    private readonly AnimalBody[] _bodies;
    private readonly Dictionary<AnimalModel, Batches> _batches;
    private readonly float[] _rows;
    private readonly int _width;
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private readonly ShaderMaterial[] _paints;
    private float _shine;

    /// <param name="land">The land.</param>
    /// <param name="names">The model of each animal.</param>
    /// <param name="ground">The height where a foot stands. Without it, that is the land.</param>
    public HerdView(LandView land, string[] names, Func<float, float, float>? ground = null)
    {
        (_land, _ground) = (land, ground ?? land.FloorAt);
        _bodies = [.. names.Select(name => new AnimalBody(AnimalModel.Of(name)))];
        _width = _bodies.Max(body => body.Model.Parents.Length) * 3;
        _rows = new float[_width * 4 * names.Length];
        _image = Image.CreateEmpty(_width, names.Length, false, Image.Format.Rgbaf);
        _texture = ImageTexture.CreateFromImage(_image);
        var (skin, changing, small) = (Paint("animal"), Paint("changing_animal"), Paint("animal"));
        small.SetShaderParameter("to_sun", ToSun);
        _paints = [skin, changing, small];
        _batches = _bodies.Select(body => body.Model).Distinct().ToDictionary(model => model, model => new Batches(this, model, skin, changing, model.Tall < Small ? small : skin));
        foreach (var paint in new[] { skin, changing })
        {
            var one = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseCustomData = true,
                Mesh = _bodies[0].Model.Meshes[^1],
                InstanceCount = 1,
            };
            AddChild(new WarmUp(new MultiMeshInstance3D { Multimesh = one, MaterialOverride = paint }));
        }
    }

    /// <summary>How much the animals shine, from 0 to 1.</summary>
    public float Shine
    {
        set
        {
            if (value != _shine)
            {
                _shine = value;
                Array.ForEach(_paints, paint => paint.SetShaderParameter("shine", value));
            }
        }
    }

    public AnimalModel ModelOf(int index) => _bodies[index].Model;

    public void Set(int index, AnimalView view) => _bodies[index].View = view;

    /// <summary>The place of a thing on the body, such as a saddle, for the bone that carries it.</summary>
    public Transform3D Seat(int index, int bone)
    {
        var (view, (shift, turn)) = (_bodies[index].View, _bodies[index].Moved(bone));
        var body = new Transform3D(new Basis(Godot.Vector3.Up, view.Heading).Scaled(Godot.Vector3.One * view.Size), new(view.Place.X, view.Place.Y, view.Place.Z));
        return body * new Transform3D(new Basis(new Quaternion(turn.X, turn.Y, turn.Z, turn.W)), new(shift.X, shift.Y, shift.Z));
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var sight = new Sight(camera, GetViewport());
        foreach (var batches in _batches.Values)
        {
            batches.Clear();
        }
        var anySeen = false;
        for (var i = 0; i < _bodies.Length; i++)
        {
            var body = _bodies[i];
            body.Level.Follow(LevelOf(body, sight), (float)delta);
            if (body.Level.Now < 0)
            {
                continue;
            }
            anySeen = true;
            body.Shape((float)delta, _ground, _rows.AsSpan(i * _width * 4, _width * 4));
            _batches[body.Model].Add(body, i);
        }
        if (anySeen)
        {
            _image.SetData(_width, _bodies.Length, false, Image.Format.Rgbaf, MemoryMarshal.AsBytes(_rows.AsSpan()));
            _texture.Update(_image);
        }
        foreach (var batches in _batches.Values)
        {
            batches.Send();
        }
    }

    private static int LevelOf(AnimalBody body, Sight sight)
    {
        var (view, tall) = (body.View, body.Model.Tall * body.View.Size);
        var middle = view.Place + new Vector3(0, tall / 2, 0);
        if (view.Size < 0.01f || view.Shown <= 0 || !sight.Sees(middle, Reach))
        {
            return -1;
        }
        body.Pixels = sight.PixelsOf(middle, tall);
        for (var level = 0; level < Pixels.Length; level++)
        {
            // An animal near the border keeps the level, so that it does not change at each step of the camera.
            if (body.Pixels > Pixels[level] * (body.Level.Now == level ? 0.9f : 1))
            {
                return level;
            }
        }
        return Pixels.Length;
    }

    private ShaderMaterial Paint(string name)
    {
        var paint = _land.Paint($"res://Animals/{name}.gdshader");
        paint.SetShaderParameter("bones", _texture);
        return paint;
    }

    /// <summary>The copies of one model. A level that nobody has costs no drawing.</summary>
    private sealed class Batches(Node parent, AnimalModel model, Material skin, Material changing, Material shadow)
    {
        private readonly Batch[] _bodies = [.. model.Meshes.Select(mesh => new Batch(parent, mesh, skin, ShadowCastingSetting.Off))];
        private readonly Batch[] _changing = [.. model.Meshes.Select(mesh => new Batch(parent, mesh, changing, ShadowCastingSetting.Off))];

        // The sun draws each shadow up to four times, so a simple mesh makes it.
        private readonly Batch[] _shadows = [.. model.Meshes[^2..].Select(mesh => new Batch(parent, mesh, shadow, ShadowCastingSetting.ShadowsOnly))];

        private IEnumerable<Batch> All => _bodies.Concat(_changing).Concat(_shadows);

        public void Clear()
        {
            foreach (var batch in All)
            {
                batch.Clear();
            }
        }

        public void Send()
        {
            foreach (var batch in All)
            {
                batch.Send();
            }
        }

        public void Add(AnimalBody body, int row)
        {
            var bare = body.View.Bare;
            var (turn, size, level) = (Spin.CreateFromAxisAngle(Vector3.UnitY, body.View.Heading), new Vector3(body.View.Size), body.Level);
            if (body.View.Shown < 1)
            {
                _changing[level.Now].Add(body.Place, turn, size, row, 0, body.View.Shown, bare);
                if (body.View.Shown < 0.5f)
                {
                    return; // a shadow alone would be strange
                }
            }
            else if (level.Before < 0)
            {
                _bodies[level.Now].Add(body.Place, turn, size, row, fourth: bare);
            }
            else
            {
                _changing[level.Now].Add(body.Place, turn, size, row, 0, Math.Max(level.Part, 0.001f), bare);
                _changing[level.Before].Add(body.Place, turn, size, row, 0, -Math.Max(level.Part, 0.001f), bare);
            }
            _shadows[level.Now == 0 ? 0 : 1].Add(body.Place, turn, size, row, level.Now == 0 ? Thinner * body.Model.Tall : 0, fourth: bare);
        }
    }
}
