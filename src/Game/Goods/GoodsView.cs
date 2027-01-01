using Godot;
using Terra.Game.Buildings;
using Terra.Game.Lamps;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Cities;
using Terra.Play.Details;
using Terra.Play.Goods;
using Terra.Play.Time;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Goods;

/// <summary>Draws all goods on the ground and in the buildings. One draw call for each look of a good.</summary>
internal sealed partial class GoodsView : Node3D
{
    private const float Range = 240;
    private const int Values = 12;

    private readonly SimWorld _world;
    private readonly LandView _land;
    private readonly CityView _city;
    private readonly Dictionary<(GoodLook Look, bool IsTheirs), MultiMesh> _many = [];
    private readonly Dictionary<(GoodLook Look, bool IsTheirs), List<float>> _values = [];
    private readonly List<(Transform3D ToStack, Aabb Room)> _stacks = [];
    private readonly MultiMesh _manyPosts = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Stacks.OnePost() };
    private readonly List<float> _posts = [];

    // What lies on each site, so that it can go away softly when the building is ready.
    private Dictionary<int, List<(Mesh Mesh, float[] Places)>> _sites = [];
    private readonly Paints _paints;
    private readonly bool _isVeiled;
    private readonly StackFlags _flags;
    private readonly PotSteam _steam;
    private readonly Appearance _near = new(Range);
    private float _shown = 1;
    private (long, long, long, int) _seen = (-1, -1, -1, -1);
    private (long Work, long Stock) _counted = (-1, -1);
    private int _onSites;
    private HashSet<int> _pots = [];

    public GoodsView(SimWorld world, LandView land, CityView city, Paints paints)
    {
        (_world, _land, _city, _paints) = (world, land, city, paints);
        // With fog, the goods of others go away softly where nobody looks. Only they have that dearer paint.
        _isVeiled = !Vision.Of(world).IsAbsolute;
        var looks = GoodKinds.All.SelectMany(good => Enum.GetValues<Civilization>().Select(people => GoodLooks.Of(good, people))).Distinct().ToList();
        foreach (var isTheirs in _isVeiled ? (bool[])[false, true] : [false])
        {
            foreach (var look in looks)
            {
                _values[(look, isTheirs)] = [];
                _many[(look, isTheirs)] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = look.Mesh };
                AddChild(new MultiMeshInstance3D { Multimesh = _many[(look, isTheirs)], MaterialOverride = isTheirs ? paints.Theirs : paints.Solid, Layers = 1 | RoomLights.Layer });
            }
        }
        AddChild(new MultiMeshInstance3D { Multimesh = _manyPosts, MaterialOverride = paints.Solid, Layers = 1 | RoomLights.Layer });
        var one = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = GoodLooks.Wood.Mesh, InstanceCount = 1 };
        AddChild(_flags = new StackFlags(world, city, paints));
        AddChild(_steam = new PotSteam(world, city));
        AddChild(new WarmUp(
            new MeshInstance3D { Mesh = one.Mesh, MaterialOverride = paints.Fading },
            new MeshInstance3D { Mesh = one.Mesh, MaterialOverride = paints.Fire },
            new MultiMeshInstance3D { Multimesh = one, MaterialOverride = paints.Fading }));
    }

    public void Follow()
    {
        _flags.Follow();
        var now = (_world.Revision<Pile>(), _world.Revision<Stock>(), _world.Revision<Building>(), OnSites() + (_land.Raised.Changes * 100000) + (int)((_world.Revision<Prey>() + _world.Revision<FlyingSpear>()) * 7919));
        var pots = HomeFires.Pots(_world);
        _steam.Follow(pots);
        if (now == _seen && pots.SetEquals(_pots))
        {
            return;
        }
        _pots = pots;
        _seen = now;
        foreach (var values in _values.Values)
        {
            values.Clear();
        }
        _posts.Clear();
        _stacks.Clear();
        var before = _sites;
        _sites = [];
        foreach (var (entity, pile) in _world.All<Pile>())
        {
            if (_world.Has<Prey>(entity) || _world.Has<FlyingSpear>(entity))
            {
                // The animal lies there, and the spear has its own way: see `WildPack` and `SpearsView`.
                continue;
            }
            var look = GoodLooks.Of(pile.Good, Culture.OfThing(_world, entity));
            _world.TryGet<Laid>(entity, out var laid);
            var isTheirs = _isVeiled && _world.IsForeign(entity.Id);
            foreach (var place in LoosePiles.Units(look, pile.Amount, _world.Get<Position>(entity), laid, _land.HeapAt))
            {
                Add(_values[(look, isTheirs)], place);
            }
        }
        foreach (var (entity, stock) in _world.All<Stock>())
        {
            var bridge = _city.Bridges.GetValueOrDefault(entity.Id);
            if (_city.Views.TryGetValue(entity.Id, out var view) || bridge is not null)
            {
                var isSite = _world.Has<Site>(entity);
                var isTheirs = _isVeiled && _world.IsForeign(entity.Id);
                var builders = _world.Get<Building>(entity).Builders;
                foreach (var good in GoodKinds.All)
                {
                    var held = isSite ? Construction.Left(_world, entity, good) : good == Good.Stew && (pots.Contains(entity.Id) || stock.Held[good] > 0) ? StockPlaces.Pot : stock.Held[good];
                    if (held <= 0)
                    {
                        continue;
                    }
                    var look = GoodLooks.Of(good, builders);
                    var (first, firstPost) = (_values[(look, isTheirs)].Count, _posts.Count);
                    var beside = StockPlaces.OfBridge(builders, good);
                    foreach (var (shelf, amount) in view is null ? [(beside, Math.Min(held, beside.Most(look)))] : view.Model.Stock.Filled(good, isSite, held, look))
                    {
                        var place = view is null ? bridge!.Store * shelf.Place : view.Transform * (isSite ? view.SitePlace(good) : shelf.Place);
                        if (shelf.OnGround)
                        {
                            Remember(look, amount, entity.Id, place, shelf.Form);
                        }
                        Put(look, amount, entity.Id, place, shelf.Form, shelf.OnGround, isTheirs);
                    }
                    if (isSite)
                    {
                        _sites.TryAdd(entity.Id, []);
                        _sites[entity.Id].Add((_many[(look, isTheirs)].Mesh, [.. _values[(look, isTheirs)].Skip(first)]));
                        _sites[entity.Id].Add((_manyPosts.Mesh, [.. _posts.Skip(firstPost)]));
                    }
                }
            }
        }
        ShowStalls();
        foreach (var (mesh, places) in before.Where(site => !_world.Has<Site>(new(site.Key)) && _world.Has<Building>(new(site.Key))).SelectMany(site => site.Value).Where(item => item.Places.Length > 0))
        {
            AddChild(new UsedGoods(mesh, places, Values, _paints));
        }
        foreach (var (look, values) in _values)
        {
            Show(_many[look], values);
        }
        Show(_manyPosts, _posts);
    }

    // The work changes at each tick, but a pile only when the work used one more of its goods.
    private int OnSites()
    {
        var now = (_world.Revision<WorkDone>(), _world.Revision<Stock>());
        if (now != _counted)
        {
            _counted = now;
            _onSites = _world.All<Site>().Where(item => _world.Has<Stock>(item.Entity))
                .Sum(item => GoodKinds.All.Sum(good => Construction.Left(_world, item.Entity, good)));
        }
        return _onSites;
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var eye = camera.GlobalPosition;
        var shown = _near.Follow(eye.Y - _land.HeightAt(eye.X, eye.Z), (float)delta);
        if (shown == _shown)
        {
            return;
        }
        _shown = shown;
        Visible = shown > 0;
        _flags.Show(shown);
        foreach (var part in GetChildren().OfType<MultiMeshInstance3D>().Where(part => part is not (UsedGoods or PotSteam)))
        {
            part.MaterialOverride = part.MaterialOverride == _paints.Theirs ? _paints.Theirs : shown < 1 ? _paints.Fading : _paints.Solid;
            part.SetInstanceShaderParameter("shown", shown);
        }
    }

    /// <summary>
    /// The goods around a place, each as a box over flat ground. Nothing stops a body that walks into a stack, so the one
    /// around the place does not count: else a camera behind the body would end in the head.
    /// </summary>
    /// <param name="place">In metres. Y is the height over the ground.</param>
    /// <param name="reach">How far to look, in metres.</param>
    public IEnumerable<(Transform3D ToStack, Aabb Room)> Near(Vector3 place, float reach) =>
        _stacks.Where(stack => stack.Room.Grow(reach).HasPoint(stack.ToStack * place) && !stack.Room.HasPoint(stack.ToStack * (place with { Y = 0.1f })));

    // A market has no store. It shows a little of what its city has, and an empty table says that there is none.
    private void ShowStalls()
    {
        foreach (var (entity, building) in _world.All<Building>())
        {
            if (building.Role != Role.Market || !_city.Views.TryGetValue(entity.Id, out var view) || !view.IsReady)
            {
                continue;
            }
            var all = CityGoods.Of(_world, Ownership.Of(_world, entity));
            foreach (var good in StockPlaces.OnStalls.Where(good => all[good] > 0 && view.Model.Stock.Has(good)))
            {
                var look = GoodLooks.Of(good, building.Builders);
                var shelf = view.Model.Stock.Of(good, false);
                Put(look, Math.Min(all[good], shelf.Most(look)), entity.Id, view.Transform * shelf.Place, shelf.Form, false, _isVeiled && view.IsForeign);
            }
        }
    }

    private void Remember(GoodLook look, int amount, int seed, Transform3D at, Form form)
    {
        // The size of the largest unit, and a little air for the edge of the picture. The place of a unit is its foot.
        var size = look.Heap == Heap.Logs ? new Vector3(2.4f, 0.5f, 0.8f) : new Vector3(1.3f, 0.7f, 1.3f);
        var foot = new Vector3(size.X / 2, 0, size.Z / 2);
        var units = Stacks.Of(look, amount, seed, form).Select(unit => new Aabb((unit.Place.Origin with { Y = Mathf.Max(0, unit.Place.Origin.Y - 0.2f) }) - foot, size)).ToArray();
        if (units.Length > 0)
        {
            _stacks.Add(((at with { Origin = at.Origin with { Y = 0 } }).AffineInverse(), units.Aggregate((one, other) => one.Merge(other))));
        }
    }

    private void Put(GoodLook look, int amount, int seed, Transform3D at, Form form, bool onGround, bool isTheirs)
    {
        var (half, known) = (Stacks.Half(look, form), new Dictionary<int, Transform3D>());
        Transform3D Under(int block) =>
            !onGround ? at
            : known.TryGetValue(block, out var foot) ? foot
            : known[block] = Footing.Under(at, Stacks.Middle(look, form, block), half, Below);
        float Below(float x, float z) => Mathf.Max(_land.HeightAt(x, z), _land.FloorAt(x, z) - Footing.Skin);
        foreach (var unit in Stacks.Of(look, amount, seed, form))
        {
            Add(_values[(look, isTheirs)], Under(unit.Block) * unit.Place);
        }
        if (look.Heap == Heap.Logs)
        {
            foreach (var (post, block) in Stacks.Posts(amount, form))
            {
                Add(_posts, Under(block) * new Transform3D(Basis.FromScale(new(1, post.Y, 1)), post with { Y = 0 }));
            }
        }
    }

    private static void Add(List<float> values, Transform3D place)
    {
        var (basis, origin) = (place.Basis, place.Origin);
        values.AddRange(
        [
            basis.X.X, basis.Y.X, basis.Z.X, origin.X,
            basis.X.Y, basis.Y.Y, basis.Z.Y, origin.Y,
            basis.X.Z, basis.Y.Z, basis.Z.Z, origin.Z,
        ]);
    }

    private static void Show(MultiMesh many, List<float> values)
    {
        many.InstanceCount = values.Count / Values;
        if (values.Count > 0)
        {
            many.Buffer = values.ToArray();
        }
    }
}
