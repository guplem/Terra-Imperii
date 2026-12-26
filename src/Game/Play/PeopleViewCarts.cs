using Godot;
using Terra.Game.People;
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

    private void FindCarts()
    {
        _carts.Clear();
        foreach (var (entity, carrier) in clock.Shown.All<Carrier>())
        {
            if (carrier.Leader != 0)
            {
                _carts[carrier.Leader] = Led is { Wheels: { } wheels } led && led.Person == carrier.Leader
                    ? led.Place - wheels
                    : Metres(carrier.Poles) - Metres(clock.Shown.Get<Position>(entity));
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
