using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Forests;

/// <summary>
/// What stays of a cut tree. The entity is the same one: the place remembers the tree, also when the wood of the stump is
/// gone, until a new one grows there. The entity also has a <see cref="Position"/>.
/// </summary>
/// <param name="Kind">The kind of the tree that stood here.</param>
/// <param name="SizePermille">Its size.</param>
/// <param name="Turn">Its turn.</param>
/// <param name="Since">The tick of the last blow.</param>
public sealed record Stump(TreeKind Kind, int SizePermille, int Turn, long Since)
{
    /// <summary>The time until the wood is gone.</summary>
    public const int Lasts = Calendar.TicksPerYear;

    /// <summary>The wood is still there, so a body goes around it.</summary>
    public bool Stands(long now) => now - Since < Lasts;
}

/// <summary>
/// The wood of this stump is gone, so wheels can pass. It is a component and no question of the clock, because the map of
/// the ways changes only with a component. So a loaded game has the same ways.
/// </summary>
public sealed record Rotten;

/// <summary>The tree of this stump falls now. When it lies, its logs come.</summary>
/// <param name="AlongX">The way of the fall to the east, in thousandths.</param>
/// <param name="AlongZ">The way of the fall to the south, in thousandths.</param>
/// <param name="City">The city that gets the logs.</param>
/// <param name="By">Who gave the last blow, or 0 in an old save.</param>
public sealed record Falling(int AlongX, int AlongZ, int City, int By)
{
    /// <summary>From the last blow to the logs.</summary>
    public const int Ticks = 19 * World.TicksPerSecond / 2;
}

/// <summary>The way that the logs of a pile lie. A pile without it lies in any way.</summary>
/// <param name="AlongX">The way of the logs to the east, in thousandths.</param>
/// <param name="AlongZ">The way of the logs to the south, in thousandths.</param>
public sealed record Laid(int AlongX, int AlongZ);

/// <summary>A young tree. Nobody can cut it, and a building or a field takes its place. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Kind">The kind of the tree.</param>
/// <param name="SizePermille">The size when it is grown.</param>
/// <param name="Turn">The turn around the vertical axis, in degrees.</param>
/// <param name="Since">The tick when it came out of the ground.</param>
public sealed record Sapling(TreeKind Kind, int SizePermille, int Turn, long Since)
{
    /// <summary>Two years, and no plant grows in winter. That is two hours of play: nobody must wait longer for a wood.</summary>
    public const int WarmTicks = 2 * (Calendar.TicksPerYear - Calendar.TicksPerDay);

    /// <summary>The part of its life as a young tree, in thousandths.</summary>
    public int Grown(long now) => (int)Math.Min(1000, (Clock.WarmTicks(now) - Clock.WarmTicks(Since)) * 1000 / WarmTicks);
}
