using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>A ready workplace with its people.</summary>
internal sealed class Workplace(Entity entity, Building building, List<Entity> workers, Lazy<SupplyLevel> supply)
{
    public Entity Entity => entity;

    public Building Building => building;

    public List<Entity> Workers => workers;

    public Effort Effort { get; init; }

    /// <summary>To count what the city has takes time, and most of the time all jobs are full and nobody asks.</summary>
    public SupplyLevel Supply => supply.Value;

    /// <summary>The jobs that people take on their own.</summary>
    public int Jobs => Effort == Effort.Less ? 1 : Building.Kind.Jobs;

    public bool IsShort => Supply == SupplyLevel.Low && Effort != Effort.Less;

    public bool IsUrgent => IsShort && Work.Supply.UrgencyOf(Building.Role) != Urgency.None;
}

/// <summary>The jobs of one city, and which of them helps most now.</summary>
internal sealed class Openings
{
    /// <summary>
    /// The order of the jobs. A single person makes the largest difference, so each kind of work gets one before
    /// another kind gets its third. Only hunger comes first.
    /// </summary>
    private enum Rank
    {
        FirstOfShort,
        Food,
        FirstHand,
        Wanted,
        Usual,
        Last,
    }

    private readonly World _world;
    private readonly int _city;
    private readonly Woods _woods;
    private readonly Foraging _foraging;
    private readonly List<Workplace> _all = [];
    private readonly Dictionary<int, bool> _hasWork = [];

    public Openings(World world, int city, Woods woods, Foraging foraging)
    {
        (_world, _city, _woods, _foraging) = (world, city, woods, foraging);
        var workers = new Dictionary<int, List<Entity>>();
        foreach (var (person, job) in world.All<Job>())
        {
            if (!workers.TryGetValue(job.Workplace, out var all))
            {
                workers[job.Workplace] = all = [];
            }
            all.Add(person);
        }
        var known = new Dictionary<BuildingType, (Lazy<SupplyLevel> Supply, Effort Effort)>();
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Jobs == 0 || !Storage.IsReady(world, entity))
            {
                continue;
            }
            if (!known.TryGetValue(building.Type, out var now))
            {
                known[building.Type] = now = (new(() => Supply.Of(world, city, building.Type)), Supply.EffortNow(world, city, building.Type));
            }
            _all.Add(new(entity, building, workers.GetValueOrDefault(entity.Id) ?? [], now.Supply)
            {
                Effort = now.Effort,
            });
        }
    }

    /// <summary>The next person there helps with something urgent.</summary>
    public bool IsUrgent(Workplace place) => place.IsUrgent && RankOf(place, place.Workers.Count) <= Rank.Food;

    /// <summary>The people who are too many after the player chose less of this work.</summary>
    public IEnumerable<(Entity Person, Workplace Place)> TooMany() =>
        [.. _all.Where(place => place.Effort == Effort.Less && place.Workers.Count > place.Jobs)
            .SelectMany(place => place.Workers.Where(person => !HireSystem.Stays(_world, person))
                .TakeLast(place.Workers.Count - place.Jobs).Select(person => (person, place)))];

    /// <summary>The workplace that needs the next person most, or null when all are full.</summary>
    public Workplace? Best() => _all.Where(place => place.Workers.Count < place.Jobs)
        .OrderBy(place => RankOf(place, place.Workers.Count)).ThenBy(place => place.Workers.Count).ThenBy(place => place.Entity.Id).FirstOrDefault();

    /// <summary>
    /// The workplaces that can give a person to that one, the least useful first. Between two equal ones, nobody walks
    /// for a difference of one person.
    /// </summary>
    /// <param name="needy">The workplace that needs somebody.</param>
    /// <param name="isStrict">Leave out the places whose work is as useful as there.</param>
    public IEnumerable<Workplace> LeastUseful(Workplace needy, bool isStrict = false)
    {
        var (rank, count) = (RankOf(needy, needy.Workers.Count), needy.Workers.Count);
        return _all.Where(place => place.Workers.Count > 0 && place != needy)
            .Select(place => (Place: place, Rank: RankOf(place, place.Workers.Count - 1)))
            .Where(item => item.Rank > rank || (!isStrict && item.Rank == rank && item.Place.Workers.Count - count >= 2))
            .OrderByDescending(item => item.Rank).ThenByDescending(item => item.Place.Workers.Count).ThenBy(item => item.Place.Entity.Id)
            .Select(item => item.Place);
    }

    /// <summary>How useful the job is that comes after this number of people.</summary>
    private Rank RankOf(Workplace place, int before)
    {
        if (place.Supply == SupplyLevel.Plenty || !HasWork(place))
        {
            return Rank.Last;
        }
        // Practice feeds and warms nobody. So it gets only free hands, except when the player wants more of it.
        if (place.Building.Role == Role.Training && place.Effort != Effort.More)
        {
            return Rank.Last;
        }
        var isFirst = before == 0;
        if (place.IsShort && isFirst && _all.All(other => other == place || other.Building.Role != place.Building.Role || other.Workers.Count == 0 || !HasWork(other)))
        {
            return Rank.FirstOfShort;
        }
        return place.IsShort && Supply.MakesFood(_world, _city, place.Building.Type) ? Rank.Food
            : isFirst ? Rank.FirstHand
            : place.IsShort || place.Effort == Effort.More ? Rank.Wanted
            : Rank.Usual;
    }

    // The look at the trees and the plots takes time, and most of the time all jobs are full.
    private bool HasWork(Workplace place) => _hasWork.TryGetValue(place.Entity.Id, out var known)
        ? known
        : _hasWork[place.Entity.Id] = place.Building.Role switch
        {
            Role.Wood => _woods.HasTree(_world, place.Entity),
            Role.Gather => _foraging.HasSource(_world, place.Entity, WildNeeds.Of(_world, _city)),
            Role.Farm => Supply.HasFieldWork(_world, place.Entity),
            _ => Digging.HasLeft(_world, place.Building),
        };
}
