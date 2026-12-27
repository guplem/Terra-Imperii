using Godot;
using Terra.Game.People;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>The throw of a hunter. The spear leaves the hand when the action of the rules is over, and the arm swings on.</summary>
internal sealed partial class PeopleView
{
    /// <summary>The ticks of the whole movement. The first <see cref="HuntRules.ThrowTicks"/> of them are the action.</summary>
    private const float ThrowTicks = 17;

    /// <summary>The part of the movement that is done, and the place of the target, or null for who does not throw.</summary>
    private static (float Progress, Vector2 At)? ThrowOf(SimWorld world, float blend, Entity person, Doing? doing)
    {
        if (doing is { Act.Deed: Deed.Throw, Until: > 0 } && world.TryGet<WildHerd>(new(doing.Act.Target), out var herd))
        {
            var animal = doing.Act.Amount > 0 && Herds.Has(herd, doing.Act.Amount - 1) ? doing.Act.Amount - 1 : Herds.Nearest(herd, doing.Act.Place ?? world.Get<Position>(person), world.Now);
            var done = (world.Now + blend - doing.Since) / (doing.Until - doing.Since);
            return (Mathf.Clamp(done, 0, 1) * HuntRules.ThrowTicks / ThrowTicks, Metres(animal < 0 ? Herds.At(herd, world.Now) : Herds.Spot(herd, animal, world.Now)));
        }
        foreach (var (pile, spear) in world.All<FlyingSpear>())
        {
            var after = world.Now + blend - spear.Since;
            if (spear.By == person.Id && after >= 0 && after < ThrowTicks - HuntRules.ThrowTicks)
            {
                return ((HuntRules.ThrowTicks + after) / ThrowTicks, Metres(world.Get<Position>(pile)));
            }
        }
        foreach (var (stone, thrown) in world.All<FlyingStone>())
        {
            var after = world.Now + blend - thrown.Since;
            if (thrown.By == person.Id && after >= 0 && after < ThrowTicks - HuntRules.ThrowTicks)
            {
                return ((HuntRules.ThrowTicks + after) / ThrowTicks, Metres(world.Get<Position>(stone)));
            }
        }
        return null;
    }

    /// <summary>Who hunts carries the animal itself, and not a basket with its meat.</summary>
    private static Load GameOf(SimWorld world, Entity person, Load load) =>
        load == Load.MeatBasket && world.TryGet<Carries>(person, out var game) ? HerdKinds.Of(game.Type).Wild!.IsSmall ? Load.Rabbits : Load.Deer : load;
}
