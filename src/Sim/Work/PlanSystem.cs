using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>Gives the next action to each person who has none. It leaves a person under direct control alone.</summary>
public sealed class PlanSystem(Ways ways) : ISystem
{
    private readonly TreeMap _trees = new();
    private readonly Springs _springs = new(ways);
    private readonly KnownBorders _borders = new();
    private readonly Pastures _pastures = new(ways);
    private readonly Foraging _foraging = new(ways);
    private readonly HuntPlan _hunting = new(ways);

    public void Tick(World world)
    {
        Planner? planner = null;
        Sent.Tidy(world);
        foreach (var (person, _) in world.All<Visit>())
        {
            if (Visits.IsOver(world, person))
            {
                world.Remove<Visit>(person);
            }
        }
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            // Who is on the way looks for work now and then. Who is there finishes one look or one prayer first: a crowd
            // that turns around at the door is not calm.
            var isFree = !world.TryGet<Doing>(person, out var doing) || ((world.Now + person.Id) % PastimePlan.LookForWork == 0
                && world.Has<Visit>(person) && (doing.Act.Deed is not (Deed.Browse or Deed.Pray) || Visits.Open(world, person, new(doing.Act.Target)) is null));
            if (isFree && !world.Has<Controlled>(person) && !Fighting.IsBusy(world, person))
            {
                planner ??= new(world, ways, _trees, _springs, _borders, _pastures, _foraging, _hunting);
                planner.Next(person, citizen);
            }
        }
    }
}

/// <summary>The plan of one tick.</summary>
internal sealed class Planner
{
    private const int JourneyPause = 20;

    private readonly World _world;
    private readonly Ways _ways;
    private readonly Ledger _ledger;
    private readonly OwnWork _own;
    private readonly Springs _springs;
    private readonly Pastures _pastures;
    private readonly Foraging _foraging;
    private readonly Terms _terms;
    private readonly NeedPlan _needs;
    private readonly WalkPlan _walks;
    private readonly KeeperPlan _homes;
    private readonly PastimePlan _pastimes;
    private readonly Dictionary<int, TaskBoard> _boards = [];

    public Planner(World world, Ways ways, TreeMap trees, Springs springs, KnownBorders borders, Pastures pastures, Foraging foraging, HuntPlan hunting)
    {
        (_world, _ways, _ledger, _springs, _pastures, _foraging) = (world, ways, new(world), springs, pastures, foraging);
        _terms = new(world);
        _needs = new(world, ways, _ledger, springs, foraging, _terms);
        _walks = new(world, ways, springs, _needs);
        _homes = new(world, ways, _ledger, _needs, _terms, new(world, ways, _ledger, trees, borders, foraging, hunting, _terms));
        _pastimes = new(world, ways, trees);
        _own = new(world, ways, _ledger, trees, borders, foraging, hunting);
    }

    // The common work of the own city.
    private TaskBoard Board(Entity person)
    {
        var city = Ownership.Of(_world, person);
        return _boards.TryGetValue(city, out var board) ? board : _boards[city] = new(_world, city, _ways, _ledger, _foraging);
    }

    public void Next(Entity person, Citizen citizen)
    {
        if (SwimRules.First(_world, _ways, person) is { } first && ActionRules.Start(_world, person, first) == Refusal.None)
        {
            return;
        }
        switch (Plan(person, citizen))
        {
            case Turn.Free when _world.Has<Waits>(person) || !_pastimes.Day(person, citizen):
                Leisure.Start(_world, _ways, person);
                break;
            case Turn.Busy when !(_world.TryGet<Errand>(person, out var now) && Visits.IsAtTable(_world, person, now)):
                _world.Remove<Visit>(person);
                break;
        }
    }

    private enum Turn : byte
    {
        /// <summary>Something needs the person.</summary>
        Busy,

        /// <summary>The person goes on with a visit.</summary>
        Visits,
        Free,
    }

    private Turn Plan(Entity person, Citizen citizen)
    {
        if (_world.Has<Leaving>(person) || _world.Has<Journey>(person) || _world.Has<Duty>(person))
        {
            // The food of the family stays in the city, and a soldier goes at once.
            Basket.SetDown(_world, person);
        }
        if (_world.TryGet<Leaving>(person, out var leaving)
            && ActionRules.Start(_world, person, Act.WalkTo(leaving.Exit)) == Refusal.None)
        {
            _world.Remove<Errand>(person);
            return Turn.Busy;
        }
        if (_world.TryGet<Traveller>(person, out var traveller))
        {
            // A closed way can open again.
            if (ActionRules.Start(_world, person, TravellerSystem.Next(_world, _ways, person, traveller)) != Refusal.None)
            {
                ActionRules.Start(_world, person, Act.Wait(JourneyPause));
            }
            return Turn.Busy;
        }
        if (JourneySteps.Next(_world, _ways, _springs, person) is { } trip)
        {
            // A closed way can open again. After a day, the journey ends by itself.
            if (ActionRules.Start(_world, person, trip) != Refusal.None)
            {
                ActionRules.Start(_world, person, Act.Wait(JourneyPause));
            }
            return Turn.Busy;
        }
        // An errand can end at once, for example when another person was faster. Then the person looks again.
        for (var i = 0; i < 4; i++)
        {
            var isBusy = _world.TryGet<Errand>(person, out var errand);
            if (_needs.Choose(person, isBusy ? errand : null) is { } need)
            {
                if (need.Kind == ErrandKind.Sleep && !isBusy && _pastimes.Evening(person, citizen))
                {
                    return Turn.Visits;
                }
                _world.Set(person, errand = FirstEmptyHands(person, need));
            }
            else if (!isBusy && FullBasket(person) is { } full)
            {
                _world.Set(person, errand = full);
            }
            else if (!isBusy && Graves.Visit(_world, _ways, person) is { } farewell)
            {
                _world.Set(person, errand = farewell);
            }
            else if (!isBusy)
            {
                if (_world.TryGet<Visit>(person, out var visit) && visit.ByOrder && _pastimes.GoOn(person))
                {
                    return Turn.Visits;
                }
                if (Duties.Next(_world, _ways, person) is { } duty)
                {
                    ActionRules.Start(_world, person, duty);
                    return Turn.Busy;
                }
                if (_pastimes.Feast(person, citizen))
                {
                    return Turn.Visits;
                }
                if (_pastimes.IsCalled(person, citizen) && FirstEmptyHands(person, new(ErrandKind.Sleep, 0)) is { Kind: not ErrandKind.Sleep } first)
                {
                    // Nobody cheers with an axe in the hand.
                    _world.Set(person, first);
                    continue;
                }
                if (!ChildWork.Helps(_world, citizen) || Choose(person) is not { } chosen || !ChildWork.IsAllowed(_world, person, citizen, chosen))
                {
                    break;
                }
                _world.Set(person, errand = _walks.Before(person, chosen) is { } before ? FirstEmptyHands(person, before) : chosen);
            }
            if (errand!.Kind == ErrandKind.Craft && !_world.Has<WorkDone>(new(errand.To)) && !_world.Has<Sent>(person) && _world.TryGet<Job>(person, out var job)
                && job.Workplace == errand.To && ForTheWorkplace(person, job) is { } early)
            {
                // Between two batches. The shelf is not empty yet, but it has room for full hands.
                _world.Set(person, errand = early);
            }
            if (ErrandSteps.IsPacked(_world, person, errand) && _homes.More(person, errand) is { } next)
            {
                _world.Set(person, errand = next);
            }
            if (Step(person, errand) is { } act
                && ActionRules.Start(_world, person, act) == Refusal.None)
            {
                return Turn.Busy;
            }
            if (NextBush(person, errand) is { } more)
            {
                _world.Set(person, more);
                if (_world.TryGet<Sent>(person, out var sent))
                {
                    _world.Set(person, sent with { To = more.To });
                }
                if (Step(person, more) is { } on && ActionRules.Start(_world, person, on) == Refusal.None)
                {
                    return Turn.Busy;
                }
            }
            if (OwnLoad(person, errand) is { } load)
            {
                _world.Set(person, load);
                continue;
            }
            _world.Remove<Errand>(person);

            // The next errand can go to the same place, and nobody ordered that one.
            _world.Remove<Sent>(person);
        }
        // Who waits for the goods of a site stays there, so the player finds this person.
        if (!_world.Has<Waits>(person) && Schools.Seat(_world, _ways, person, citizen) is { } seat && ErrandSteps.Next(_world, _ways, _pastures, person, seat) is { } go
            && ActionRules.Start(_world, person, go) == Refusal.None)
        {
            _world.Set(person, seat);
            return Turn.Busy;
        }
        return Turn.Free;
    }

    // What somebody gathered for the own home goes there. The rest in the hands is for the store, as each other load.
    private Errand? OwnLoad(Entity person, Errand errand)
    {
        var (home, hands) = (new Entity(errand.ForHome), _world.Get<Hands>(person));
        if (errand.ForHome == 0 || errand.Kind is not (ErrandKind.Gather or ErrandKind.Hunt) || hands.Load != errand.Good
            || Storage.Room(_world, home, hands.Load) <= 0 || !_ways.CanReach(_world, Terrain.Cell.Of(_world.Get<Position>(person)), Reach.Goal(_world, home)))
        {
            return null;
        }
        return errand with { Kind = ErrandKind.Haul, To = home.Id, Amount = hands.Amount };
    }

    // One bush seldom fills a basket, so the person goes on to the next one of the group.
    private Errand? NextBush(Entity person, Errand errand)
    {
        var load = _world.Get<Hands>(person).Load;
        if (errand.Kind != ErrandKind.Gather || ErrandSteps.HasOwnShare(errand, _world.Get<Hands>(person)) || !WildKinds.Goods.Contains(load) || _foraging.Next(_world, person, load, id => _ledger.Claims(id) > 0) is not { } next)
        {
            return null;
        }
        var more = errand with { To = next.Id };
        _ledger.Add(more, Hands.Empty);
        return more;
    }

    private Act? Step(Entity person, Errand errand)
    {
        if (errand.By == 0)
        {
            Carriers.Release(_world, person);
        }
        return errand.Kind >= ErrandKind.Eat
            ? NeedSteps.Next(_world, _ways, _springs, person, errand)
            : ErrandSteps.Next(_world, _ways, _pastures, person, errand);
    }

    // Nobody goes to bed with an axe. A basket and a cup need a free hand too.
    private Errand FirstEmptyHands(Entity person, Errand need)
    {
        var hands = _world.Get<Hands>(person);
        var job = _world.TryGet<Job>(person, out var own) ? own : null;
        var here = Terrain.Cell.Of(_world.Get<Position>(person));
        var isInTheWay = hands.Load != Goods.Good.None && need.Kind != ErrandKind.Drink
            && !(need.Kind is ErrandKind.Eat or ErrandKind.Dress && need.Good == hands.Load);
        return isInTheWay ? Bring(person, hands.Load, hands, here, job)
            : hands.Tool != Goods.Good.None && (need.Kind is ErrandKind.Sleep or ErrandKind.Haul or ErrandKind.Warm || _walks.LeavesTool(person, need)) ? Bring(person, hands.Tool, hands, here, job)
            : need;
    }

    private Errand? Choose(Entity person)
    {
        var at = _world.Get<Position>(person);
        var here = Terrain.Cell.Of(at);
        var hands = _world.Get<Hands>(person);
        var hasJob = _world.TryGet<Job>(person, out var job);
        if (hands.Load == Goods.Good.None && hands.ToolHome != 0 && hands.ToolHome != job?.Workplace && !HasSpade(hands))
        {
            // Each tool goes back to its own workplace before the next job.
            return Bring(person, hands.Tool, hands, here, job);
        }
        var isAtSite = Crews.SiteOf(_world, person) is not null;
        if (isAtSite && hands.Load == Goods.Good.None)
        {
            if (hands.Tool == Goods.Good.None && Keepers.HomeOf(_world, person) is { } home && Pantry.IsInNeed(_world, home) && ForTheHome(person) is { } first)
            {
                _world.Remove<Waits>(person);
                return first;
            }
            return CrewPlan.Next(_world, _ways, Board(person), person, at, job!) is { } next && !_walks.IsForNothing(person, next) ? next : HomeWith(person, hands, here, job);
        }
        if (hasJob && !isAtSite && hands.Load == Goods.Good.None && ForTheWorkplace(person, job!) is { } goods)
        {
            return goods;
        }
        var own = hasJob && !isAtSite && (SellWork.Find(_world, person, job!, hands) ?? _own.Find(person, job!)) is { } found && !_walks.IsForNothing(person, found) ? found : null;
        if (hands.Load != Goods.Good.None)
        {
            // A farmer or a gatherer fills the hands before the way back. Fresh food goes to the store, so that all homes get some.
            var home = Goods.GoodKinds.Of(hands.Load).IsFresh && !IsForTheTable(person, hands.Load, job) ? null : Pantry.OwnHome(_world, person, hands.Load);
            // The family would pay for it, so it goes to the store where they buy.
            home = home is { } family && _terms.Buys(family, hands.Load) && !Money.Sales.HasBought(_world, person) ? null : home;
            return own?.Kind is ErrandKind.Harvest or ErrandKind.Gather or ErrandKind.Hunt ? own : Bring(person, hands.Load, hands, here, job, home);
        }
        if (own != null)
        {
            return own;
        }
        return HomeWith(person, hands, here, job) ?? Board(person).Best(person, at, job);
    }

    // Who works at a place brings what it needs: first the tool, then what stops the work, and full hands before the shelf is empty.
    // The people of a store and a seller have an order of their own.
    private Errand? ForTheWorkplace(Entity person, Job job)
    {
        var place = new Entity(job.Workplace);
        if (!_world.TryGet<Building>(place, out var building) || !Storage.IsReady(_world, place) || Storage.IsStore(_world, place) || SellWork.IsSeller(_world, person, job)
            || !Goods.GoodKinds.All.Any(good => (building.Kind.In[good] > 0 || good == Goods.Good.Wood || Goods.GoodKinds.IsTool(good)) && Storage.Wants(_world, place, good) && _ledger.Room(place, good) > 0)
            || !_ways.CanReach(_world, Terrain.Cell.Of(_world.Get<Position>(person)), Reach.Goal(_world, place)))
        {
            return null;
        }
        var goesOn = AskRules.Now(_world, place) is not { } recipe || (Storage.HasMaterials(_world, place, recipe) && !WorkFire.LacksWood(_world, place));
        return (Board(person).ForOwn(person, place, withTools: true) ?? Board(person).ForOwn(person, place, isEarly: goesOn)) is { } walk && !_walks.IsForNothing(person, walk) ? walk : null;
    }

    // The tool goes home, and then the own home gets what it lacks.
    private Errand? HomeWith(Entity person, Hands hands, Terrain.Cell here, Job? job) =>
        hands.Tool != Goods.Good.None ? Bring(person, hands.Tool, hands, here, job) : ForTheHome(person);

    // A drink can end the walk with the berries for the own table. The keeper of a hungry home still brings them there.
    private bool IsForTheTable(Entity person, Goods.Good load, Job? job) =>
        Keepers.HomeOf(_world, person) is { } home && Pantry.Hurry(_world, home, load) >= Pantry.Hungry
        && !(job is not null && _world.TryGet<Building>(new(job.Workplace), out var work) && work.Kind.Gathers == load);

    private Errand? ForTheHome(Entity person)
    {
        if (_homes.Find(person) is not { } walk || _walks.IsForNothing(person, walk))
        {
            return null;
        }
        _ledger.Add(walk, Hands.Empty);
        return walk;
    }

    // A drink or an order can end the walk with a full basket. It goes home, then to a place with room, or to the ground.
    private Errand? FullBasket(Entity person)
    {
        if (!_world.TryGet<Basket>(person, out var basket))
        {
            return null;
        }
        var here = Terrain.Cell.Of(_world.Get<Position>(person));
        Entity into = default;
        foreach (var good in Goods.GoodKinds.All)
        {
            if (basket.Held[good] == 0)
            {
                continue;
            }
            if (Pantry.OwnHome(_world, person, good) is { } home && _ways.CanReach(_world, here, Reach.Goal(_world, home)))
            {
                into = home;
                break;
            }
            into = into == default ? Board(person).PlaceFor(good, here, Crews.SiteOf(_world, person)?.Id ?? 0) ?? default : into;
        }
        var walk = new Errand(ErrandKind.Fetch, into.Id) { List = basket.Held };
        _ledger.Add(walk, Hands.Empty, basket.Held);
        return walk;
    }

    private static bool HasSpade(Hands hands) => ToolRules.UseOf(hands.Tool) == Goods.ToolUse.Spade;

    // The goods in the hands go to the own workplace, to a place that needs them, to a store, or to the ground.
    private Errand Bring(Entity person, Goods.Good good, Hands hands, Terrain.Cell here, Job? job, Entity? home = null)
    {
        var place = Goods.GoodKinds.IsTool(good) && hands.ToolHome != 0 ? hands.ToolHome : job?.Workplace ?? 0;
        var into = _world.TryGet<Building>(new(place), out var building)
            && (Goods.GoodKinds.IsTool(good) || (building.Kind.Gathers == good && (home is null || building.Role != Role.Wood)))
            && Storage.Room(_world, new(place), good) > 0
            && _ways.CanReach(_world, here, building.Entrance)
                ? new Entity(place)
                : home ?? Board(person).PlaceFor(good, here, Crews.SiteOf(_world, person)?.Id ?? 0) ?? default;
        var errand = new Errand(ErrandKind.Haul, into.Id, 0, good, hands.Holds(good));
        _ledger.Add(errand, hands);
        return errand;
    }
}
