using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Homes;

/// <summary>Why a home does not change yet.</summary>
public enum ChangeWait
{
    None,

    /// <summary>The city lacks goods for the new house.</summary>
    Goods,

    /// <summary>Its people would sleep outside in the cold.</summary>
    Beds,

    /// <summary>Another family is without a home now.</summary>
    Turn,

    /// <summary>Goods, a grave or a feast are on the ground of the new house.</summary>
    Place,
}

/// <summary>
/// The player wants another home in the place of this one. Its people live here until its turn comes. So a whole street can change
/// with one order, and nobody loses a bed for a house that the city cannot build yet. See <see cref="HomeChanges"/>.
/// </summary>
/// <param name="Since">The tick of the order. The oldest one comes first.</param>
/// <param name="Next">The home that comes.</param>
/// <param name="Wait">Why it did not begin yet, at the last look.</param>
/// <param name="Lacks">What the city lacked for the new house then, or nothing. A site could not get it, so the home stays.</param>
public sealed record HomeChange(long Since, Building Next, ChangeWait Wait = ChangeWait.None, Amounts? Lacks = null)
{
    /// <summary>Why this home waits, or none when it changes now or never.</summary>
    public static ChangeWait WaitOf(World world, Entity home) => world.TryGet<HomeChange>(home, out var change) ? change.Wait : ChangeWait.None;

    /// <summary>What the city lacks for the new house of this home.</summary>
    public static Amounts LacksOf(World world, Entity home) => world.TryGet<HomeChange>(home, out var change) ? change.Lacks ?? Amounts.Empty : Amounts.Empty;
}
