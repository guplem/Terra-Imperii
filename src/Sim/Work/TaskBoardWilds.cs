using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>What free hands gather with no camp: only what a site waits for, and food for a city with almost none.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>In hundredths of a day. Below it, everybody who is free looks for food.</summary>
    private const int AlmostNoFood = 200;

    /// <summary>The same while the homes still need wood for the winter. The cold kills faster than the hunger.</summary>
    private const int NoFood = 50;

    /// <summary>In the cost of a way. For a site, nobody goes farther than this.</summary>
    private const int NearSite = 350;

    /// <summary>The people who gather for one site, or for one good of the hungry city.</summary>
    private const int MostGatherers = 2;

    private const int GatherFirst = 600;

    private void FromTheLand(List<(Entity Into, Good Good)> needs)
    {
        foreach (var (site, good) in needs)
        {
            if (_world.Has<Site>(site) && WildKinds.Goods.Contains(good) && _ledger.Room(site, good) > 0
                && !_sources[(int)good].Exists(source => _ledger.Available(source, good) > 0))
            {
                Gather(good, Reach(site), NearSite, Patience(site));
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

    private bool NeedsFuel() => Clock.SeasonOf(_world.Now) >= Season.Autumn && Pantry.MissingFuel(_world, _city) > 0;

    private void Gather(Good good, Cell place, int farthest, int patience)
    {
        // The ones who gather already count, so that not the whole village goes for two bundles of straw.
        var busy = Ownership.All<Errand>(_world, _city).Count(item => item.Component.Kind == ErrandKind.Gather
            && _world.TryGet<Wild>(new(item.Component.To), out var wild) && wild.Kind.Good == good)
            + _offers.Count(offer => offer.Kind == ErrandKind.Gather && offer.Good == good);
        List<int> chosen = [];
        for (var i = busy; i < MostGatherers; i++)
        {
            if (_foraging.Nearest(_world, _city, place, good, farthest, id => chosen.Contains(id) || _ledger.Claims(id) > 0 || _offers.Exists(offer => offer.Kind == ErrandKind.Gather && offer.To.Id == id)) is not { } source
                || _ways.Distance(_world, Cell.Of(_world.Get<Position>(source)), place) > farthest)
            {
                return;
            }
            chosen.Add(source.Id);
            _offers.Add(new(ErrandKind.Gather, good) { To = source, Start = Reach(source), Base = -GatherFirst - patience });
        }
    }
}
