namespace Terra.Sim.Wilds;

public enum WildType : byte
{
    BerryBush,
    FruitTree,

    /// <summary>Early leaves, roots and the eggs of a nest.</summary>
    Greens,
    HighGrass,
    Reeds,

    /// <summary>Small stones that lie loose on the ground.</summary>
    LooseStones,
}

/// <summary>
/// A thing of the land that people gather by hand. Its entity also has a <see cref="Core.Position"/>. It has no work in a tick:
/// <see cref="WildRules.Left"/> finds what grew since the last visit from the clock.
/// </summary>
/// <param name="Type">The kind of the source.</param>
/// <param name="SizePermille">The size in thousandths of the normal size.</param>
/// <param name="Turn">The turn around the vertical axis, in degrees from 0 to 359.</param>
/// <param name="Left">The units after the last visit.</param>
/// <param name="Picked">The tick of the last visit, or -1.</param>
public sealed record Wild(WildType Type, int SizePermille, int Turn, int Left, long Picked = -1)
{
    public WildKind Kind => WildKinds.Of(Type);
}
