using System.Runtime.InteropServices;
using Godot;
using Terra.Game.World;
using Terra.Play.Civilizations;
using Terra.Play.Direct;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>
/// Draws all the people. Give it the list of the people at each tick of the rules with <see cref="Show"/>. Between two
/// ticks it moves them, animates them and chooses the detail for the distance. It knows nothing about the rules.
/// </summary>
public sealed partial class Crowd : Node3D
{
    private const int Colors = 4;
    private const int Width = (Rig.FloatsForBones / 4) + Colors;
    private const float Reach = 9; // metres around the picture, because a shadow comes in from outside
    private const float Widest = 0.028f; // metres on each side of a far person
    private const float SmallestLoad = 9; // pixels of its person
    private const float SmallestTool = 20;
    private const float WideFrom = 48; // pixels
    private const float WideTo = 22;
    private const int FarLevel = PeopleModels.Levels - 1;

    // A person this tall in pixels, or taller, gets the level.
    private static readonly float[] Pixels = [105, 34, 24];
    private readonly PeopleModels _models;
    private readonly Dictionary<int, Person> _byId = [];
    private readonly List<Person> _people = [];
    private readonly Dictionary<Clothes, BodyBatches> _bodies = [];
    private readonly Things?[] _tools = new Things?[Enum.GetValues<Tool>().Length];
    private readonly Things?[] _loads = new Things?[Enum.GetValues<Load>().Length];
    private readonly Things?[] _farLoads = new Things?[Enum.GetValues<Load>().Length];
    private readonly ShaderMaterial _skin = Material("people");
    private readonly ShaderMaterial _changingSkin = Material("changing_people");
    private readonly ShaderMaterial _thing = Material("thing");
    private readonly ShaderMaterial _fadingThing = Material("fading_thing");
    private Gear? _gear;
    private float[] _rows = [];
    private Image? _image;
    private ImageTexture? _texture;
    private double _now;
    private readonly NearShadows _filter = new();
    private readonly Dictionary<(Move, bool HasStone), (Vector3 Edge, Vector3 Cut)> _hits = [];
    private double _passed;
    private double _step;
    private double _lastTick;
    private long _tick;

    public Crowd()
        : this(new PeopleModels())
    {
    }

    /// <summary>A second crowd shares the models of the first one. To read them takes long.</summary>
    internal Crowd(PeopleModels models) => _models = models;

    internal PeopleModels Models => _models;

    /// <summary>The seconds of play between two ticks of the rules.</summary>
    public float TickSeconds { get; set; } = 0.1f;

    /// <summary>1 is the normal speed, 0 is a pause.</summary>
    public float Speed { get; set; } = 1;

    /// <summary>
    /// The number of the person at whose eyes the camera is, or 0. Only the arms and the things in the hands show, and
    /// they follow the look. The shadow is whole.
    /// </summary>
    public int AtEyes { get; set; }

    /// <summary>The camera is with one of the people, or on the way.</summary>
    public bool IsNear { get; set; }

    /// <summary>The camera is at one of the people, but not in the head. Who is too near to it fades, or a head would fill the picture.</summary>
    public bool IsBehind { get; set; }

    /// <summary>How much of a person shows, from 0 to 1: see <see cref="Person.Shown"/>.</summary>
    public float ShownOf(int person) => _byId.TryGetValue(person, out var known) ? known.Shown : 0;

    /// <summary>A foot of a person, by number, meets the ground at a place.</summary>
    public event Action<int, Godot.Vector3>? Stepped;

    /// <summary>Counts the people of each step of detail. The last number counts the hidden ones.</summary>
    public void CountDetails(int[] counts)
    {
        foreach (var person in _people)
        {
            counts[person.Level.Now < 0 ? counts.Length - 1 : Math.Min(person.Level.Now, counts.Length - 2)]++;
        }
    }

    public override void _Ready()
    {
        foreach (var tool in Enum.GetValues<Tool>().Skip(1))
        {
            _tools[(int)tool] = new Things(this, _models.Thing(tool.ToString()), _thing, _fadingThing);
        }
        foreach (var load in Enum.GetValues<Load>().Where(load => load is not (Load.None or Load.LongInArms or Load.LongOnShoulder)))
        {
            _loads[(int)load] = new Things(this, _models.Thing(load.ToString()), _thing, _fadingThing);
            _farLoads[(int)load] = new Things(this, _models.Thing(load.ToString()), _thing, _fadingThing, GeometryInstance3D.ShadowCastingSetting.Off);
        }
        _gear = new Gear(this, _models, _skin, _changingSkin, _thing, _fadingThing);
        var one = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = _models.Of(Clothes.Roman).Figure(default, 0),
            InstanceCount = 1,
        };
        AddChild(new WarmUp(
            new MultiMeshInstance3D { Multimesh = one, MaterialOverride = _changingSkin },
            new MultiMeshInstance3D { Multimesh = one, MaterialOverride = _fadingThing }));
    }

    /// <summary>
    /// The edge of the tool at the hit of a stroke, and the way that it goes, for a body at zero that looks along Z. The
    /// arms before the eyes are higher and farther, see <see cref="AtEyes"/>.
    /// </summary>
    public (Vector3 Edge, Vector3 Cut) Hit(Move move, float height, bool isAtEyes, bool hasStone = false)
    {
        if (!_hits.TryGetValue((move, hasStone), out var hit))
        {
            // The head of each tool in art/people/bodies/tools.py.
            var head = move switch
            {
                _ when hasStone => new Vector3(0, 0, 0.105f),
                Move.Chop => new Vector3(0, 0.255f, 0.158f),
                // The front of the head: the pick breaks a wall of rock, and its lower end is nearer to the body.
                Move.DigStone => new Vector3(0, 0.340f, 0.100f),
                Move.Shovel => new Vector3(0, 0, 0.62f),
                _ => new Vector3(0, 0.200f, 0.073f),
            };
            var (pose, joints) = (new Pose(), new Joint[Bones.Count]);
            pose.Read(_models.Clip(move.ToString()), 0);
            _models.Rig.Solve(pose, joints, new float[Rig.FloatsForBones]);
            var tool = joints[Bones.Tool];
            _hits[(move, hasStone)] = hit = (tool.Place + Vector3.Transform(head, tool.Turn), Vector3.Transform(Vector3.UnitZ, tool.Turn));
        }
        return ((hit.Edge + (isAtEyes ? Arms : Vector3.Zero)) * (height / Person.ModelHeight), hit.Cut);
    }

    /// <summary>The people at the newest tick. A person who is not in the list goes away.</summary>
    public void Show(IReadOnlyList<PersonView> people)
    {
        _tick++;

        // The part of the frame after the tick counts for the next one, or people would walk in jerks. It is never longer
        // than a frame. It is below zero when the frame of this tick is not counted yet.
        // The tick that ended can have another length than the new one, when each picture is a tick.
        _passed = _tick == 1 ? 0 : Math.Clamp(_passed - _lastTick, -_step, _step) * 0.95;
        _lastTick = TickSeconds;
        foreach (var view in people)
        {
            if (_byId.TryGetValue(view.Id, out var person))
            {
                person.Next(view);
            }
            else
            {
                person = new Person(view, _models);
                _byId.Add(view.Id, person);
                _people.Add(person);
            }
            person.Seen = _tick;
        }
        for (var i = _people.Count - 1; i >= 0; i--)
        {
            if (_people[i].Seen != _tick)
            {
                _byId.Remove(_people[i].View.Id);
                _people[i] = _people[^1];
                _people.RemoveAt(_people.Count - 1);
            }
        }
    }

    /// <summary>Where the last picture shows this person, or null.</summary>
    public Godot.Vector3? PlaceOf(int person) => _byId.TryGetValue(person, out var shown) ? new(shown.Place.X, shown.Place.Y, shown.Place.Z) : null;

    /// <summary>The shadows of the clouds of the land. Without it, no cloud covers the people.</summary>
    public void UseClouds(Texture2D noise)
    {
        _skin.SetShaderParameter("noise_map", noise);
        _changingSkin.SetShaderParameter("noise_map", noise);
        _thing.SetShaderParameter("noise_map", noise);
        _fadingThing.SetShaderParameter("noise_map", noise);
    }

    public override void _Process(double delta)
    {
        if (_people.Count == 0)
        {
            _filter.Stop();
            Fill(); // The last person of the picture before must go away too.
            return;
        }
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var step = (float)delta * Speed;
        _now += step;
        _passed += step;
        _step = step;
        var share = Math.Clamp((float)_passed / TickSeconds, 0, 1);
        MakeRoom();
        var sight = new Sight(camera, GetViewport());
        var floats = Width * 4;
        TurnHeads((float)delta);
        var eye = new Vector3(camera.GlobalPosition.X, camera.GlobalPosition.Y, camera.GlobalPosition.Z);
        Parallel.For(0, _people.Count, i =>
        {
            var person = _people[i];
            person.Advance(share, step, TickSeconds, _now);
            person.Level.Follow(LevelOf(person, sight), (float)delta);
            person.Fade.Follow(person.View.Id == AtEyes, IsBehind ? CameraArm.Shown(ToBody(person, eye)) : 1, (float)delta);
            if (person.Level.Now < 0)
            {
                return;
            }
            person.Shape();
            var row = _rows.AsSpan(i * floats, floats);
            _models.Rig.Solve(person.Pose, person.Joints, row);
            var look = person.View.Look;
            ReadOnlySpan<Color> colors = [look.Skin, look.Hair, look.Cloth, look.Trim];
            MemoryMarshal.Cast<Color, float>(colors).CopyTo(row[Rig.FloatsForBones..]);

            // The shader reads no alpha of a color, so two of them say where the eyes look.
            (row[Rig.FloatsForBones + 3], row[Rig.FloatsForBones + 7]) = (person.Neck.Eyes.X, person.Neck.Eyes.Y);
            // Nobody is made of glass, so the last numbers of the clothes say how wet they are.
            (row[Rig.FloatsForBones + 11], row[Rig.FloatsForBones + 15]) = (person.View.WetTo, person.View.Wetness);
        });
        ShowOwnArms(floats);
        foreach (var person in _people)
        {
            if (person.Steps)
            {
                Stepped?.Invoke(person.View.Id, new(person.Place.X, person.Place.Y, person.Place.Z));
            }
        }
        _image!.SetData(Width, _rows.Length / floats, false, Image.Format.Rgbaf, MemoryMarshal.AsBytes(_rows.AsSpan()));
        _texture!.Update(_image);
        _filter.Follow(_people.Max(person => person.Pixels), IsNear);
        Fill();
    }

    public override void _ExitTree() => _filter.Stop();

    private static ShaderMaterial Material(string name)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://People/{name}.gdshader") };
        var clear = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        material.SetShaderParameter("noise_map", ImageTexture.CreateFromImage(clear));
        return material;
    }

    // From the camera to the line between the feet and the eyes.
    private static float ToBody(Person person, Vector3 eye)
    {
        var tall = person.View.Look.Height * 0.93f;
        return Vector3.Distance(eye, person.Place with { Y = Math.Clamp(eye.Y, person.Place.Y, person.Place.Y + tall) });
    }

    private static int LevelOf(Person person, Sight sight)
    {
        var middle = person.Place + new Vector3(0, 0.9f, 0);
        person.Pixels = 0;
        if (!sight.Sees(middle, Reach))
        {
            return -1;
        }
        var tall = person.Pixels = sight.PixelsOf(middle, person.View.Look.Height);
        for (var level = 0; level < FarLevel; level++)
        {
            // A person near the border keeps the level, so that it does not change at each step of the camera.
            var border = Pixels[level] * (person.Level.Now == level ? 0.9f : 1);
            if (tall > border)
            {
                return level;
            }
        }
        return FarLevel;
    }

    /// <summary>The picture with one row for each person, and one for the own arms, grows with the crowd.</summary>
    private void MakeRoom()
    {
        var rows = _rows.Length / (Width * 4);
        if (_people.Count < rows)
        {
            return;
        }
        rows = Math.Max(64, Math.Max(_people.Count + 1, rows * 2));
        _rows = new float[rows * Width * 4];
        _image = Image.CreateEmpty(Width, rows, false, Image.Format.Rgbaf);
        _texture = ImageTexture.CreateFromImage(_image);
        _skin.SetShaderParameter("bones", _texture);
        _changingSkin.SetShaderParameter("bones", _texture);
    }

    private void Fill()
    {
        foreach (var clothes in _people.Select(person => person.View.Look.Clothes).Distinct().Where(clothes => !_bodies.ContainsKey(clothes)))
        {
            _bodies[clothes] = new BodyBatches(this, _models.Of(clothes), _skin, _changingSkin);
        }
        var all = _bodies.Values.SelectMany(bodies => bodies.All).Concat(_tools.Concat(_loads).Concat(_farLoads).OfType<Things>().SelectMany(things => things.All)).Concat<Batch?>(_gear!.All).OfType<Batch>().ToList();
        all.ForEach(batch => batch.Clear());
        for (var i = 0; i < _people.Count; i++)
        {
            var person = _people[i];
            if (person.Level.Now < 0)
            {
                continue;
            }
            var look = person.View.Look;
            var turn = Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn);
            var size = new Vector3(look.Width, 1, look.Width) * person.Scale;
            var isAtEyes = person.View.Id == AtEyes;

            // Nobody sees the change, because it grows slowly with the distance.
            var wider = Widest * Math.Clamp((WideFrom - person.Pixels) / (WideFrom - WideTo), 0, 1);
            var (seen, seenTurn) = isAtEyes ? _own : (person.Place, turn);
            var bodies = _bodies[look.Clothes];
            if (isAtEyes)
            {
                bodies.AddOwnArms(person, seen, seenTurn, _people.Count);
            }
            else
            {
                bodies.Add(person, seen, seenTurn, size, i, wider);
            }
            if (person.ArmorBits != 0 && !isAtEyes)
            {
                _gear.AddArmor(person, seen, seenTurn, size, i, wider);
            }
            if (person.View.Shown > 0.5f)
            {
                bodies.AddShadow(person, turn, size, i);
            }
            if (person.Pixels > SmallestTool || isAtEyes)
            {
                AddTool(person, seen, seenTurn);
                _gear.AddLeft(person, isAtEyes ? seen + Vector3.Transform(Gear.ShieldBeforeEyes(person) * person.Scale, seenTurn) : seen, seenTurn, person.Scale * Grown(person, SmallestTool));
            }
            if (person.Pixels > SmallestLoad)
            {
                AddLoad(person, seen, seenTurn);
            }
        }
        all.ForEach(batch => batch.Send());
    }

    // A thing in the hands grows from nothing, so it does not jump out of the hand.
    private float Grown(Person person, float smallest) => person.View.Id == AtEyes ? 1 : Math.Clamp(((person.Pixels / smallest) - 1) * 3, 0, 1);

    private void AddTool(Person person, Vector3 place, Spin turn)
    {
        var view = person.View;
        var size = new Vector3(person.Scale * Grown(person, SmallestTool));
        var tool = view.Tool != Tool.None ? view.Tool : view.Move switch
        {
            Move.DrawWater => Tool.Rope,
            Move.Eat => Tool.Bread,
            _ => person.HasArrow ? Tool.Arrow : Tool.None,
        };
        if (_tools[(int)tool] is { } tools)
        {
            var joint = view.IsToolInBelt ? InBelt(person.Joints[Bones.Hips]) : person.Joints[Bones.Tool];
            var way = turn * joint.Turn;
            var grip = joint.Place - Vector3.Transform(Vector3.UnitY * view.Slip, joint.Turn);
            tools.Add(person, place + Vector3.Transform(grip * person.Scale, turn), tool == Tool.Bucket ? Hanging(way) : way, size);
        }
    }

    // The head is over the belt and the handle hangs down, a little behind the left hip.
    private static Joint InBelt(Joint hips) =>
        new(hips.Place + Vector3.Transform(new(0.07f, -0.11f, -0.165f), hips.Turn), hips.Turn * Spin.CreateFromYawPitchRoll(MathF.PI / 2, 0, 0.12f));

    private void AddLoad(Person person, Vector3 place, Spin turn)
    {
        var view = person.View;
        if ((person.Level.Now < FarLevel ? _loads : _farLoads)[(int)view.Load] is { } loads)
        {
            var size = new Vector3(person.Scale * Grown(person, SmallestLoad));
            var joint = person.Joints[Bones.Load];
            var across = view.Load == Load.Amphora ? 0 : person.Across;
            var way = turn * joint.Turn * Spin.CreateFromAxisAngle(Vector3.UnitY, across * MathF.PI / 2);
            loads.Add(person, place + Vector3.Transform(joint.Place * person.Scale, turn), way, size);
        }
    }

    /// <summary>A bucket hangs straight down from the hand. Its bottom is at the front of the tool.</summary>
    private static Spin Hanging(Spin way)
    {
        var front = Vector3.Transform(Vector3.UnitZ, way);
        var down = Vector3.Normalize(Vector3.Lerp(front, -Vector3.UnitY, 0.85f));
        var axis = Vector3.Cross(front, down);
        var turn = new Spin(axis, 1 + Vector3.Dot(front, down));
        return turn.LengthSquared() < 1e-6f ? way : Spin.Normalize(turn) * way;
    }
}
