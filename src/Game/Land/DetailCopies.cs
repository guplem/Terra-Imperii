using Godot;
using Terra.Play.Details;

namespace Terra.Game.Land;

/// <summary>
/// One shape that a detail shows. `Mixed` is the material while another detail takes its place, pixel by pixel. With no
/// such material, the shape grows and shrinks. A shape in a group of the scene can go away with the winter.
/// </summary>
internal sealed record DetailShape(
    Mesh Mesh,
    Material Material,
    Material? Mixed = null,
    GeometryInstance3D.ShadowCastingSetting Shadow = GeometryInstance3D.ShadowCastingSetting.Off,
    StringName? Group = null);

/// <summary>
/// Many copies of one thing that stand together. Each copy has its own detail for its distance, and changes softly. The
/// card gets only the copies that it must draw, so a copy costs its triangles only in the details that show it, and only
/// while it or its shadow is in the picture.
/// </summary>
internal sealed partial class DetailCopies : Node3D
{
    private readonly DetailWatch _watch;
    private readonly DetailShape[][] _details;
    private readonly DetailGroup _group;
    private readonly SeenCopies _seen;
    private readonly bool _isShadow;
    private readonly bool _hasShadow;
    private readonly float _farthest;
    private readonly Aabb _box;
    private readonly float[] _all;
    private readonly Dictionary<(int Detail, bool Mixed), Drawn> _sets = [];
    private bool[]? _isGone;
    private bool _isMoved;
    private bool _isShown;

    /// <param name="watch">It gives the camera to all groups.</param>
    /// <param name="copies">The places of the copies.</param>
    /// <param name="details">The shapes of each detail, from near to far. An empty list shows nothing.</param>
    /// <param name="limits">The distances between the details.</param>
    /// <param name="largest">The shape that needs the most room.</param>
    public DetailCopies(DetailWatch watch, IReadOnlyList<Copy> copies, DetailShape[][] details, float[] limits, Mesh largest)
    {
        (_watch, _details) = (watch, details);
        _group = new([.. copies.Select(copy => new System.Numerics.Vector3(copy.Place.X, copy.Place.Y, copy.Place.Z))], limits);
        var shape = largest.GetAabb();
        _box = Scatter.Around(copies, shape);
        var rooms = copies.Select(copy => Scatter.Cylinder(copy, shape)).ToArray();
        _seen = new(
            [.. rooms.Select(room => new System.Numerics.Vector3(room.Middle.X, room.Middle.Y, room.Middle.Z))],
            [.. rooms.Select(room => new System.Numerics.Vector2(room.Half.X, room.Half.Y))]);
        var shadows = details.SelectMany(shapes => shapes).Select(one => one.Shadow).ToHashSet();
        _isShadow = shadows.SetEquals([GeometryInstance3D.ShadowCastingSetting.ShadowsOnly]);
        _hasShadow = !shadows.SetEquals([GeometryInstance3D.ShadowCastingSetting.Off]);
        _farthest = limits[^1];
        _all = new float[copies.Count * Scatter.Values];
        for (var i = 0; i < copies.Count; i++)
        {
            Scatter.Write(copies[i], _all.AsSpan(i * Scatter.Values, Scatter.Values));
        }
    }

    /// <summary>Counts the copies of each detail. A copy that is gone does not count.</summary>
    public void CountDetails(int[] counts)
    {
        var shown = _group.Shown;
        for (var i = 0; i < shown.Length; i++)
        {
            if (_isGone?[i] != true)
            {
                counts[Math.Min(shown[i].Now, counts.Length - 1)]++;
            }
        }
    }

    /// <summary>Says if the shapes of a group show at this moment.</summary>
    public Func<StringName, bool> IsShown { get; init; } = _ => true;

    /// <summary>
    /// Another group shows the same copies where this one has an empty detail. So a copy changes to it pixel by pixel, and
    /// does not go into the ground.
    /// </summary>
    public bool HasPartner { get; init; }

    /// <summary>These copies take the place of older ones, and the changes that run now go on.</summary>
    public void Keep(DetailCopies old) => _group.Keep(old._group);

    /// <summary>The detail that the copy at a place shows now.</summary>
    public int? DetailAt(Vector3 place) => NumberAt(place) is null ? null : _group.At(new(place.X, place.Y, place.Z));

    /// <summary>Takes the copy at a place away. It returns false when none is there.</summary>
    public bool Remove(Vector3 place)
    {
        if (NumberAt(place) is not { } copy)
        {
            return false;
        }
        (_isGone ??= new bool[_group.Shown.Length])[copy] = true;
        _isMoved = true;
        return true;
    }

    private int? NumberAt(Vector3 place) => _group.IndexOf(new(place.X, place.Y, place.Z)) is >= 0 and var copy && _isGone?[copy] != true ? copy : null;

    /// <summary>Gives a copy another size or tint. Its place stays the same.</summary>
    public void Change(int copy, Copy now)
    {
        Scatter.Write(now, _all.AsSpan(copy * Scatter.Values, Scatter.Values));
        _isMoved = true;
    }

    public override void _EnterTree() => _watch.Add(this);

    public override void _ExitTree() => _watch.Remove(this);

    /// <summary>Looks from the eye. It returns how far the eye can go, in metres, before this group needs another look.</summary>
    public float Follow(System.Numerics.Vector3 eye, float now, float reach, ViewSpace space)
    {
        var isOther = _group.Follow(eye, now, reach);
        if (_group.Only is { } only && _details[only].Length == 0)
        {
            Clear();
            _isShown = false;
            return _group.Still;
        }
        isOther |= _seen.Follow(_isShadow ? space.Shadows : _hasShadow ? space.Both : space.Picture, eye, _farthest * reach);
        if (_seen.IsNone && !_isShown)
        {
            // The details of a tile behind the camera change too, but the card needs to know only when somebody sees it.
            return 0;
        }
        if (!isOther && !_isMoved)
        {
            return 0;
        }
        (_isMoved, _isShown) = (false, !_seen.IsNone);
        foreach (var set in _sets.Values)
        {
            set.Count = 0;
        }
        var shown = _group.Shown;
        for (var i = 0; i < shown.Length; i++)
        {
            if (!_seen[i] || _isGone?[i] == true)
            {
                continue;
            }
            var detail = shown[i];
            Put(i, detail.Now, detail.Changes ? detail.Before : -1, detail.Since + 1);
            if (detail.Changes)
            {
                Put(i, detail.Before, detail.Now, -(detail.Since + 1));
            }
        }
        foreach (var set in _sets.Values)
        {
            set.Send();
        }
        return 0;
    }

    private void Clear()
    {
        foreach (var set in _sets.Values)
        {
            set.Count = 0;
            set.Send();
        }
    }

    private void Put(int copy, int detail, int other, float mark)
    {
        var shapes = _details[detail];
        if (shapes.Length == 0)
        {
            return;
        }
        var isMixed = other >= 0 && (HasPartner || _details[other].Length > 0) && shapes[0].Mixed is not null;
        if (!_sets.TryGetValue((detail, isMixed), out var set))
        {
            _sets[(detail, isMixed)] = set = new Drawn(this, shapes, isMixed);
        }
        set.Add(_all.AsSpan(copy * Scatter.Values, Scatter.Values), other < 0 ? 0 : mark);
    }

    // The copies that show the same shapes with the same material now.
    private sealed class Drawn
    {
        // Few copies of a tile are near at one time, so a set begins small and grows.
        private const int First = 16;

        private readonly int _most;
        private float[] _values;
        private readonly MultiMesh[] _many;
        private readonly Node3D _node = new();
        private bool _hadSome = true;

        public Drawn(DetailCopies owner, DetailShape[] shapes, bool isMixed)
        {
            _most = owner._all.Length;
            _values = new float[Math.Min(_most, First * Scatter.Values)];
            _many = new MultiMesh[shapes.Length];
            for (var i = 0; i < shapes.Length; i++)
            {
                var shape = shapes[i];
                _many[i] = Scatter.Many(shape.Mesh, _values.Length / Scatter.Values);
                _many[i].CustomAabb = owner._box;
                var part = new MultiMeshInstance3D
                {
                    Multimesh = _many[i],
                    MaterialOverride = isMixed ? shape.Mixed : shape.Material,
                    CustomAabb = owner._box,
                    CastShadow = shape.Shadow,
                };
                if (shape.Group is { } group)
                {
                    part.AddToGroup(group);
                    part.Visible = owner.IsShown(group);
                }
                _node.AddChild(part);
            }
            owner.AddChild(_node);
        }

        public int Count { get; set; }

        public void Add(ReadOnlySpan<float> copy, float mark)
        {
            if (Count * Scatter.Values == _values.Length)
            {
                Array.Resize(ref _values, Math.Min(_most, _values.Length * 2));
            }
            var place = _values.AsSpan(Count * Scatter.Values, Scatter.Values);
            copy.CopyTo(place);
            place[^1] = mark;
            Count++;
        }

        public void Send()
        {
            if (Count == 0 && !_hadSome)
            {
                return;
            }
            _hadSome = Count > 0;
            _node.Visible = _hadSome;
            foreach (var many in _hadSome ? _many : [])
            {
                var room = _values.Length / Scatter.Values;
                if (many.InstanceCount != room)
                {
                    many.InstanceCount = room;
                }
                RenderingServer.MultimeshSetBuffer(many.GetRid(), _values);
                many.VisibleInstanceCount = Count;
            }
        }
    }
}
