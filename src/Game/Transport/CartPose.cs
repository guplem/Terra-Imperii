using Godot;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>Where a cart stands on the land. The front is +Z, and zero is on the ground between the two wheels.</summary>
internal static class CartPose
{
    /// <summary>From the middle of the cart to the middle of a wheel, in metres.</summary>
    public const float Track = 0.63f;

    /// <summary>
    /// Both wheels touch the ground, also where it leans to the side. The poles are as high over the ground of the leader as
    /// over flat ground, so the hands hold them on a slope too.
    /// </summary>
    /// <param name="wheels">The middle between the wheels, in metres. Y is south.</param>
    /// <param name="poles">The place of the leader.</param>
    /// <param name="height">The height of the land at a place.</param>
    /// <param name="track">From the middle to a wheel.</param>
    public static Transform3D On(Vector2 wheels, Vector2 poles, Func<float, float, float> height, float track = Track)
    {
        var front = poles - wheels;
        var way = front.LengthSquared() > 1e-6f ? front.Normalized() : Vector2.Down;

        // The left side of somebody who looks to the front.
        var side = new Vector2(way.Y, -way.X) * track;
        var (left, right) = (height(wheels.X + side.X, wheels.Y + side.Y), height(wheels.X - side.X, wheels.Y - side.Y));
        var middle = new Vector3(wheels.X, (left + right) / 2, wheels.Y);
        var axle = new Vector3(side.X * 2, left - right, side.Y * 2).Normalized();
        var ahead = new Vector3(front.X, height(poles.X, poles.Y) - middle.Y, front.Y);
        var forward = (ahead - (axle * ahead.Dot(axle))).Normalized();
        return new(new Basis(axle, forward.Cross(axle), forward), middle);
    }

    /// <summary>
    /// A point of the carrier on the land, so far before its middle. The leader can walk beside the animals, so the carrier
    /// does not point at the leader. `Hitch.At` in the rules says the same in whole numbers.
    /// </summary>
    public static Vector2 Front(Vector2 wheels, Vector2 leader, CarrierKind kind, float ahead)
    {
        var way = leader - wheels;
        way = way.LengthSquared() > 1e-6f ? new Vector2((kind.Pole * way.X) - (kind.Side * way.Y), (kind.Pole * way.Y) + (kind.Side * way.X)).Normalized() : Vector2.Down;
        return wheels + (way * ahead);
    }

    /// <summary>The way of one wheel over the ground, forward or back. It turns as far as it rolls.</summary>
    public static float Rolled(Transform3D before, Transform3D now, float side, float track = Track)
    {
        var spot = new Vector3(side * track, 0, 0);
        return ((now * spot) - (before * spot)).Dot(now.Basis.Z);
    }
}
