using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.Play;
using Terra.Game.World;
using Terra.Play.Details;
using Terra.Play.Time;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>
/// Draws the carts and the animals with their loads. A cart moves in each picture, as the people do. The one of a body that the player
/// leads follows this body and not the rules, which are some steps behind.
/// </summary>
internal sealed partial class CartsView : Node3D
{
    private const float Range = 240;

    private readonly GameClock _clock;
    private readonly LandView _land;
    private readonly PeopleView _people;
    private readonly Paints _paints;
    private readonly CityView _city;
    private readonly Dictionary<CarrierType, CartForm> _forms = Enum.GetValues<CarrierType>().ToDictionary(type => type, CartForm.Of);
    private readonly Dictionary<int, Cart> _carts = [];
    private readonly Appearance _near = new(Range);
    private readonly StrangerFade _strangers;
    private float _shown = 1;

    public CartsView(GameClock clock, LandView land, PeopleView people, CityView city, Paints paints)
    {
        (_clock, _land, _people, _city, _paints) = (clock, land, people, city, paints);
        _strangers = new(clock.Shown);
        var one = CartMesh.Wheel();
        AddChild(new WarmUp(
            new MeshInstance3D { Mesh = one, MaterialOverride = paints.Solid }, new MeshInstance3D { Mesh = one, MaterialOverride = paints.Fading }));
    }

    public CartsView()
        : this(null!, null!, null!, null!, null!)
    {
    }

    /// <summary>The carts that the player can choose now, for the pointer and the marks.</summary>
    public IEnumerable<(int Id, Transform3D Place)> Places => _carts.Where(item => item.Value.Shown >= 1).Select(item => (item.Key, item.Value.Place));

    /// <summary>The first stable of a city must not stop the picture, so the animals come with the game.</summary>
    public override void _Ready()
    {
        foreach (var type in Enum.GetValues<CarrierType>().Where(type => CarrierKinds.Of(type).Puller == Puller.Animal))
        {
            _ = Animals.AnimalModel.Of(Team.NameOf(type));
        }
    }

    /// <summary>Call it after the people have their places.</summary>
    /// <param name="delta">The time of the picture.</param>
    /// <param name="speed">How fast the time of the game goes, or 0 in a pause.</param>
    public void Show(float delta, int speed)
    {
        var world = _clock.Shown;
        Fade(delta);
        foreach (var (entity, carrier) in world.All<Carrier>())
        {
            if (!_carts.TryGetValue(entity.Id, out var cart))
            {
                _carts[entity.Id] = cart = new Cart(_forms[carrier.Type], carrier.Type);
                AddChild(cart.Node);
                if (carrier.Kind.Puller == Puller.Animal)
                {
                    AddChild(cart.Team = new Team(_land, carrier.Type, _paints, entity.Id, FloorOf(entity)));
                }
                Paint(cart);
            }
            var (wheels, poles) = PlaceOf(entity, carrier);
            var before = cart.Shown;
            cart.Shown = _strangers.Of(world, entity, before, delta * speed);
            var ahead = CartPose.Front(wheels, poles, carrier.Kind, carrier.Kind.Yoke > 0 ? carrier.Kind.Yoke / 1000f : 1);
            var place = CartPose.On(wheels, carrier.Kind.Side == 0 ? poles : ahead, _land.BelowWheels(wheels), cart.Form.Track);
            if (cart.Team is { } team)
            {
                Vector3? hand = carrier.Leader == 0 || !_people.HasRope(carrier.Leader) ? null : HandOf(carrier.Leader, poles, place.Basis.Z);
                team.Show(SceneOf(entity, carrier, wheels, ahead, hand), delta * speed, Mathf.Min(_shown, cart.Shown));
                place = carrier.Kind.Yoke > 0 ? place : team.Saddle;
            }
            cart.Move(place);
            var onTheWay = Porter.OnTheWay(world, entity, world.Now - 1 + _clock.Blend);
            if (cart.Load(onTheWay == 0 ? carrier : carrier.With(carrier.Load, -onTheWay), entity.Id, Culture.OfThing(world, entity)) || cart.Shown != before)
            {
                Paint(cart);
            }
        }
        _strangers.EndPicture();
        foreach (var gone in _carts.Keys.Where(id => !world.Has<Carrier>(new(id))).ToArray())
        {
            _carts[gone].Node.QueueFree();
            _carts[gone].Team?.QueueFree();
            _carts.Remove(gone);
        }
    }

    // In a stable, the feet stand on its floor.
    private Func<float, float, float> FloorOf(Entity entity) => (x, z) =>
    {
        var land = _land.FloorAt(x, z);
        return _clock.Shown.TryGet<Carrier>(entity, out var carrier) && _clock.Shown.TryGet<Building>(new(carrier.Home), out var home)
            && home.Holds(new((int)(x * 1000), (int)(z * 1000))) && _city.Views.GetValueOrDefault(carrier.Home) is { } view ? Mathf.Max(land, view.Position.Y) : land;
    };

    private TeamScene SceneOf(Entity entity, Carrier carrier, Vector2 wheels, Vector2 ahead, Vector3? hand)
    {
        var world = _clock.Shown;
        var (at, way) = (carrier.Kind.Yoke > 0 ? ahead : wheels, ahead - wheels);
        var away = world.TryGet<Beast>(entity, out var beast) ? beast.Away : 0;
        var before = _clock.Before.TryGet<Beast>(entity, out var old) ? old.Away : away;
        if (away == 0 && before == 0)
        {
            return new(at, way, way, hand, false, false, false);
        }
        var (now, look) = Beasts.Place(world, entity);
        var then = _clock.Before.Has<Carrier>(entity) ? Beasts.Place(_clock.Before, entity).At : now;
        return new(Metres(then).Lerp(Metres(now), _clock.Blend), way, Metres(look) - Metres(now), hand, true, Beasts.IsInStall(world, entity), Clock.IsNight(world.Now));
    }

    // The right hand of somebody with a rope: `ROPE` in `art/people/moves/daily.py` has the same place.
    private Vector3 HandOf(int leader, Vector2 at, Vector3 way)
    {
        var forward = new Vector3(way.X, 0, way.Z).Normalized();
        var left = Vector3.Up.Cross(forward);
        var size = _people.HeightOf(leader) / People.Person.ModelHeight;
        return new Vector3(at.X, _land.FloorAt(at.X, at.Y), at.Y) + (((left * -0.36f) + (forward * 0.14f) + (Vector3.Up * 0.98f)) * size);
    }

    private (Vector2 Wheels, Vector2 Poles) PlaceOf(Entity entity, Carrier carrier)
    {
        if (_people.Led is { Wheels: { } own } led && led.Person == carrier.Leader)
        {
            return (own, led.Place);
        }
        var (wheels, poles) = (Metres(_clock.Shown.Get<Position>(entity)), Metres(carrier.Poles));
        return _clock.Before.TryGet<Carrier>(entity, out var before)
            ? (Metres(_clock.Before.Get<Position>(entity)).Lerp(wheels, _clock.Blend), Metres(before.Poles).Lerp(poles, _clock.Blend))
            : (wheels, poles);
    }

    private void Fade(float delta)
    {
        if (GetViewport()?.GetCamera3D() is not { } camera)
        {
            return;
        }
        var eye = camera.GlobalPosition;
        var shown = _near.Follow(eye.Y - _land.HeightAt(eye.X, eye.Z), delta);
        if (shown == _shown)
        {
            return;
        }
        _shown = shown;
        Visible = shown > 0;
        foreach (var cart in _carts.Values)
        {
            Paint(cart);
        }
    }

    private void Paint(Cart cart)
    {
        var shown = Mathf.Min(_shown, cart.Shown);
        cart.Node.Visible = shown > 0;
        foreach (var part in cart.Node.GetChildren().OfType<GeometryInstance3D>())
        {
            part.MaterialOverride = shown < 1 ? _paints.Fading : _paints.Solid;
            part.SetInstanceShaderParameter("shown", shown);
        }
    }

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed class Cart
    {
        private readonly MeshInstance3D[] _wheels;
        private readonly MultiMeshInstance3D _goods = new();
        private readonly float[] _turns = new float[2];
        private (Good, int) _load;
        private bool _isPlaced;

        public Cart(CartForm form, CarrierType type)
        {
            Form = form;
            Node.Name = $"{type}";
            Node.AddChild(new MeshInstance3D { Mesh = form.Body });
            _wheels = form.Wheel is { } wheel ? [new() { Mesh = wheel }, new() { Mesh = wheel }] : [];
            foreach (var one in _wheels)
            {
                Node.AddChild(one);
            }
            Node.AddChild(_goods);
        }

        public CartForm Form { get; }

        /// <summary>Its animals, or null when people pull it.</summary>
        public Team? Team { get; set; }

        public Node3D Node { get; } = new();

        public Transform3D Place { get; private set; }

        /// <summary>How much the city sees of it, from 0 to 1.</summary>
        public float Shown { get; set; }

        public void Move(Transform3D place)
        {
            for (var i = 0; i < _wheels.Length; i++)
            {
                var side = i == 0 ? 1 : -1;
                _turns[i] = _isPlaced ? Mathf.PosMod(_turns[i] + (CartPose.Rolled(Place, place, side, Form.Track) / Form.Radius), Mathf.Tau) : 0;
                _wheels[i].Transform = new(new Basis(Vector3.Right, _turns[i]), new(side * Form.Track, Form.Radius, 0));
            }
            (_isPlaced, Place, Node.Transform) = (true, place, place);
        }

        /// <summary>It is true when the load is another one than in the last picture.</summary>
        public bool Load(Carrier carrier, int seed, Civilization people)
        {
            if (_load == (carrier.Load, carrier.Amount))
            {
                return false;
            }
            _load = (carrier.Load, carrier.Amount);
            if (carrier.Load == Good.None)
            {
                _goods.Multimesh = null;
                return true;
            }
            var look = GoodLooks.Of(carrier.Load, people);
            var places = CartLoad.Places(look, carrier.Amount, seed, carrier.Kind.Capacity(carrier.Load), Form.Beds);
            var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = look.Mesh, InstanceCount = places.Length };
            for (var i = 0; i < places.Length; i++)
            {
                many.SetInstanceTransform(i, places[i]);
            }
            _goods.Multimesh = many;
            return true;
        }
    }
}
