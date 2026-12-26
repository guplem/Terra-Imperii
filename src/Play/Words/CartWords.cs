using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Says what is on a cart, who leads it and where it goes.</summary>
public static class CartWords
{
    public static string Name(World world, Texts texts, int cart) => texts[$"cart.{world.Get<Carrier>(new(cart)).Type}"];

    /// <summary>The key of a text for this carrier: its own one, such as `goes.Park.Donkey`, or the one of all carts.</summary>
    public static string Key(World world, Texts texts, string key, Entity? cart) =>
        cart is { } one && world.TryGet<Carrier>(one, out var carrier) && $"{key}.{carrier.Type}" is var own && texts.Has(own) ? own : key;

    public static string Load(World world, Texts texts, int cart) =>
        world.Get<Carrier>(new(cart)) is { Load: not Good.None } carrier
            ? texts["cart.load", texts[$"units.{carrier.Load}", carrier.Amount]]
            : texts["cart.empty"];

    public static string Doing(World world, Texts texts, int cart)
    {
        var carrier = world.Get<Carrier>(new(cart));
        if (carrier.Leader != 0)
        {
            var name = PersonWords.Name(world, texts, carrier.Leader);

            // The player leads this person and needs no words for the aim.
            return world.Has<Errand>(new(carrier.Leader))
                ? texts["cart.led", name, PersonWords.Doing(world, texts, carrier.Leader)]
                : texts["cart.hand", name];
        }
        var isHome = carrier.Load == Good.None && Rests.IsHome(world, new(cart), carrier);
        return Beasts.IsHungry(world, new(cart)) && carrier.Load == Good.None ? texts[$"cart.hungry.{carrier.Type}"]
            : texts[carrier.Load != Good.None ? "cart.waits" : isHome ? Key(world, texts, "cart.home", new(cart)) : "cart.away"];
    }
}
