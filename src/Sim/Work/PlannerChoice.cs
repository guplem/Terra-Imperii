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
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Hunting;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>Which work comes next for a person with no errand.</summary>
internal sealed partial class Planner
{
    private Errand? Choose(Entity person)
    {
        var at = _world.Get<Position>(person);
        var here = Cell.Of(at);
        var hands = _world.Get<Hands>(person);
        var hasJob = _world.TryGet<Job>(person, out var job);
        if (hands.Load == Good.None && hands.ToolHome != 0 && hands.ToolHome != job?.Workplace && !HasSpade(hands))
        {
            // Each tool goes back to its own workplace before the next job.
            return Bring(person, hands.Tool, hands, here, job);
        }
        if (hands.Load == Good.None && hands.Tool == Good.None && Belongings.Next(_world, _ways, _ledger, person) is { } things)
        {
            _world.Remove<Waits>(person);
            return things;
        }
        var isAtSite = Crews.SiteOf(_world, person) is not null;
        if (isAtSite && hands.Load == Good.None)
        {
            if (hands.Tool == Good.None && Keepers.HomeOf(_world, person) is { } home && Pantry.IsInNeed(_world, home) && ForTheHome(person) is { } first)
            {
                _world.Remove<Waits>(person);
                return first;
            }
            return CrewPlan.Next(_world, _ways, Board(person), person, at, job!) is { } next && !_walks.IsForNothing(person, next) ? next : HomeWith(person, hands, here, job);
        }
        if (hasJob && !isAtSite && hands.Load == Good.None && BeforeTheWork(person, job!, hands, here) is { } goods)
        {
            _world.Remove<Waits>(person);
            return goods;
        }
        var own = hasJob && !isAtSite && (SellWork.Find(_world, person, job!, hands) ?? _own.Find(person, job!)) is { } found && !_walks.IsForNothing(person, found) ? found : null;
        if (hands.Load != Good.None)
        {
            // A farmer or a gatherer fills the hands before the way back. Fresh food goes to the store, so that all homes get some.
            var home = GoodKinds.Of(hands.Load).IsFresh && !IsForTheTable(person, hands.Load, job) ? null : Pantry.OwnHome(_world, person, hands.Load);
            // The family would pay for it, so it goes to the store where they buy.
            home = home is { } family && _terms.Buys(family, hands.Load) && !Money.Sales.HasBought(_world, person) ? null : home;
            return own?.Kind is ErrandKind.Harvest or ErrandKind.Gather or ErrandKind.Hunt || (own?.Kind == ErrandKind.Train && !IsCalledHome(person)) ? own : Bring(person, hands.Load, hands, here, job, home);
        }
        if (own != null)
        {
            _world.Remove<Waits>(person);
            return own;
        }
        if (HomeWith(person, hands, here, job) is { } walk)
        {
            return walk;
        }
        if (!hasJob)
        {
            // Nobody carries for a place where they do not work. A new city has no pick, and somebody makes the first one.
            return Board(person).FirstPick(person);
        }
        if (Storage.IsStore(_world, new(job!.Workplace)))
        {
            return Board(person).Best(person, at, job);
        }
        if (!_world.TryGet<Waits>(person, out var waits) || waits.Site != job.Workplace)
        {
            // Who came alone goes to other work after a while: see `HireSystem`.
            _world.Set(person, new Waits(job.Workplace, _world.Now));
        }
        return null;
    }

    // A child carries only for the own home. A load that stays in the hands goes to a store, as for everybody.
    private Errand? ChildErrand(Entity person)
    {
        var hands = _world.Get<Hands>(person);
        return hands.Load != Good.None || hands.Tool != Good.None ? Choose(person)
            : _world.TryGet<Resident>(person, out var home) && _world.Has<Household>(new(home.Home)) ? Board(person).ForOwnHome(person, new(home.Home), ChildWork.Range)
            : null;
    }

    // The own home comes first while somebody there has no meal, or no wood in the winter. Then who works at a place brings what
    // it needs: the tool, what stops the work, and a full load before the shelf is empty.
    private Errand? BeforeTheWork(Entity person, Job job, Hands hands, Cell here)
    {
        if (Keepers.HomeOf(_world, person) is { } home && Pantry.IsInNeed(_world, home) && ForTheHome(person) is { } first)
        {
            if (hands.Tool == Good.None)
            {
                return first;
            }
            return Bring(person, hands.Tool, hands, here, job);
        }
        return ForTheWorkplace(person, job, hands);
    }

    // Who practices has the spear in the hand. It goes back to the rack before the walk for the family.
    private bool IsCalledHome(Entity person) => Keepers.HomeOf(_world, person) is { } home && Pantry.IsInNeed(_world, home)
        && _homes.Find(person) is { } walk && !_walks.IsForNothing(person, walk);

    // The people of a store have an order of their own.
    private Errand? ForTheWorkplace(Entity person, Job job, Hands hands)
    {
        var place = new Entity(job.Workplace);
        if (!_world.TryGet<Building>(place, out var building) || !Storage.IsReady(_world, place) || Storage.IsStore(_world, place)
            || !GoodKinds.All.Any(good => TaskBoard.Lacks(_world, _ledger, place, good))
            || !_ways.CanReach(_world, Cell.Of(_world.Get<Position>(person)), Reach.Goal(_world, place)))
        {
            return null;
        }
        // An order of a square waits for each single unit.
        var goesOn = (building.Kind.Recipes.Count == 0 && building.Role != Role.Square) || (AskRules.Now(_world, place) is { } recipe && Storage.HasMaterials(_world, place, recipe) && !WorkFire.LacksWood(_world, place));
        if (goesOn && building.Role == Role.School && Schools.Pupils(_world, place).Count > 0)
        {
            // Nobody leaves a class that waits for the next lesson.
            return null;
        }
        var board = Board(person);

        // Whoever holds a tool has one. Else this person would fetch one for a colleague who goes too.
        return (hands.Tool == Good.None ? board.ForOwn(person, place, isEarly: false, withTools: true, IsForNothing) : null)
            ?? board.ForOwn(person, place, isEarly: goesOn, withTools: false, IsForNothing);

        bool IsForNothing(Errand walk) => _walks.IsForNothing(person, walk);
    }

    // The tool goes home, and then the own home gets what it lacks.
    private Errand? HomeWith(Entity person, Hands hands, Cell here, Job? job) =>
        hands.Tool != Good.None ? Bring(person, hands.Tool, hands, here, job) : ForTheHome(person);

    // A drink can end the walk with the berries for the own table. The keeper of a hungry home still brings them there.
    private bool IsForTheTable(Entity person, Good load, Job? job) =>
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
}
