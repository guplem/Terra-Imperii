using Terra.Sim.Goods;

namespace Terra.Sim.Asks;

/// <summary>What people make now in a place with several recipes.</summary>
/// <param name="Good">The good, or none while everything waits.</param>
/// <param name="Calls">The materials that the goals still need. Carriers bring no more than this.</param>
public sealed record Making(Good Good, Amounts Calls);
