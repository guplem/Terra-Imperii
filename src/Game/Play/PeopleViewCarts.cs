using Godot;
using Terra.Game.People;
using Terra.Game.Transport;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Game.Play;

// Who pulls a cart, where it stands behind them, and what the hands carry.
internal sealed partial class PeopleView
{
    // For each leader, the way of the cart: from the wheels to the poles.
    private readonly Dictionary<int, Vector2> _carts = [];

    // The carriers with animals that have a leader. Who loads one has no rope in the hand.
    private readonly Dictionary<int, Entity> _teams = [];

    /// <summary>The time of the picture, in ticks.</summary>
    private float Moment => clock.Shown.Now - 1 + clock.Blend;

    /// <summary>The leader has the rope in the hand, and does not carry a load to the cart.</summary>
    public bool HasRope(int leader) => !_bodies.TryGetValue(leader, out var body) || body.Motion is Move.Lead or Move.HoldRope;

    // The way of a load between the heap and the bed.
    private static Move Carry(ShownBody body, Porter porter, float seconds, ref Vector2? face, ref float pace)
    {
        var way = porter.Goal - body.Shift;
        if (way.Length() < 0.05f)
        {
            return porter.Motion;
        }
        body.Shift = body.Shift.MoveToward(porter.Goal, porter.Speed * seconds);
        (face, pace) = (way, porter.Speed);
        return Move.Walk;
    }

    // The ground of each carrier with its animals: a line from its back to its front, and how far others stay away from it.
    private readonly List<(Vector2 Back, Vector2 Front, float Air)> _grounds = [];

    // The rules let everybody walk through a cart. On the screen, people make room for it.
    private Vector2 BesideCarts(int person, Vector2 at)
    {
        foreach (var (back, front, air) in _grounds)
        {
            if (Mathf.Abs(at.X - back.X) > 8 || Mathf.Abs(at.Y - back.Y) > 8)
            {
                continue;
            }
            var from = at - Geometry2D.GetClosestPointToSegment(at, back, front);
            var far = from.Length();
            if (far < air)
            {
                var side = far > 0.05f ? from / far : (front - back).Normalized().Orthogonal() * (person % 2 == 0 ? 1 : -1);
                return side * (air - far);
            }
        }
        return Vector2.Zero;
    }

    private void Measure(Entity entity, Carrier carrier)
    {
        var (wheels, leader) = (Metres(clock.Shown.Get<Position>(entity)), Metres(carrier.Poles));
        var (back, front, air) = carrier.Type switch
        {
            CarrierType.OxCart => (-1.2f, clock.Shown.TryGet<Beast>(entity, out var beast) && beast.Away > 0 ? 1.2f : 3.9f, 1.5f),
            CarrierType.Donkey => (-0.7f, 1.0f, 1.05f),
            _ => (-0.8f, 0.8f, 1.15f),
        };
        if (carrier.Type != CarrierType.Donkey || !Beasts.IsInStall(clock.Shown, entity))
        {
            _grounds.Add((CartPose.Front(wheels, leader, carrier.Kind, back), CartPose.Front(wheels, leader, carrier.Kind, front), air));
        }
    }

    private void FindCarts()
    {
        _carts.Clear();
        _teams.Clear();
        _grounds.Clear();
        foreach (var (entity, carrier) in clock.Shown.All<Carrier>())
        {
            Measure(entity, carrier);
            if (carrier.Leader != 0)
            {
                var (from, to) = Led is { Wheels: { } wheels } led && led.Person == carrier.Leader
                    ? (wheels, led.Place)
                    : (Metres(clock.Shown.Get<Position>(entity)), Metres(carrier.Poles));
                _carts[carrier.Leader] = CartPose.Front(from, to, carrier.Kind, 1) - from;
                if (carrier.Kind.Puller == Puller.Animal)
                {
                    _teams[carrier.Leader] = entity;
                }
            }
        }
    }

    // A drink has no jar, and the bread of a meal is in the right hand. A log goes from the arms into the fire. Who loads
    // a cart has nothing in the hands by the rules, but the picture shows the good on its way.
    private Load LoadOf(Entity person, Act? act, Move motion, bool pulls) => act switch
    {
        { Deed: Deed.Eat or Deed.Drink } => Load.None,
        { Deed: Deed.Kindle } => Load.Log,

        // The keeper of a home has the basket on both ways.
        _ when BasketOf(person) is { } basket => basket,

        // The basket is there from the first berry.
        { Deed: Deed.Gather } when clock.Shown.TryGet<Wild>(new(act.Target), out var wild) => Motions.LoadOf(wild.Kind.Good, Culture.OfThing(clock.Shown, person)),
        _ => Motions.LoadOf(
            act != null && (motion == Move.Take || (pulls && motion == Move.Put)) ? act.Good : clock.Shown.Get<Hands>(person).Load,
            Culture.OfThing(clock.Shown, person)),
    };

    // Null for who fetches nothing for the home. One kind of good looks as in the arms of each other person.
    private Load? BasketOf(Entity person)
    {
        var goods = Basket.Of(clock.Shown, person);
        if (goods.Total == 0)
        {
            return clock.Shown.TryGet<Errand>(person, out var errand) && errand is { Kind: ErrandKind.Fetch, From: not 0 } ? Load.EmptyBasket : null;
        }
        var kinds = GoodKinds.All.Where(good => goods[good] > 0).ToArray();
        return kinds.Length == 1 ? Motions.LoadOf(kinds[0], Culture.OfThing(clock.Shown, person))
            : goods[Good.Wood] > 0 ? Load.HomeWood
            : kinds.Any(good => GoodKinds.Of(good).Home == HomeUse.WorseTimes) ? Load.HomeGrain : Load.HomeFood;
    }
}
