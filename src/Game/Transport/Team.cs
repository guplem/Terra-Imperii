using Godot;
using Terra.Game.Animals;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Life;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>What a team does in a picture.</summary>
/// <param name="At">The middle of the animals, in metres. Y is south.</param>
/// <param name="Way">The direction of the carrier.</param>
/// <param name="Look">From the middle to what they look at in the stall.</param>
/// <param name="Hand">The hand of the leader with the rope, or null.</param>
/// <param name="IsAway">They are not below the yoke.</param>
/// <param name="IsHome">They are in the stall.</param>
/// <param name="IsNight">They sleep.</param>
internal readonly record struct TeamScene(Vector2 At, Vector2 Way, Vector2 Look, Vector3? Hand, bool IsAway, bool IsHome, bool IsNight);

/// <summary>
/// The animals of one carrier on the screen: a donkey, or two oxen side by side. The way over the ground moves their legs,
/// also when they go back or turn on the spot.
/// </summary>
internal sealed partial class Team : Node3D
{
    // Radians in a second of the game.
    private const float Turns = 1.9f;

    // From the middle of the body to a foot, for the steps of a turn.
    private const float Legs = 0.45f;
    private const float Moves = 0.06f;
    private const int Pieces = 5;

    // Where the rope is tied, in the rest pose: below the head. The measures come from `art/animals`.
    private static readonly Vector3 Donkey = new(0.06f, 1.0f, 0.95f);
    private static readonly Vector3 Ox = new(0.10f, 0.98f, 1.27f);
    private static readonly ArrayMesh RopeMesh = OneRope();

    private readonly CarrierKind _kind;
    private readonly LandView _land;
    private readonly HerdView _herd;
    private readonly int _back;
    private readonly int _head;
    private readonly Habit[] _habits;
    private readonly MultiMesh _rope = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = RopeMesh, InstanceCount = Pieces, VisibleInstanceCount = 0 };
    private readonly GeometryInstance3D _ropes;
    private Vector2? _at;
    private float _heading;
    private float _step;
    private float _pace;
    private bool _wasHome;

    public Team(LandView land, CarrierType type, Paints paints, int seed, Func<float, float, float> floor)
    {
        (_land, _kind) = (land, CarrierKinds.Of(type));
        var name = NameOf(type);
        _herd = new(land, [.. Enumerable.Repeat(name, _kind.Animals)], floor);
        AddChild(_herd);
        var model = _herd.ModelOf(0);
        (_back, _head) = (model.Bone("Spine"), model.Bone("Head"));
        var random = new Random(seed);
        _habits = [.. Enumerable.Range(0, _kind.Animals).Select(_ => new Habit(random.NextSingle, model.TurnOf, leaps: false))];
        AddChild(_ropes = new MultiMeshInstance3D { Multimesh = _rope, MaterialOverride = paints.Solid });
    }

    public Team()
        : this(null!, default, null!, 0, null!)
    {
    }

    public static string NameOf(CarrierType type) => type == CarrierType.Donkey ? "Donkey" : "Ox";

    /// <summary>The saddle of the first animal, with the movement of its back.</summary>
    public Transform3D Saddle => _herd.Seat(0, _back);

    /// <param name="scene">What the rules say.</param>
    /// <param name="step">The seconds of the game in this picture.</param>
    /// <param name="shown">From 0 to 1.</param>
    public void Show(TeamScene scene, float step, float shown)
    {
        var moved = scene.At - (_at ?? scene.At);
        if (_at is null || moved.Length() > 5)
        {
            (moved, _heading) = (Vector2.Zero, Angle(scene.IsHome ? scene.Look : scene.Way));
        }
        _at = scene.At;

        // Oxen go back to the yoke with their heads to the stall, as real ones do. A donkey turns around.
        var isPair = _kind.Yoke > 0;
        var face = !scene.IsAway || isPair ? scene.IsHome ? scene.Look : scene.Way
            : scene.IsHome ? scene.Look : moved.Length() > 0.001f ? moved : new(Mathf.Sin(_heading), Mathf.Cos(_heading));
        var turn = Mathf.AngleDifference(_heading, Angle(face));
        var turned = scene.IsAway ? Mathf.Clamp(turn, -Turns * step, Turns * step) : turn;
        _heading += turned;
        var forward = moved.Dot(new(Mathf.Sin(_heading), Mathf.Cos(_heading)));
        var metres = (moved.Length() + (Mathf.Abs(turned) * Legs)) * (forward < -0.0005f ? -1 : 1);
        _pace = step > 0 ? Mathf.Lerp(_pace, Mathf.Abs(metres) / step, Mathf.Min(1, step * 8)) : _pace;
        var walks = _pace > Moves;
        for (var i = 0; i < _habits.Length; i++)
        {
            Draw(i, scene, walks, metres, step, shown);
        }
        _wasHome = scene.IsHome && !walks;
        Tie(scene.Hand, shown);
    }

    private void Draw(int number, TeamScene scene, bool walks, float metres, float step, float shown)
    {
        var (habit, model) = (_habits[number], _herd.ModelOf(number));
        var stride = model.TurnOf(Act.Walk).Stride;
        if (number == 0)
        {
            _step = Mathf.PosMod(_step + (metres / stride), 1);
        }
        Act act;
        float moment;
        if (scene.IsHome && !walks)
        {
            if (!_wasHome)
            {
                habit.Begin();
            }
            habit.Live(scene.IsNight ? Wish.Rest : Wish.Calm, step, 0);
            (act, moment) = (habit.Act, habit.Moment);
        }
        else
        {
            // The second ox does not walk in the same step.
            (act, moment) = walks ? (Act.Walk, Mathf.PosMod(_step + (number * 0.41f), 1)) : (Act.Stand, Mathf.PosMod((Time.GetTicksMsec() / 1000f / model.TurnOf(Act.Stand).Seconds) + (number * 0.37f), 1));
        }
        var aside = _habits.Length == 1 ? 0 : (number == 0 ? 1 : -1) * OxCartMesh.Pair;
        var at = scene.At + (new Vector2(Mathf.Cos(_heading), -Mathf.Sin(_heading)) * aside);
        _herd.Set(number, new(new(at.X, _land.FloorAt(at.X, at.Y), at.Y), _heading, 1, shown, act, moment, 0, 0, 0));
    }

    // The rope hangs a little between the hand and the halter.
    private void Tie(Vector3? hand, float shown)
    {
        _rope.VisibleInstanceCount = hand is null || shown < 1 ? 0 : Pieces;
        if (hand is not { } from)
        {
            return;
        }
        var to = _herd.Seat(0, _head) * (_kind.Yoke > 0 ? Ox : Donkey);
        var slack = Mathf.Max(0.02f, 0.16f - (from.DistanceTo(to) * 0.08f));
        Vector3 At(int i) => from.Lerp(to, i / (float)Pieces) + (Vector3.Down * (slack * Mathf.Sin(Mathf.Pi * i / Pieces)));
        for (var i = 0; i < Pieces; i++)
        {
            var along = At(i + 1) - At(i);
            var side = along.Cross(Vector3.Up).Normalized();
            _rope.SetInstanceTransform(i, new(new Basis(side, along, side.Cross(along.Normalized())), At(i)));
        }
    }

    private static ArrayMesh OneRope()
    {
        var sculpt = new Sculpt();
        sculpt.Tube(Vector3.Zero, Vector3.Up, 0.013f, 0.013f, 5, new("cbb587"), new("cbb587"));
        return sculpt.Build();
    }

    private static float Angle(Vector2 way) => Mathf.Atan2(way.X, way.Y);
}
