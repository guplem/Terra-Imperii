using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// The goals of the stores. A store wants each good up to its most, and only its own people see these offers. They take what
/// lies outside and what a place made, and never what another store keeps. So no good goes back and forth.
/// </summary>
internal sealed partial class TaskBoard
{
    /// <summary>More than each way and each other call: the order of the work of a store. First a home in need, then the own store.</summary>
    private const int OneTurn = 100_000;

    /// <summary>An empty shelf calls from so much farther away than a full one: across a village.</summary>
    private const int EmptyShelf = 1_000;

    /// <summary>When the city has little food, a meal comes before each other good.</summary>
    private const int FoodFirst = 2_000;

    private const int Morning = Calendar.TicksPerDay / 4;

    /// <summary>In the cost of a way. Who is there already takes a load home at any time, for example after a meal.</summary>
    private const int AtTheSource = 400;

    // The way of a normal adult in a tick, in millimetres.
    private const int EmptyPace = 230;
    private const int FullPace = 140;

    private SortedSet<int>? _served;
    private bool? _isHungry;

    private void AddGoals()
    {
        foreach (var store in _stores)
        {
            if (!Served.Contains(store.Id))
            {
                continue;
            }
            foreach (var good in GoodKinds.All)
            {
                if (_loose[(int)good] is not null)
                {
                    _offers.Add(new(ErrandKind.Haul, good) { To = store, ForStore = store.Id });
                }
            }
        }
    }

    // The stores with people of their own who carry. A seller stays at the table.
    private SortedSet<int> Served => _served ??= [.. _world.All<Job>().GroupBy(item => item.Component.Workplace)
        .Where(group => group.Count() > (_world.Has<Money.Selling>(new(group.Key)) ? 1 : 0)).Select(group => group.Key)];

    private bool IsHungry => _isHungry ??= Pantry.FoodDays(_world, 0, _city) < Supply.LittleFood;

    private int Turn(Offer offer, int own) =>
        offer is { IsNeed: true, IsForStore: false } && Pantry.Hurry(_world, offer.To, offer.Good) >= Pantry.Hungry ? 2 * OneTurn
        : offer.Kind == ErrandKind.Haul && offer.To.Id == own ? OneTurn
        : 0;

    private bool FindLoose(Offer offer)
    {
        if (_ledger.Room(offer.To, offer.Good) is not (> 0 and var room))
        {
            return false;
        }
        var goal = Reach(offer.To);
        var best = int.MaxValue;
        foreach (var source in _loose[(int)offer.Good]!)
        {
            if (Available(offer, source) <= 0)
            {
                continue;
            }
            var start = Reach(source);
            var score = Apart(start, goal) - Hurry(source, offer.Good);
            if (score < best && _ways.CanReach(_world, start, goal) && !IsForAnother(offer, source))
            {
                (best, offer.From, offer.Start) = (score, source, start);
            }
        }
        offer.Base = best - (EmptyShelf * room / Math.Max(1, Storage.Limit(_world, offer.To, offer.Good))) - (IsHungry && Needs.FoodIn(offer.Good) > 0 ? FoodFirst : 0);
        return best != int.MaxValue;
    }

    // Another store with people of its own needs the good more, and it is not much farther away. Its people come for it.
    private bool IsForAnother(Offer offer, Entity source)
    {
        var start = Reach(source);
        var mine = Apart(start, Reach(offer.To)) - Call(offer.To, offer.Good);
        foreach (var store in _stores)
        {
            if (store != offer.To && Served.Contains(store.Id) && Apart(start, Reach(store)) - Call(store, offer.Good) < mine
                && _ledger.Room(store, offer.Good) > 0 && _ways.CanReach(_world, start, Reach(store)))
            {
                return true;
            }
        }
        return false;
    }

    // A home or a pile beside another store is work for the people of that one.
    private bool IsForNearer(Offer offer, int own, Cell home) =>
        _stores.Count > 1 && offer.To.Id != own && StoreNeeds.IsLong(home, offer.Start) && HasNearerStore(offer.Start, own, Apart(home, offer.Start) / 2);

    // On its own, because the question before is asked for each person and each offer, and a search makes an object each time.
    private bool HasNearerStore(Cell start, int own, int apart) =>
        _stores.Exists(store => store.Id != own && Served.Contains(store.Id) && Apart(Reach(store), start) < apart);

    // A haul from store to store begins when both ways fit into the day. Such a long one never fits, so it begins in the morning, because
    // the way back takes the rest of the day. In winter it does so only for an empty store: the cold hurts more than a late meal.
    private bool IsTimeFor(Cell from, Cell to, Entity store)
    {
        var millimetres = (long)Apart(from, to) * Land.CellSize / CostMap.Flat;
        var today = Clock.TimeOfDay(_world.Now);
        return today + (millimetres / EmptyPace) + (millimetres / FullPace) <= Clock.NightStart
            || (today <= Morning && (!Clock.IsWinter(_world.Now) || StoreNeeds.IsEmpty(_world, store)));
    }
}
