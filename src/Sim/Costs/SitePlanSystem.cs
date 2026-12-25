using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;

namespace Terra.Sim.Costs;

/// <summary>
/// Keeps what the player read before the click. It comes right after the orders, before the first carrier leaves for the
/// site.
/// </summary>
public sealed class SitePlanSystem(Ways ways) : ISystem
{
    public void Tick(World world)
    {
        foreach (var (site, _) in world.All<Site>())
        {
            if (!world.Has<SiteWork>(site))
            {
                // A ready cell of a road forgets its work. A search for each of a hundred cells would only stop the game.
                var isCell = world.Get<Building>(site).Kind is { Open: true, Deck: null };
                world.Set(site, new SiteWork(CostEstimate.Nothing, isCell ? CostEstimate.Nothing : CostEstimates.Left(world, ways, site)));
            }
        }
    }
}
