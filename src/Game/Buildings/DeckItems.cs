using Godot;
using Terra.Play.Build;

namespace Terra.Game.Buildings;

/// <summary>
/// The logs, the boards, the piles and the stones of a bridge that is not ready. Each one is a thing of its own while people carry it.
/// A span with all its things in place is one mesh.
/// </summary>
internal sealed partial class DeckItems : Node3D
{
    private const float FadeSeconds = 0.5f;

    private static readonly Color Hemp = new("b59a6a");

    private readonly DeckCrew _crew;
    private readonly DeckMeshes _meshes;
    private readonly Func<Vector3, Vector3> _place;
    private readonly DeckGround? _ground;
    private readonly (DeckPiece Piece, DeckItem[] Items)[] _all;
    private readonly DeckItem[] _loose;
    private readonly Dictionary<DeckItem, Thing> _parts = [];
    private readonly Dictionary<DeckPiece, MeshInstance3D> _pieces = [];
    private readonly HashSet<DeckPiece> _wholes = [];
    private readonly Dictionary<int, MeshInstance3D> _ropes = [];

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="crew">The people and the things in their hands.</param>
    /// <param name="meshes">The meshes of the things at their last place.</param>
    /// <param name="place">From a place of the crew to this node: to the side, high over the floor, and along.</param>
    /// <param name="ground">What is below the feet on a bridge of stone.</param>
    public DeckItems(DeckWork work, DeckCrew crew, DeckMeshes meshes, Func<Vector3, Vector3> place, DeckGround? ground)
    {
        (_crew, _meshes, _place, _ground) = (crew, meshes, place, ground);
        var items = crew.Items.ToLookup(item => (item.Part, item.Span));
        _all = [.. work.Pieces.Select(piece => (piece, items[(piece.Part, piece.Span)].ToArray()))];
        _loose = [.. crew.Items.Where(crew.Plan.IsLoose)];
    }

    /// <summary>Calls this for each mesh, to give it its look.</summary>
    public required Action<MeshInstance3D, float> Paint { get; init; }

    /// <summary>Puts each thing where the crew has it.</summary>
    /// <param name="seconds">The time since the last picture, or 0 when all things are where they are from the start.</param>
    public void Follow(float seconds)
    {
        foreach (var (piece, items) in _all)
        {
            var isWhole = Array.TrueForAll(items, _crew.IsPlaced) && (_wholes.Contains(piece) || Array.TrueForAll(items, IsClear));
            if (isWhole && _wholes.Contains(piece))
            {
                continue;
            }
            if (isWhole && !_pieces.ContainsKey(piece))
            {
                _pieces[piece] = Add(_meshes.Of(piece));
            }
            if (_pieces.TryGetValue(piece, out var all))
            {
                all.Visible = isWhole;
            }
            _ = isWhole ? _wholes.Add(piece) : _wholes.Remove(piece);
            foreach (var item in items)
            {
                Set(item, isWhole ? null : _crew.PoseOf(item), seconds);
            }
        }
        foreach (var item in _loose)
        {
            Set(item, _crew.PoseOf(item), seconds);
        }
        foreach (var person in _crew.People.Concat(_ropes.Keys).ToHashSet())
        {
            Pull(person);
        }
    }

    // No thing of the bridge is on its way out of the picture or into it.
    private bool IsClear(DeckItem item) => !_parts.TryGetValue(item, out var thing) || !thing.Part.Visible || thing.Shown >= 1;

    private void Set(DeckItem item, DeckPose? pose, float seconds)
    {
        if (!_parts.TryGetValue(item, out var thing))
        {
            if (pose is null)
            {
                return;
            }
            var back = _crew.Plan.IsLoose(item) ? Transform3D.Identity : Frame(item, _crew.Plan.Rest(item)).AffineInverse();
            _parts[item] = thing = new(Add(_meshes.Of(item)), back);
            thing.Part.Visible = false;
        }

        // A stone that lies at its place needs nothing.
        if (pose is not null && pose == thing.Pose && thing.Shown >= 1 && thing.Part.Visible && _crew.IsPlaced(item) && !_crew.IsMoving(item))
        {
            return;
        }

        // When nobody has it in the hands, it comes softly: the player builds alone, or took the body of a carrier away.
        var isFar = thing.Pose is { } last && pose is { } to && System.Numerics.Vector3.Distance(last.Tail, to.Tail) > 1 + (8 * seconds);
        var goes = thing.Part.Visible && isFar && !_crew.IsMoving(item) && seconds > 0;
        var before = thing.Shown;
        thing.Shown = goes ? thing.Shown - (seconds / FadeSeconds) : thing.Part.Visible ? Math.Min(thing.Shown + (seconds / FadeSeconds), 1)
            : seconds > 0 && !_crew.IsMoving(item) ? 0 : 1;
        if (goes && thing.Shown > 0)
        {
            Paint(thing.Part, thing.Shown);
            return;
        }
        thing.Pose = pose;
        thing.Part.Visible = pose is not null;
        if (pose is { } now)
        {
            thing.Shown = Math.Max(thing.Shown, 0);
            thing.Part.Transform = Frame(item, now) * thing.Back;
            if (before != thing.Shown)
            {
                Paint(thing.Part, Math.Max(thing.Shown, 0.01f));
            }
        }
    }

    // A thing keeps its form, so its frame comes from its two ends.
    private Transform3D Frame(DeckItem item, DeckPose pose)
    {
        var share = _ground is null ? 0 : Held(item, pose);
        var (tail, front) = (Place(item, pose, pose.Tail, share), Place(item, pose, pose.Front, share));
        var way = (front - tail).Normalized();

        // A pile stands up, and the other things turn around on the shoulder.
        var up = item.Part == DeckPart.Piles ? _place(Vector3.Right) - _place(Vector3.Zero) : Vector3.Up;
        var side = up.Cross(way).Normalized();
        return new Transform3D(new Basis(side, way.Cross(side), way), tail).RotatedLocal(Vector3.Back, pose.Roll);
    }

    // How much a thing follows the feet of the people: all of it in their hands, and nothing at its last place.
    private float Held(DeckItem item, DeckPose pose) => item.Part switch
    {
        DeckPart.Sled or DeckPart.Stage => 1,
        DeckPart.Fill => 0,
        DeckPart.Centre => Mathf.Clamp(pose.Tail.Y / 1.5f, 0, 1),
        _ => Mathf.Clamp(Apart(pose, _crew.Plan.Rest(item)), 0, 1),
    };

    private static float Apart(DeckPose one, DeckPose other) => (one.Tail + one.Front - other.Tail - other.Front).Length() / 2;

    private Vector3 Place(DeckItem item, DeckPose pose, System.Numerics.Vector3 point, float share)
    {
        var place = _place(new(point.X, point.Y, point.Z));
        if (_ground is null)
        {
            return place;
        }
        var over = place.Y + (share * _ground.Over(point.Z));
        if (item.Part == DeckPart.Stage)
        {
            // The logs are straight, and the floor below them is bent.
            var own = ArchPlan.InStage(item.Number);
            var line = _ground.Line(MathF.Round(pose.Tail.Z - own.Y, 3), point.Z) + point.Y;
            over = Mathf.Lerp(over, line, Mathf.Clamp(1 - (Mathf.Abs(pose.Tail.X - own.X) * 2), 0, 1));
        }
        return place with { Y = over };
    }

    // The rope goes over the shoulder to both piles of a load. Hands also let a stone down on it.
    private void Pull(int person)
    {
        var ends = Ends(person);
        if (ends.Count == 0)
        {
            if (_ropes.Remove(person, out var old))
            {
                old.QueueFree();
            }
            return;
        }
        if (!_ropes.TryGetValue(person, out var rope))
        {
            _ropes[person] = rope = Add(new());
        }
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (hand, to) in ends)
        {
            var across = (to - hand).Cross(Vector3.Up);
            across = (across.LengthSquared() < 0.0001f ? Vector3.Right : across.Normalized()) * 0.018f;
            var up = across.Cross(to - hand).Normalized() * 0.018f;
            Vector3[] ring = [across, up, -across, -up];
            for (var i = 0; i < 4; i++)
            {
                var (a, b) = (ring[i], ring[(i + 1) % 4]);
                tool.SetColor(Hemp);
                tool.SetNormal((a + b).Normalized());
                foreach (var point in (Vector3[])[hand + a, to + a, to + b, hand + a, to + b, hand + b])
                {
                    tool.AddVertex(point);
                }
            }
        }
        rope.Mesh = tool.Commit();
    }

    // Both ends of each rope of this person.
    private List<(Vector3 Hand, Vector3 End)> Ends(int person)
    {
        List<(Vector3, Vector3)> ropes = [];
        if (!_crew.People.Contains(person))
        {
            return ropes;
        }
        var body = _crew.At(person);
        var feet = body.Feet;
        Vector3 Over(Vector3 place) => _place(place) + (Vector3.Up * (_ground?.Feet(place.X, place.Z) ?? 0));
        if (_crew.RopeOf(person) is { } load)
        {
            var hand = Over(new(feet.X + 0.18f, 1.3f, feet.Y - 0.08f));
            foreach (var end in (System.Numerics.Vector3[])[load.Left, load.Right])
            {
                ropes.Add((hand, _place(new(end.X, end.Y + 0.1f, end.Z - 0.12f)) + (Vector3.Up * (_ground?.Over(end.Z) ?? 0))));
            }
        }
        var face = body.Face ?? new(0, 1);
        foreach (var pose in _crew.HangingFrom(person))
        {
            // A frame hangs on two ropes from the top of its bow, and a stone on one.
            var isFrame = (pose.Front - pose.Tail).Length() > 3;
            foreach (var share in isFrame ? (float[])[0.4f, 0.6f] : [0.5f])
            {
                var on = System.Numerics.Vector3.Lerp(pose.Tail, pose.Front, share);
                var end = _place(new(on.X, on.Y + (isFrame ? -0.95f : 0.2f), on.Z));
                ropes.Add((Over(new(feet.X + (face.X * 0.4f), 1, feet.Y + (face.Y * 0.4f))), end));
            }
        }
        return ropes;
    }

    private MeshInstance3D Add(ArrayMesh mesh)
    {
        var part = new MeshInstance3D { Mesh = mesh };
        AddChild(part);
        Paint(part, 1);
        return part;
    }

    private sealed class Thing(MeshInstance3D part, Transform3D back)
    {
        public MeshInstance3D Part { get; } = part;

        public Transform3D Back { get; } = back;

        public DeckPose? Pose { get; set; }

        public float Shown { get; set; } = 1;
    }
}
