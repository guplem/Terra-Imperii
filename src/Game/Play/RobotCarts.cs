using Godot;
using Terra.Play.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Position = Terra.Sim.Core.Position;

namespace Terra.Game.Play;

// The carts for the robot: `cart` is the place of the poles, `wheels` the one of the bed, `on-cart:Stone:4` asks for its load, and `pulls` for the player.
internal sealed partial class Robot
{
    private (Entity Entity, Carrier Component) FirstCart => play.World.Ours<Carrier>()[0];

    private Entity CartOf(string type) => play.World.Ours<Carrier>().First(item => item.Component.Type == Enum.Parse<CarrierType>(type)).Entity;

    // `cart` or `wheels` is the first hand cart. `wheels:OxCart` is another carrier, and `team:OxCart` its animals.
    private Vector2 CartPlace(string[] parts)
    {
        var world = play.World;
        var cart = parts.Length > 1 ? CartOf(parts[1]) : FirstCart.Entity;
        var at = parts[0] switch
        {
            "wheels" => world.Get<Position>(cart),
            "team" => Beasts.Place(world, cart).At,
            _ => world.Get<Carrier>(cart).Poles,
        };
        return new(at.X / 1000f, at.Z / 1000f);
    }

    private bool? IsCart(string[] parts, int number) => parts[0] switch
    {
        "on-cart" => FirstCart.Component.Holds(Enum.Parse<Good>(parts[1])) is var held && (number == 0 ? held == 0 : held >= number),
        "pulls" => direct.Person != 0 && FirstCart.Component.Leader == direct.Person == (number != 0),
        "cart-led" => FirstCart.Component.Leader != 0 == (number != 0),
        "leads" => play.World.Get<Carrier>(CartOf(parts[1])).Leader != 0 == (number != 0),
        "loaded" => play.World.Get<Carrier>(CartOf(parts[1])).Amount is var amount && (number == 0 ? amount == 0 : amount >= number),
        "in-stall" => Beasts.IsInStall(play.World, CartOf(parts[1])) == (number != 0),
        _ => null,
    };
}
