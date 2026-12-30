using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>What a city makes better when it misses nothing.</summary>
internal sealed partial class CityPlanner
{
    /// <summary>Nothing is missing, so the city makes better what it has: old camps go, paths become roads, huts become houses, and a shrine becomes a temple.</summary>
    private void Improve()
    {
        Order? order = Empty.Count > 0 ? new Demolish(Empty[0].Id) : Road();
        order ??= BetterHome() ?? BetterPlace();
        if (order != null)
        {
            OrderSystem.Give(_world, order, 0, _city);
            return;
        }
        OpenMaker();
    }

    // The city knows a better building and has everything else, but nobody here makes one of its goods. So it opens that workplace,
    // such as the large quarry for the blocks of a temple.
    private void OpenMaker()
    {
        foreach (var (_, old) in _prospect.Buildings.Where(item => item.Building.Kind.Reach > 0 && Storage.IsReady(_world, item.Entity)))
        {
            foreach (var better in _people.Alike(old.Type).Where(type => _people.Of(type).Reach > old.Kind.Reach && Knows(type)))
            {
                foreach (var maker in WishTypes.ForCost(_people, better).Where(type => Knows(type) && !HasAny(type)))
                {
                    var cost = _people.Of(maker).Cost;
                    if (GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= Later[good] + cost[good] + (good == Good.Wood ? _plans.WoodReserve : 0))
                        && !(_world.TryGet<CityPlan>(Home, out var plan) && plan.NoPlace.Contains(maker)) && !Begin(Want.Building, maker, out var isLooking) && !isLooking)
                    {
                        // It fits nowhere now. The search takes long, so the city remembers it for a day.
                        _world.Set(Home, Without(_world.TryGet<CityPlan>(Home, out var known) ? known : CityPlan.None, maker));
                    }
                    return;
                }
            }
        }
    }

    // The goods for one of each building that the city will still want. Without a quarry, its stones never come back.
    private Amounts Later => _later ??= _plans.Wishes.Where(wish => wish.Want != Want.Beds).SelectMany(wish => WishTypes.Of(_people, wish)).Distinct()
        .Where(type => Knows(type) && !HasAny(type))
        .Aggregate(Amounts.Empty, (all, type) => GoodKinds.All.Aggregate(all, (sum, good) => sum.With(good, sum[good] + _people.Of(type).Cost[good])));

    private Amounts? _later;

    // One road at a time, and only of stones that no house needs.
    private PlaceRoad? Road() => _plans.RoadFrom == 0 || !Knows(_people.First(Role.Road)) || Spare(Good.Stone) < Later[Good.Stone] + StonesForRoad
        || _prospect.Buildings.Any(item => item.Building.Role == Role.Road && !Storage.IsReady(_world, item.Entity))
            ? null
            : Paving.Find(_world, _city, _prospect.Buildings, _ways, _plans.RoadFrom);

    // The people of the old home need another bed until the new one is ready. So the city changes one home at a time. A grown city
    // never has a free bed, and in the warm months one family can wait outside. See HomeChanges.
    private Replace? BetterHome()
    {
        if (_prospect.Buildings.Any(item => item.Building.Kind.Home != null && (_world.Has<Demolition>(item.Entity) || _world.Has<HomeChange>(item.Entity) || !Storage.IsReady(_world, item.Entity))))
        {
            return null;
        }
        foreach (var better in _people.All(Role.Home).Skip(1).Reverse().Where(type => Knows(type) && CanSpare(type)))
        {
            var old = _prospect.Buildings.FirstOrDefault(item => item.Building.Kind.Home is { } home && home.Comfort < _people.Of(better).Home!.Comfort
                && Storage.IsReady(_world, item.Entity) && Demolishing.CheckReplace(_world, item.Entity, new(better)) == Refusal.None
                && (_prospect.Beds - _prospect.People >= home.Beds
                    || HomeChanges.IsBeforeTheCold(_world, _ways, item.Building, Demolishing.Successor(_world, item.Building, new(better), _city), _city))).Entity;
            if (old != default)
            {
                return new Replace(old.Id, better);
            }
        }
        return null;
    }

    // A building that reaches further, such as a temple in the place of a shrine. A larger workplace needs no change, because the
    // city builds one more. A city with one store never takes it down, and a farm would lose its field.
    private Replace? BetterPlace()
    {
        foreach (var (entity, old) in _prospect.Buildings.Where(item => item.Building.Kind.Reach > 0 && Storage.IsReady(_world, item.Entity)))
        {
            foreach (var better in _people.Alike(old.Type).Reverse().Where(type => _people.Of(type).Reach > old.Kind.Reach && Knows(type)))
            {
                var cost = _people.Of(better).Cost;
                // Others can take the goods while people take the old one down, so somebody here must be able to bring more.
                // A city gives a new camp to its woodcutters when the trees are gone, so the wood is no question.
                if (GoodKinds.All.All(good => cost[good] == 0 || good == Good.Wood || IsWild(good) || HasMaker(good))
                    && GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= Later[good] + cost[good] + (good == Good.Wood ? _plans.WoodReserve : 0))
                    && Demolishing.CheckReplace(_world, entity, new(better)) == Refusal.None)
                {
                    return new Replace(entity.Id, better);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// In a better home, people are happier. But a city without a quarry keeps its stones for the wells. Nobody waits for more than the
    /// city ever keeps, because a kiln stops then.
    /// </summary>
    private bool CanSpare(BuildingType home) => _plans.BetterHomesFrom > 0 && _people.Of(home).Cost is var cost
        && GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= Later[good] + Math.Max(cost[good], Math.Min(cost[good] * _plans.BetterHomesFrom, Supply.Usual(_world, _city, good))));
}
