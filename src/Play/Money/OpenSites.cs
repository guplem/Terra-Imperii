using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Money;

namespace Terra.Play.Money;

/// <summary>
/// What all open sites still cost. To find the work of one site takes long, and a road has a hundred. So each look finds only
/// a few, and the others count as the mean of these.
/// </summary>
public sealed class OpenSites
{
    private const int EachLook = 3;
    private readonly Dictionary<int, (long Coins, int Look)> _known = [];
    private int _look;

    /// <param name="world">The world.</param>
    /// <param name="left">The work that a site still needs, or null when nobody can reach it.</param>
    public void Look(World world, Func<Entity, CostEstimate?> left)
    {
        _look++;
        var open = Open(world);
        foreach (var gone in _known.Keys.Except(open.Select(site => site.Id)).ToArray())
        {
            _known.Remove(gone);
        }
        foreach (var site in open.OrderBy(site => _known.TryGetValue(site.Id, out var last) ? last.Look : 0).Take(EachLook))
        {
            _known[site.Id] = (left(site) is { } cost ? CoinWords.Cost(world, SitePrices.Left(world, site, cost)) : 0, _look);
        }
    }

    /// <summary>What the sites need, or nothing when there is none.</summary>
    public string Say(World world, Texts texts)
    {
        var count = Open(world).Count;
        var coins = _known.Count == 0 ? 0 : _known.Values.Sum(item => item.Coins) * count / _known.Count;
        return count == 0 || coins < CoinRules.Hundred ? "" : texts["budget.sites", count, CoinWords.Name(world, texts, coins)];
    }

    private static List<Entity> Open(World world) => [.. world.Ours<Site>().Select(item => item.Entity).Where(world.Has<Building>)];
}
