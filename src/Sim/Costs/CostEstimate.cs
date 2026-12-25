using Terra.Sim.Goods;

namespace Terra.Sim.Costs;

/// <summary>
/// The work of a building, in ticks of one average adult. The coins of a building are the same work, so the pay can read it
/// here too.
/// </summary>
/// <param name="Carry">To bring the goods, for each good. The way of a good says why a place is dear.</param>
/// <param name="Build">To build with them, and to walk to that work.</param>
/// <param name="Clear">To cut the trees that stand there.</param>
public sealed record CostEstimate(Amounts Carry, int Build, int Clear)
{
    public static CostEstimate Nothing { get; } = new(Amounts.Empty, 0, 0);

    public int Total => Carry.Total + Build + Clear;

    public CostEstimate Plus(CostEstimate other) => new(Carry.Plus(other.Carry), Build + other.Build, Clear + other.Clear);
}

/// <summary>
/// The work that people really did for a site. The ready building keeps it as its true cost.
/// </summary>
/// <param name="Done">The work until now.</param>
/// <param name="Planned">What the city expected when the player chose the place.</param>
public sealed record SiteWork(CostEstimate Done, CostEstimate Planned);
