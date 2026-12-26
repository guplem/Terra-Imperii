using Godot;
using Terra.Sim.Transport;

namespace Terra.Game.Transport;

/// <summary>How one kind of carrier looks, without its animals.</summary>
/// <param name="Body">The cart, or the saddle of an animal.</param>
/// <param name="Wheel">One wheel around zero, or null.</param>
/// <param name="Radius">The radius of the wheel.</param>
/// <param name="Track">From the middle to a wheel.</param>
/// <param name="Beds">Where the goods lie.</param>
internal sealed record CartForm(ArrayMesh Body, ArrayMesh? Wheel, float Radius, float Track, IReadOnlyList<Bed> Beds)
{
    /// <summary>From the middle to the side where people load it.</summary>
    public static float HalfOf(CarrierType type) => type switch { CarrierType.OxCart => OxCartMesh.Track, CarrierType.Donkey => 0.5f, _ => CartPose.Track };

    public static CartForm Of(CarrierType type) => type switch
    {
        CarrierType.HandCart => new(CartMesh.Body(), CartMesh.Wheel(), CartMesh.Radius, CartPose.Track, [CartLoad.Hand]),
        CarrierType.OxCart => new(OxCartMesh.Body(), OxCartMesh.Wheel(), OxCartMesh.Radius, OxCartMesh.Track, [OxCartMesh.Bed]),
        CarrierType.Donkey => new(PackMesh.Build(), null, 1, 0, PackMesh.Beds),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
