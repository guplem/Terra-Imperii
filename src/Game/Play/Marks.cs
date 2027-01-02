using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Pets;
using Terra.Game.Transport;
using Terra.Play.Diplomacy;
using Terra.Play.Fights;
using Terra.Play.Orders;
using Terra.Play.Roads;
using Terra.Play.Selections;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>
/// The marks on the ground: a soft ring around each selected thing, a weak one below the pointer, and a ring that
/// closes where the player gave an order. A thing of another city has a wider mark in the color of that city.
/// </summary>
internal sealed partial class Marks : Node3D
{
    public static readonly Color Selected = new(1f, 0.93f, 0.62f, 0.95f);
    public static readonly Color Hovered = new(1f, 1f, 1f, 0.5f);
    public static readonly Color Fits = new("9bd35a");

    /// <summary>It fits, but another city will complain.</summary>
    public static readonly Color Risky = new("f0a92e");
    public static readonly Color Refused = new("e2593a");
    private static readonly Color Helper = new(0.72f, 0.88f, 1f, 0.6f);

    // The colors of the copies of a mesh are linear light. Without this, the red is a pale brown.
    private static readonly Color Foe = new Color(0.95f, 0.25f, 0.16f, 0.95f).SrgbToLinear();

    // A foreign mark is a little see-through below the pointer, and full after a click.
    private const float TheirsHovered = 0.8f;
    private const float Wide = 0.17f;
    private const float TheirsWide = 0.3f;
    private const float Lift = 0.13f;

    // The mark of the thing in front of a led body is weaker than the one of a selection.
    private const float Soft = 0.5f;

    // A cat that lies is only a hand high, so its ring lies lower. Else it would cut through the body.
    private const float PetLift = 0.03f;
    private const float AnswerSeconds = 0.9f;

    private readonly PlayState _play;
    private readonly LandView _land;
    private readonly PeopleView _people;
    private readonly CartsView _carts;
    private readonly PetsView _pets;
    private readonly WildHerdsView _herds;
    private readonly RoadCity _roads;
    private readonly ShaderMaterial _ring = new() { Shader = GD.Load<Shader>("res://Play/mark.gdshader") };
    private readonly ShaderMaterial _band = new() { Shader = GD.Load<Shader>("res://Play/mark.gdshader") };
    private readonly MultiMesh _rings = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Quad(), InstanceCount = 512 };
    private readonly Dictionary<int, MeshInstance3D> _outlines = [];
    private readonly GoalLine _goal;

    public Marks(PlayState play, LandView land, PeopleView people, CartsView carts, PetsView pets, WildHerdsView herds, RoadCity roads)
    {
        (_play, _land, _people, _carts, _pets, _herds, _roads) = (play, land, people, carts, pets, herds, roads);
        _band.SetShaderParameter("is_band", true);
        AddChild(new MultiMeshInstance3D
        {
            Multimesh = _rings,
            MaterialOverride = _ring,
            CustomAabb = new Aabb(new(-500, -200, -500), new(2500, 900, 2500)),
        });
        AddChild(_goal = new GoalLine(play, land, people));
        play.Answered += Close;
    }

    /// <summary>The thing below the pointer.</summary>
    public int Hover { get; set; }

    /// <summary>What a right click would touch, such as the other trees of a group.</summary>
    public IReadOnlyList<int> Touched { get; set; } = [];

    public override void _Process(double delta)
    {
        // A led body sees one mark alone: the thing that its key acts on. The others belong to the view from above.
        var isLed = _play.Mode == Mode.Leading;
        _goal.Visible = !isLed;
        if (isLed)
        {
            MarkOffered(_play.LedTarget);
            return;
        }
        var world = _play.World;
        var count = 0;
        void Ring(Vector3 place, float radius, Color color) => Put(OnGround(place, radius), color);
        void Put(Transform3D at, Color color)
        {
            if (count < _rings.InstanceCount)
            {
                _rings.SetInstanceTransform(count, at);
                _rings.SetInstanceColor(count++, color);
            }
        }
        var active = _play.Selection.Active(world).ToHashSet();
        var workplaces = active.Where(id => Kind.Of(world, id).Thing == Thing.Building).ToHashSet();
        var isWar = Foes.AreThere(world);
        var targets = isWar ? active.Select(id => Foes.TargetOf(world, id)).ToHashSet() : [];
        var eye = GetViewport().GetCamera3D().GlobalPosition;
        foreach (var figure in _people.Figures)
        {
            var radius = Mathf.Max(0.55f, eye.DistanceTo(figure.Place) * 0.0085f);
            if (isWar && Foes.IsFoe(world, figure.Id))
            {
                // The rule of the ring is the same as for our people. A bright one is the target of the selection.
                Ring(figure.Place, radius * (targets.Contains(figure.Id) ? 1.25f : 1), targets.Contains(figure.Id) || figure.Id == Hover ? Foe : Foe with { A = 0.7f });
            }
            else if ((_play.Selection.Has(figure.Id) || figure.Id == Hover) && Theirs(figure.Id) is { } theirs)
            {
                Ring(figure.Place, radius * 1.1f, theirs.SrgbToLinear());
            }
            else if (_play.Selection.Has(figure.Id))
            {
                Ring(figure.Place, radius, active.Contains(figure.Id) ? Selected : Selected with { A = 0.35f });
            }
            else if (figure.Id == Hover)
            {
                Ring(figure.Place, radius, Hovered);
            }
            else if (workplaces.Count > 0 && world.TryGet<Job>(new(figure.Id), out var job) && workplaces.Contains(job.Workplace))
            {
                Ring(figure.Place, radius, Helper);
            }
        }
        foreach (var pet in _pets.Shown.Where(pet => pet.Pet.Id == Hover || _play.Selection.Has(pet.Pet.Id)))
        {
            var radius = Mathf.Max(0.4f, eye.DistanceTo(pet.Place) * 0.0085f);
            Put(pet.Body.OnFloor ? new(Basis.Identity.Scaled(Vector3.One * radius), pet.Place + (Vector3.Up * PetLift)) : OnGround(pet.Place, radius, PetLift), _play.Selection.Has(pet.Pet.Id) ? Selected : Hovered);
        }
        foreach (var animal in _herds.Animals.Where(animal => animal.Herd == Hover || _play.Selection.Has(animal.Herd)))
        {
            // An order is for the whole herd, so its rings are quiet: together they say one thing.
            var ring = _play.Selection.Has(animal.Herd) ? Selected : Hovered;
            Ring(animal.Place, Mathf.Max(animal.Tall * 0.6f, eye.DistanceTo(animal.Place) * 0.005f), ring with { A = ring.A * 0.5f });
        }
        foreach (var (id, place) in _carts.Places)
        {
            // The place of the picture: the rules move a cart only ten times in a second.
            if (id == Hover || _play.Selection.Has(id))
            {
                Ring(place.Origin, 1.25f, Theirs(id)?.SrgbToLinear() ?? (_play.Selection.Has(id) ? Selected : Hovered));
            }
        }
        foreach (var id in _play.Selection.Items.Append(Hover).Concat(Touched).Where(id => id != 0).Distinct())
        {
            var kind = Kind.Of(world, id);
            if (kind.Thing is Thing.Tree or Thing.Wild or Thing.Pile or Thing.Stone or Thing.Grave || kind is { IsBuilt: true, Role: Role.Road or Role.Canal })
            {
                Ring(Seen(id, world.Get<Position>(new(id))), 1.25f, Theirs(id)?.SrgbToLinear() ?? (_play.Selection.Has(id) ? Selected : Hovered));
            }
        }
        _rings.VisibleInstanceCount = count;
        var doomed = Terra.Play.Build.Waiting.Demolitions(_play.Clock.Waiting);
        Outlines(active, _play.Selection.Items.Append(Hover).Concat(Touched).Concat(doomed), doomed);
    }

    // The mark of a road lies on its stones, and they can be beside the cell.
    private Vector3 Seen(int id, Position at)
    {
        var place = Kind.Of(_play.World, id) is { IsBuilt: true, Role: Role.Road } && _roads.Shape.Has(Cell.Of(at)) ? _roads.Shape.At(Cell.Of(at)) : new(at.X / 1000f, at.Z / 1000f);
        return new(place.X, 0, place.Y);
    }

    // A soft line around a building, or a soft ring under another thing. It does not move and does not blink.
    private void MarkOffered(int id)
    {
        var isBuilding = _play.City.Views.ContainsKey(id) || _play.City.Bridges.ContainsKey(id);
        _rings.VisibleInstanceCount = 0;
        if (id != 0 && !isBuilding && _play.World.TryGet<Position>(new(id), out var at))
        {
            _rings.SetInstanceTransform(0, OnGround(Seen(id, at), 1));
            _rings.SetInstanceColor(0, Selected with { A = Soft });
            _rings.VisibleInstanceCount = 1;
        }
        Outlines([], [id], [], Soft);
    }

    // The color of the city that owns a thing. Null for ours.
    private Color? Theirs(int id) => NeighborNews.FlagOfThing(_play.World, id) is { } flag ? new Color(flag.Border) { A = _play.Selection.Has(id) ? 1 : TheirsHovered } : null;

    private void Outlines(HashSet<int> active, IEnumerable<int> marked, IEnumerable<int> doomed, float soft = 1)
    {
        var wanted = marked.Where(id => _play.City.Views.ContainsKey(id) || _play.City.Bridges.ContainsKey(id)).ToHashSet();
        foreach (var gone in _outlines.Keys.Where(id => !wanted.Contains(id)).ToList())
        {
            _outlines[gone].QueueFree();
            _outlines.Remove(gone);
        }
        foreach (var id in wanted)
        {
            if (!_outlines.TryGetValue(id, out var outline))
            {
                outline = new MeshInstance3D { Mesh = _play.City.Views.TryGetValue(id, out var view) ? Outline(view.Model.Ground.Merge(view.Model.Yard.Square), view.Transform, (x, z) => Mathf.Max(_land.SurfaceAt(x, z), _land.GroundAt(x, z)), view.IsForeign ? TheirsWide : Wide) : Outline(_play.City.Bridges[id]), MaterialOverride = _band };
                _outlines[id] = outline;
                AddChild(outline);
            }
            var isSelected = _play.Selection.Has(id);
            outline.SetInstanceShaderParameter("tint", doomed.Contains(id) ? Refused : Theirs(id) ?? (isSelected ? Selected : Hovered));
            // Two tones: a green line alone is hard to see on the grass, and a player who sees colors badly needs the contrast.
            outline.SetInstanceShaderParameter("rim", !doomed.Contains(id) && NeighborNews.FlagOfThing(_play.World, id) is { } flag ? new Color(flag.Cloth).Darkened(0.35f) : new Color(0, 0, 0, 0));
            outline.SetInstanceShaderParameter("strength", soft < 1 ? soft : !isSelected || active.Contains(id) ? 1f : 0.4f);
        }
    }

    // A ring that closes around the place and goes away.
    private void Close(Answer answer, string text, Vector2 place)
    {
        var color = answer switch { Answer.No => Refused, Answer.Go => Fits, Answer.Fight => Refused, _ => new Color("ffd36b") };
        var at = new Vector3(place.X, 0, place.Y);
        var size = Mathf.Max(1.5f, GetViewport().GetCamera3D().GlobalPosition.DistanceTo(at with { Y = _land.HeightAt(at.X, at.Z) }) * 0.022f);
        var ring = new MeshInstance3D { Mesh = _rings.Mesh, MaterialOverride = _ring, Transform = OnGround(at, size) };
        ring.SetInstanceShaderParameter("tint", color);
        AddChild(ring);
        var tween = ring.CreateTween().SetParallel();
        tween.TweenMethod(Callable.From<float>(part => ring.Transform = OnGround(at, size * part)), 1f, 0.42f, AnswerSeconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenMethod(Callable.From<float>(part => ring.SetInstanceShaderParameter("strength", part)), 1.3f, 0f, AnswerSeconds)
            .SetEase(Tween.EaseType.In);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    // A flat ring that leans as the ground does.
    private Transform3D OnGround(Vector3 place, float radius, float lift = Lift)
    {
        var high = Mathf.Max(_land.WaterAround(place.X, place.Z), Mathf.Max(_land.FloorAt(place.X, place.Z), place.Y));
        var (east, south) = (
            _land.SurfaceAt(place.X + 0.7f, place.Z) - _land.SurfaceAt(place.X - 0.7f, place.Z),
            _land.SurfaceAt(place.X, place.Z + 0.7f) - _land.SurfaceAt(place.X, place.Z - 0.7f));
        var up = new Vector3(-east, 1.4f, -south).Normalized();
        var right = Vector3.Right.Slide(up).Normalized();
        return new(new Basis(right * radius, up, right.Cross(up) * radius), new(place.X, high + lift, place.Z));
    }

    private static ArrayMesh Quad() => Band([new(-1, 0, -1), new(-1, 0, 1)], [new(1, 0, -1), new(1, 0, 1)], [new(-1, -1), new(-1, 1)], [new(1, -1), new(1, 1)]);

    // Around a bridge, the band lies on the water.
    private ArrayMesh Outline(BridgeView bridge)
    {
        var (from, to) = (bridge.World(0, 0), bridge.World(0, bridge.Building.Kind.Depth * 2));
        var ground = new Rect2(from, Vector2.Zero).Expand(to).Grow(bridge.Half - 0.1f);
        var middle = (from + to) / 2;
        var water = _land.WaterAt(middle.X, middle.Y);
        return Outline(ground, Transform3D.Identity, (x, z) => Mathf.Max(_land.HeightAt(x, z), water), Wide);
    }

    // A band around the site of a building, with round corners. It lies on the land.
    private static ArrayMesh Outline(Rect2 site, Transform3D at, Func<float, float, float> height, float wide)
    {
        const float round = 1.1f;
        var ground = site.Grow(0.55f);
        List<Vector2> path = [];
        (Vector2 Corner, float From)[] corners =
        [
            (new(ground.End.X - round, ground.End.Y - round), 0), (new(ground.Position.X + round, ground.End.Y - round), Mathf.Pi / 2),
            (new(ground.Position.X + round, ground.Position.Y + round), Mathf.Pi), (new(ground.End.X - round, ground.Position.Y + round), Mathf.Pi * 1.5f),
        ];
        for (var corner = 0; corner < 4; corner++)
        {
            for (var i = 0; i <= 5; i++)
            {
                path.Add(corners[corner].Corner + (Vector2.FromAngle(corners[corner].From + (Mathf.Pi / 10 * i)) * round));
            }
            var (from, to) = (path[^1], corners[(corner + 1) % 4].Corner + (Vector2.FromAngle(corners[(corner + 1) % 4].From) * round));
            var steps = Mathf.CeilToInt(from.DistanceTo(to) / 0.7f);
            path.AddRange(Enumerable.Range(1, Math.Max(0, steps - 1)).Select(i => from.Lerp(to, (float)i / steps)));
        }
        path.Add(path[0]);
        List<Vector3> inner = [];
        List<Vector3> outer = [];
        for (var i = 0; i < path.Count; i++)
        {
            var along = (path[(i + 1) % (path.Count - 1)] - path[(i + path.Count - 2) % (path.Count - 1)]).Normalized();
            foreach (var (side, into) in ((float, List<Vector3>)[])[(-wide, inner), (wide, outer)])
            {
                var place = at * new Vector3(path[i].X + (along.Y * side), 0, path[i].Y - (along.X * side));
                into.Add(place with { Y = height(place.X, place.Z) + Lift });
            }
        }
        return Band(inner, outer, [.. inner.Select(_ => new Vector2(-1, 0))], [.. outer.Select(_ => new Vector2(1, 0))]);
    }

    private static ArrayMesh Band(List<Vector3> left, List<Vector3> right, List<Vector2> leftUv, List<Vector2> rightUv)
    {
        List<int> faces = [];
        for (var i = 0; i + 1 < left.Count; i++)
        {
            var (a, b, c, d) = (i, i + 1, left.Count + i, left.Count + i + 1);
            faces.AddRange([a, c, b, b, c, d]);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = left.Concat(right).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = leftUv.Concat(rightUv).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = faces.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
