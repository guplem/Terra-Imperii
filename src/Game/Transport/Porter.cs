using Godot;
using Terra.Game.People;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Transport;

/// <summary>
/// The leader of an animal carries each load between the place of the goods and the bed. By the rules this person stands
/// still beside the head of the animal, so the picture makes the way.
/// </summary>
/// <param name="Goal">Where the person goes now, in metres from the place of the rules.</param>
/// <param name="Motion">What the arms do there.</param>
/// <param name="Beat">How much of that is done, from 0 to 1.</param>
/// <param name="Has">There is a load in the arms.</param>
/// <param name="Speed">The metres in a second that the way needs.</param>
internal readonly record struct Porter(Vector2 Goal, Move Motion, float Beat, bool Has, float Speed)
{
    // The parts of the time: go there with free hands, take it, bring it, put it down.
    private const float There = 0.38f;
    private const float Taken = 0.5f;
    private const float Back = 0.88f;

    // Between the body and the side of the bed.
    private const float Arm = 0.42f;

    /// <summary>Null for a person who loads nothing, or whose hand cart is beside the arms.</summary>
    /// <param name="world">The world of the picture.</param>
    /// <param name="person">The leader.</param>
    /// <param name="cart">The carrier.</param>
    /// <param name="moment">The time of the picture, in ticks.</param>
    public static Porter? Of(SimWorld world, Entity person, Entity cart, float moment)
    {
        if (!world.TryGet<Carrier>(cart, out var carrier) || carrier.Kind.Carry == 0 || !world.TryGet<Doing>(person, out var doing)
            || doing.Act.Deed is not (Deed.Take or Deed.Put) || doing.Until - doing.Since <= carrier.Kind.Carry)
        {
            return null;
        }
        var (wheels, leader) = (Metres(world.Get<Position>(cart)), Metres(carrier.Poles));
        var way = (CartPose.Front(wheels, leader, carrier.Kind, 1) - wheels).Normalized();
        var left = new Vector2(way.Y, -way.X);
        left *= Mathf.Sign(left.Dot(leader - wheels));
        var bed = wheels + (left * (CartForm.HalfOf(carrier.Type) + Arm)) - leader;
        var (from, to) = doing.Act.Deed == Deed.Take ? (Vector2.Zero, bed) : (bed, Vector2.Zero);
        var part = Mathf.Clamp((moment - doing.Since) / (doing.Until - doing.Since), 0, 1);
        var speed = bed.Length() / ((doing.Until - doing.Since) * (There - 0.04f) / SimWorld.TicksPerSecond);
        return part switch
        {
            < There => new(from, Move.Idle, 0, false, speed),
            < Taken => new(from, Move.Take, (part - There) / (Taken - There), true, speed),
            < Back => new(to, Move.Idle, 0, true, speed),
            _ => new(to, Move.Put, (part - Back) / (1 - Back), true, speed),
        };
    }

    /// <summary>The units that are in the arms now and by the rules still on the carrier.</summary>
    public static int OnTheWay(SimWorld world, Entity cart, float moment) =>
        world.TryGet<Carrier>(cart, out var carrier) && carrier.Leader != 0 && Of(world, new(carrier.Leader), cart, moment) is { Has: true }
        && world.Get<Doing>(new(carrier.Leader)).Act.Deed == Deed.Put ? Math.Min(carrier.Amount, GoodKinds.Of(carrier.Load).MostInLoad) : 0;

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
