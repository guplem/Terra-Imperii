using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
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
        order ??= !_plans.Climbs && BetterHome(CityPlan.None) is { } step ? new Replace(step.Old.Id, step.Better) : BetterPlace() ?? (_plans.Climbs ? BetterMud() : null);
        if (order != null)
        {
            OrderSystem.Give(_world, order, 0, _city);
            return;
        }
        OpenMaker();
    }

    // The city knows a better building and has everything else, but nobody here makes one of its goods. So it opens that workplace,
    // such as the large quarry for the blocks of a temple. When the better one has no room in the place of the old one, it gets another
    // place, and the old shrine stays.
    private void OpenMaker()
    {
        foreach (var (_, old) in _prospect.Buildings.Where(item => item.Building.Kind.Reach > 0 && Storage.IsReady(_world, item.Entity)))
        {
            foreach (var better in _people.Alike(old.Type).Where(type => _people.Of(type).Reach > old.Kind.Reach && Knows(type)))
            {
                foreach (var maker in WishTypes.ForCost(_people, better).Where(type => Knows(type) && !HasAny(type)))
                {
                    // With no clay near, the timber temple must not stop the one of stone.
                    if (Open(maker) || !_plans.Climbs)
                    {
                        return;
                    }
                }
                if (_plans.Climbs && _prospect.Buildings.All(item => item.Building.Type != better) && Open(better))
                {
                    return;
                }
            }
        }
    }

    // True when the work begins or somebody looks at the place first.
    private bool Open(BuildingType type)
    {
        var cost = _people.Of(type).Cost;
        var plan = _world.TryGet<CityPlan>(Home, out var known) ? known : CityPlan.None;
        if (plan.NoPlace.Contains(type) || !GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= Later[good] + cost[good] + (good == Good.Wood ? _plans.WoodReserve : 0)))
        {
            return false;
        }
        if (Begin(Want.Building, type, out var isLooking) || isLooking)
        {
            return true;
        }
        // It fits nowhere now. The search takes long, so the city remembers it for a day.
        _world.Set(Home, Without(plan, type));
        return false;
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
            : Paving.Find(_world, _city, _prospect.Buildings, _ways, _plans.RoadFrom) is { } road && _places.KeepsStraw(road.Cells) ? road : null;

    /// <summary>One home that goes and the better one that comes.</summary>
    /// <param name="Old">The old home.</param>
    /// <param name="Better">The type of the new one.</param>
    /// <param name="Fits">The new one can stand in the place of the old one. Else it gets another place.</param>
    private readonly record struct HomeStep(Entity Old, BuildingType Better, bool Fits);

    // The people of the old home need another bed until the new one is ready. So the city changes one home at a time. A grown town never has
    // a free bed, so in the warm days one family waits outside for its house. The new home needs its logs before the winter, so no home changes
    // in autumn.
    private HomeStep? BetterHome(CityPlan plan)
    {
        var season = Clock.SeasonOf(_world.Now);
        if ((_plans.Climbs && (season > Season.Summer || _prospect.Beds < _prospect.People))
            || _prospect.Buildings.Any(item => item.Building.Kind.Home != null
                && (_world.Has<Demolition>(item.Entity) || _world.Has<HomeChange>(item.Entity) || !Storage.IsReady(_world, item.Entity))))
        {
            return null;
        }
        var free = _prospect.Beds - _prospect.People;
        var canWait = !_plans.Climbs || ((_prospect.Beds >= _mayor.MostBeds || HasAllHomes) && IsEarly(season));
        var homes = _prospect.Buildings.Where(item => item.Building.Kind.Home is { } home && (canWait || free >= home.Beds)).ToArray();
        homes = _plans.Climbs ? [.. homes.OrderBy(item => item.Building.Kind.Home!.Comfort)] : homes;
        HomeStep? elsewhere = null;
        foreach (var better in _people.All(Role.Home).Skip(1).Reverse().Where(type => Knows(type) && CanSpare(type)))
        {
            var kind = _people.Of(better).Home!;
            foreach (var (entity, old) in homes.Where(item => item.Building.Kind.Home!.Comfort < kind.Comfort
                && (!_plans.Climbs || LeavesRoom(kind, item.Building.Kind.Home))))
            {
                if (FitsHere(entity, old, better, out var next))
                {
                    if ((free >= old.Kind.Home!.Beds || HomeChanges.IsBeforeTheCold(_world, _ways, old, next, _city))
                        && (!_plans.Climbs || Changes.HasGoods(_world, entity, next, season == Season.Spring ? _world.Now - Calendar.TicksPerDay : _world.Now, _city)))
                    {
                        return new(entity, better, true);
                    }
                    continue;
                }
                // The street can be too narrow for a larger house. Only a hut is worth a move to another place.
                elsewhere ??= _plans.Climbs && old.Type == _people.First(Role.Home) && !plan.NoPlace.Contains(better) ? new(entity, better, false) : null;
            }
        }
        return elsewhere;
    }

    // The step that the city chose in this decision.
    private HomeStep? _homeStep;

    // In spring, a change can wait a day until people go farther for the straw. In summer that would be too late.
    private HomeChanges Changes => _changes ??= new(_ways);

    private HomeChanges? _changes;

    // A better building is wider than the old one, and a larger farm has more field. The city never takes its last high grass for that.
    private bool FitsHere(Entity entity, Building old, BuildingType better, out Building next)
    {
        next = old;
        if (Demolishing.CheckReplace(_world, entity, new(better)) != Refusal.None)
        {
            return false;
        }
        next = Demolishing.Successor(_world, old, new(better), _city);
        return !_plans.Climbs || _places.KeepsStraw(next.Role == Role.Farm ? next.Cells().Concat(FarmChange.NewPlots(_world, entity, next, _city)) : next.Cells());
    }

    // A better home has more beds. So from here on, a town that climbs grows by better homes, and not by more of them. A town with no
    // stone on its land stays a town of huts until somebody lets it dig, so it builds as many of them as it needs.
    // The best house of some peoples is smaller, so they need more of them.
    private bool HasAllHomes => _prospect.Homes >= _plans.MostHomes
        && _prospect.Homes * _people.All(Role.Home).Max(type => _people.Of(type).Home!.Beds) >= _mayor.MostBeds + _plans.MoreBeds
        && _people.All(Role.Home).Skip(1).Any(type => Knows(type) && CanSaveFor(type));

    // Each hut that is left must still become a house one day, and the simplest house has more beds than a hut. So the first houses may not
    // take all the beds that the town may have. Else its last huts would stay for ever.
    private bool LeavesRoom(HomeKind better, HomeKind old)
    {
        var (hut, house) = (_people.Of(_people.First(Role.Home)).Home!, _people.Of(_people.All(Role.Home)[1]).Home!);
        var huts = _prospect.Buildings.Count(item => item.Building.Type == _people.First(Role.Home)) - (old == hut ? 1 : 0);
        return _prospect.Beds + better.Beds - old.Beds + (huts * (house.Beds - hut.Beds)) <= _mayor.MostBeds + _plans.MoreBeds;
    }

    // In the last half day of the summer, the house could be late, and its family would meet the cold outside.
    private bool IsEarly(Season season) => season == Season.Spring || (season == Season.Summer && Clock.TimeOfSeason(_world.Now) < Calendar.TicksPerSeason - (Calendar.TicksPerDay / 2));

    private bool Begin(HomeStep step, out bool isLooking)
    {
        isLooking = false;
        if (step.Fits)
        {
            OrderSystem.Give(_world, new Replace(step.Old.Id, step.Better), 0, _city);
            return true;
        }
        // The house stands at another place, so the family stays in its hut until it is ready.
        return Begin(Want.Beds, step.Better, out isLooking, place => _world.Set(step.Old, new MovesTo(place)));
    }

    // A building that reaches further, such as a temple in the place of a shrine. A larger workplace needs no change, because the
    // city builds one more. A city with one store never takes it down, and a farm would lose its field.
    private Replace? BetterPlace()
    {
        foreach (var (entity, old) in _prospect.Buildings.Where(item => item.Building.Kind.Reach > 0 && Storage.IsReady(_world, item.Entity)))
        {
            foreach (var better in _people.Alike(old.Type).Reverse().Where(type => _people.Of(type).Reach > old.Kind.Reach && Knows(type)
                && !(_plans.Climbs && _prospect.Buildings.Any(item => item.Building.Type == type))))
            {
                var cost = _people.Of(better).Cost;
                // Others can take the goods while people take the old one down, so somebody here must be able to bring more.
                // A city gives a new camp to its woodcutters when the trees are gone, so the wood is no question.
                if (GoodKinds.All.All(good => cost[good] == 0 || good == Good.Wood || IsWild(good) || HasMaker(good))
                    && GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || Spare(good) >= Later[good] + cost[good] + (good == Good.Wood ? _plans.WoodReserve : 0))
                    && FitsHere(entity, old, better, out _))
                {
                    return new Replace(entity.Id, better);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// The first village was of mud: small fields, a hole for the water, an oven of clay. A town with nothing else to do builds the better
    /// place there. Another building does the work meanwhile, and nobody begins in winter.
    /// </summary>
    private Replace? BetterMud()
    {
        if (Clock.IsWinter(_world.Now) || _prospect.Buildings.Any(item => !item.Building.Kind.Open && (_world.Has<Demolition>(item.Entity) || !Storage.IsReady(_world, item.Entity))))
        {
            return null;
        }
        // The wish of the relation asks for a better place to train, and it builds one beside the old one: soldiers train meanwhile.
        // To look for the place of a farm is slow, so each look of the city asks for one building.
        var old = _prospect.Buildings.Where(item => item.Building.Kind is { Home: null, Reach: 0, Open: false } && item.Building.Role != Role.Training
            && _prospect.Buildings.Any(other => other.Entity != item.Entity && _people.Alike(item.Building.Type).Contains(other.Building.Type))
            && BetterFor(item.Building) is not null).ToArray();
        if (old.Length == 0)
        {
            return null;
        }
        var (entity, building) = old[(int)(_world.Now / _mayor.Interval % old.Length)];
        var better = BetterFor(building)!.Value;
        return FitsHere(entity, building, better, out _) ? new(entity.Id, better) : null;
    }

    private BuildingType? BetterFor(Building old) => _people.Alike(old.Type).Reverse().Where(type => _people.Of(type).Stage > old.Kind.Stage && Knows(type)
        && _people.Of(type).Cost is var cost && GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || (HasMaker(good) && Spare(good) >= cost[good] + (good == Good.Wood ? _plans.WoodReserve : 0))))
        .Select(type => (BuildingType?)type).FirstOrDefault();

    /// <summary>In a better home, people are happier. But a city without a quarry keeps its stones for the wells.</summary>
    private bool CanSpare(BuildingType home) => _plans.BetterHomesFrom > 0 && _people.Of(home).Cost is var cost
        && GoodKinds.All.All(good => cost[good] == 0 || IsWild(good) || (_plans.Climbs && HasMaker(good)
            // Somebody here brings more of it. Nobody digs more than the city ever keeps, so no city waits for more than that.
            ? Spare(good) >= Math.Max(cost[good], Math.Min(cost[good] * _plans.BetterHomesFrom, Supply.Usual(_world, _city, good)))
            : Spare(good) >= Later[good] + Math.Max(cost[good], Math.Min(cost[good] * _plans.BetterHomesFrom, Supply.Usual(_world, _city, good)))));
}
