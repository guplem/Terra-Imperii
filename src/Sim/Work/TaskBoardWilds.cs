using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>What people take from the land with no camp: what their own site waits for.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>In the cost of a way. For a new site, nobody goes farther than this.</summary>
    private const int NearSite = 350;

    /// <summary>For a site that waited a day. A town builds over the tall grass around it, and its next hut needs some too.</summary>
    private const int FarFromSite = 1_200;

    /// <summary>The people who gather one good for one site.</summary>
    private const int MostGatherers = 2;

    /// <summary>The nearest grass can stand across the river. So the city looks at some more, and not at all of them.</summary>
    private const int MostTries = 6;

    private const int GatherFirst = 600;

    private void FromTheLand(List<(Entity Into, Good Good)> needs)
    {
        foreach (var (site, good) in needs)
        {
            var isWood = good == Good.Wood && FirstLogs.Wants(_world, _ledger, site);
            if (!isWood && !(_world.Has<Site>(site) && WildKinds.Goods.Contains(good) && _ledger.Room(site, good) > 0))
            {
                continue;
            }
            if (_sources[(int)good].Exists(source => _ledger.Available(source, good) > 0 && _ways.CanReach(_world, Reach(source), Reach(site))) && Share(site, good) > 0)
            {
                continue;
            }
            if (!isWood)
            {
                Gather(good, Reach(site), FarFrom(_world, SiteOrder.Since(_world, site)), site.Id);
            }
            else if (!FirstLogs.IsCutting(_world, _city, site) && _firstLogs.Tree(_world, site, id => _ledger.Claims(id) > 0) is { } tree)
            {
                _offers.Add(new(ErrandKind.Chop, good) { To = tree, Site = site.Id });
            }
        }
    }

    /// <summary>How far people go from a site to gather for it, in the cost of the way.</summary>
    /// <param name="world">The world.</param>
    /// <param name="since">The tick of the order.</param>
    internal static int FarFrom(World world, long since) => world.Now - since < Calendar.TicksPerDay ? NearSite : FarFromSite;

    private void Gather(Good good, Cell place, int farthest, int site)
    {
        // The ones who gather already count, so that not the whole village goes for two bundles of straw. Each site has its own people.
        var busy = Ownership.All<Errand>(_world, _city).Count(item => item.Component is { Kind: ErrandKind.Gather, ForHome: 0 }
            && (Crews.SiteOf(_world, item.Entity)?.Id ?? 0) == site && _world.TryGet<Wild>(new(item.Component.To), out var wild) && wild.Kind.Good == good)
            + _offers.Count(offer => offer.Kind == ErrandKind.Gather && offer.Good == good && offer.Site == site);
        List<int> seen = [];
        for (var tries = 0; busy < MostGatherers && tries < MostTries; tries++)
        {
            if (_foraging.Nearest(_world, _city, place, good, farthest, id => seen.Contains(id) || _ledger.Claims(id) > 0 || _offers.Exists(offer => offer.Kind == ErrandKind.Gather && offer.To.Id == id)) is not { } source)
            {
                return;
            }
            seen.Add(source.Id);
            if (_ways.Distance(_world, Cell.Of(_world.Get<Position>(source)), place) <= farthest)
            {
                _offers.Add(new(ErrandKind.Gather, good) { To = source, Site = site, Start = Reach(source), Base = -GatherFirst });
                busy++;
            }
        }
    }
}
