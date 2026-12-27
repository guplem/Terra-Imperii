using Terra.Sim.Terrain;

namespace Terra.Play.Water;

/// <summary>What the form of the canals needs to know about the city around them.</summary>
public sealed record ChannelPlan
{
    /// <summary>The cells that people still dig. The line of a ready part already goes towards them.</summary>
    public HashSet<Cell> Planned { get; init; } = [];

    /// <summary>The cells of houses and roads. Beside them, the ditch stays in the middle of its cell.</summary>
    public HashSet<Cell> Firm { get; init; } = [];

    /// <summary>When a cell was ready, and when its water came.</summary>
    public Func<Cell, ChannelTimes> Since { get; init; } = _ => default;
}

/// <summary>Two moments on the clock of the picture, in seconds.</summary>
public readonly record struct ChannelTimes(double Dug, double Wet);

/// <summary>The last place of a canal, away from the river.</summary>
/// <param name="Cell">The last cell.</param>
/// <param name="X">The end of the middle line.</param>
/// <param name="Z">The same to the south.</param>
/// <param name="WayX">The way of the canal here, to the east.</param>
/// <param name="WayZ">The same to the south.</param>
/// <param name="Level">The height of the water.</param>
/// <param name="HasWater">Water comes to here.</param>
/// <param name="WetSince">When it came.</param>
public readonly record struct ChannelEnd(Cell Cell, double X, double Z, double WayX, double WayZ, double Level, bool HasWater, double WetSince);
