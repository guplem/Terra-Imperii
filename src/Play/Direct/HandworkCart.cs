using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Play.Direct;

// The work with a cart: load it, take its poles, pull it to a place, unload it there and let it go.
public sealed partial class Handwork
{
    private Entity? _led;

    private IEnumerable<Entity> FreeCarts =>
        world.Ours<Carrier>().Where(item => item.Component.Leader == 0).Select(item => item.Entity);

    private bool IsAtPoles(Entity thing) =>
        world.TryGet<Carrier>(thing, out var carrier) && Reach.Near(_at, carrier.Poles, Reach.Arm);

    // A cart that nobody leads.
    private void See(Entity cart, Carrier carrier)
    {
        var (load, amount) = (Hands.Load, Hands.Amount);
        if (load != Good.None)
        {
            var fits = Math.Min(amount, carrier.Room(load));
            Offer(Act.Put(cart, load, All), texts[CartWords.Key(world, texts, "hand.load", cart), Units(load, fits)], fits > 0 ? null : CartFull(cart));
            return;
        }
        Offer(Act.TakePoles(cart), texts[CartWords.Key(world, texts, "hand.poles", cart)], IsAtPoles(cart) ? null : texts[CartWords.Key(world, texts, "hand.to-poles", cart)]);
        if (carrier.Load != Good.None && Reach.At(world, _at, cart))
        {
            Take(cart, carrier.Load);
        }
    }

    // Both hands are on the poles, so goods only go between the cart and the thing in front.
    private void Move(Entity cart, Entity thing)
    {
        if (world.TryGet<Pile>(thing, out var pile))
        {
            Take(thing, pile.Good);
        }
        else if (world.TryGet<Building>(thing, out var building) && world.Has<Stock>(thing))
        {
            var carrier = world.Get<Carrier>(cart);
            if (carrier.Load != Good.None)
            {
                Put(thing, building, carrier.Load, Math.Min(carrier.Amount, GoodKinds.Of(carrier.Load).MostInLoad));
            }
            foreach (var good in Goods(thing).Where(good => carrier.Load == Good.None || good == carrier.Load))
            {
                Take(thing, good);
            }
        }
    }

    private string CartFull(Entity cart) =>
        world.Get<Carrier>(cart) is var carrier ? texts[CartWords.Key(world, texts, "hand.cart-full", cart), Units(carrier.Load, carrier.Amount)] : "";

    private string Units(Good good, int amount) => texts[$"units.{good}", amount];

    private static int Percent(int permille) => permille / 10;
}
