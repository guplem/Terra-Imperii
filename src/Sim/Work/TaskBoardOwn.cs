using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>Who works at a place brings what the place needs. This comes before the work of all other places.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>To take a load and to put it down, in the cost of a way.</summary>
    private const int Handling = 100;

    /// <summary>The place asks for the good, or the player asked for it there, and nobody brings all of it yet.</summary>
    public static bool Lacks(World world, Ledger ledger, Entity place, Good good) =>
        (Storage.Wants(world, place, good) || AskRules.LeftToBring(world, place, good) > 0) && ledger.Room(place, good) > 0;

    /// <summary>
    /// The next load for the own workplace, or null. The good that stops the next batch comes first, and then the one that is
    /// gone soonest. A place with a full load is better than a nearer one with a single unit.
    /// </summary>
    /// <param name="person">Somebody who works there, with no load in the hands.</param>
    /// <param name="own">The workplace.</param>
    /// <param name="isEarly">The work can still go on. So a good that is still there is only worth a walk for full hands.</param>
    /// <param name="withTools">Only the tools of the place. Without it, only the other goods.</param>
    /// <param name="isForNothing">The person would turn back from this walk.</param>
    public Errand? ForOwn(Entity person, Entity own, bool isEarly, bool withTools, Func<Errand, bool> isForNothing)
    {
        var (here, goal) = (Cell.Of(_world.Get<Position>(person)), Reach(own));
        var most = Body.MostWeight(_world.Get<Citizen>(person), _world.Now);
        Errand? best = null;
        var least = (Batches: int.MaxValue, Way: long.MaxValue);
        foreach (var good in GoodKinds.All)
        {
            if (GoodKinds.IsTool(good) != withTools || !Lacks(_world, _ledger, own, good))
            {
                continue;
            }
            var (room, full) = (_ledger.Room(own, good), Math.Min(Hands.Empty.Room(good, most), Storage.Limit(_world, own, good)));
            var batches = BatchesOf(own, good);
            foreach (var source in _sources[(int)good])
            {
                var units = Math.Min(full, Math.Min(room, Left(source, own, good)));
                if (units <= 0 || source == own || (isEarly && batches > 0 && units < full))
                {
                    continue;
                }
                // An old pile goes first, also when the shelf of the store is nearer. Else it lies there for ever.
                var start = Reach(source);
                var score = (batches, ((long)(Apart(here, start) + Apart(start, goal) + Handling) * full / units) - Late(_world, source));
                if (score.CompareTo(least) < 0 && _ways.CanReach(_world, here, start) && _ways.CanReach(_world, start, goal)
                    && new Errand(ErrandKind.Haul, own.Id, source.Id, good, units) is var walk && !isForNothing(walk))
                {
                    (best, least) = (walk, score);
                }
            }
        }
        if (best is null)
        {
            return null;
        }
        _version++;
        var all = Math.Min(_ledger.Room(own, best.Good), Left(new(best.From), own, best.Good));
        return Promise(Haulage.ByCart(_world, _ways, person, best, all, cart => _ledger.Claims(cart.Id) == 0) ?? best, person);
    }

    /// <summary>A small load for the own home, from a place near it, or null. Children do this.</summary>
    public Errand? ForOwnHome(Entity child, Entity home, int range)
    {
        var (at, here) = (_world.Get<Position>(home), Cell.Of(_world.Get<Position>(child)));
        var most = Body.MostWeight(_world.Get<Citizen>(child), _world.Now);
        Errand? best = null;
        var least = int.MaxValue;
        foreach (var good in GoodKinds.All)
        {
            if (!Lacks(_world, _ledger, home, good))
            {
                continue;
            }
            foreach (var source in _sources[(int)good])
            {
                var (units, way) = (Math.Min(Hands.Empty.Room(good, most), Math.Min(_ledger.Room(home, good), Left(source, home, good))), Apart(here, Reach(source)));
                if (units > 0 && way < least && Actions.Reach.Near(at, _world.Get<Position>(source), range) && _ways.CanReach(_world, here, Reach(source)) && _ways.CanReach(_world, Reach(source), Reach(home)))
                {
                    (best, least) = (new(ErrandKind.Haul, home.Id, source.Id, good, units), way);
                }
            }
        }
        _version++;
        return best is null ? null : Promise(best, child);
    }

    // What this place can give to a workplace.
    private int Left(Entity from, Entity own, Good good) => IsTable(from, good) ? 0
        : _ledger.Available(from, good) - (IsTable(own, good) && Storage.IsStore(_world, from) ? ShelfRules.OwnLeast(_world, from, good) : 0);

    // For so many batches the good lasts, with what is on the way. A log is no part of a batch, and a fire that burns needs none yet.
    private int BatchesOf(Entity place, Good good)
    {
        var held = Storage.Held(_world, place, good) + _ledger.Coming(place, good);
        return _world.Get<Building>(place).Kind.In[good] is > 0 and var each ? held / each : held + (good == Good.Wood && Hearth.IsLit(_world, place) ? 1 : 0);
    }
}
