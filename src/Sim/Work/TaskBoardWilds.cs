using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>What people gather with no camp: what their own site waits for, and food for a city with almost none.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>In hundredths of a day. Below it, everybody who is free looks for food.</summary>
    private const int AlmostNoFood = 200;

    /// <summary>The same while the homes still need wood for the winter. The cold kills faster than the hunger.</summary>
    private const int NoFood = 50;

    /// <summary>In the cost of a way. For a new site, nobody goes farther than this.</summary>
    private const int NearSite = 350;

    /// <summary>For a site that waited a day. A town builds over the tall grass around it, and its next hut needs some too.</summary>
    private const int FarFromSite = 1_200;

    /// <summary>The people who gather for one site, or for one good of the hungry city.</summary>
    private const int MostGatherers = 2;

    /// <summary>The nearest grass can stand across the river. So the city looks at some more, and not at all of them.</summary>
    private const int MostTries = 6;

    private const int GatherFirst = 600;

    private void FromTheLand(List<(Entity Into, Good Good)> needs)
    {
        foreach (var (site, good) in needs)
        {
            if (_world.Has<Site>(site) && WildKinds.Goods.Contains(good) && _ledger.Room(site, good) > 0
                && !_sources[(int)good].Exists(source => _ledger.Available(source, good) > 0))
            {
                Gather(good, Reach(site), FarFrom(_world, site), site.Id);
            }
        }
        var store = _stores.Count > 0 ? Reach(_stores[0]) : (Cell?)null;
        if (store is not { } door || Pantry.FoodDays(_world, 0, _city) >= (NeedsFuel() ? NoFood : AlmostNoFood))
        {
            return;
        }
        foreach (var good in WildNeeds.Of(_world, _city).Where(good => GoodKinds.Of(good).Meal != null))
        {
            Gather(good, door, Foraging.Farthest, 0);
        }
    }

    /// <summary>How far people go from a site to gather for it, in the cost of the way.</summary>
    internal static int FarFrom(World world, Entity site) => world.Now - world.Get<Site>(site).Since < Calendar.TicksPerDay ? NearSite : FarFromSite;

    private bool NeedsFuel() => Clock.SeasonOf(_world.Now) >= Season.Autumn && Pantry.MissingFuel(_world, _city) > 0;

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
