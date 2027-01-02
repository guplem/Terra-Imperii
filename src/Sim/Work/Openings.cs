using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;
using Terra.Sim.Knowledge;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>A workplace with its people: a ready building, or a site.</summary>
internal sealed class Workplace(Entity entity, Building building, List<Entity> workers, Lazy<SupplyLevel> supply)
{
    public Entity Entity => entity;

    public Building Building => building;

    public List<Entity> Workers => workers;

    public Importance Importance { get; init; }

    /// <summary>To count what the city has takes time, and most of the time all jobs are full and nobody asks.</summary>
    public SupplyLevel Supply => supply.Value;

    /// <summary>The jobs that people take on their own.</summary>
    public int Jobs => Math.Min(Places, Wanted);

    /// <summary>For a store that sells: its first worker does not carry.</summary>
    public int Sellers { get; init; }

    /// <summary>The people of a store who carry.</summary>
    public int Carriers => IsStore ? Math.Max(0, Workers.Count - Sellers) : 0;

    /// <summary>All jobs of the place.</summary>
    public required int Places { get; init; }

    /// <summary>For a store: goods wait for it for too long.</summary>
    public bool IsLate { get; init; }

    /// <summary>For a store and a square: the people that the city wants there.</summary>
    public int Wanted { get; init; } = int.MaxValue;

    /// <summary>People build here or take the building down. It is not a workplace of its role yet.</summary>
    public bool IsSite { get; init; }

    /// <summary>The city cannot pay all, so only the wanted people stay at a site.</summary>
    public bool IsShortOfPay { get; init; }

    /// <summary>The place in the line of the sites. The one that the player chose comes first, and then the oldest one.</summary>
    public int Turn { get; init; }

    public bool IsFirstSite { get; init; }

    public bool IsStore => Building.Role == Role.Store && !IsSite;

    /// <summary>A tool bench or a square. Its work ends with the tool or the order, so somebody with no usual job does it, as at a site.</summary>
    public bool IsBench => Building.Role is Role.Tools or Role.Square && !IsSite;

    public bool IsShort => Supply == SupplyLevel.Low;

    public bool IsUrgent => !IsSite && IsShort && Work.Supply.UrgencyOf(Building.Role) != Urgency.None;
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

        /// <summary>For somebody who is free: the player said that this work matters most. Only hunger and cold come before it.</summary>
        First,

        /// <summary>A place is full, or goods lie on the ground for long, and nobody works in a store.</summary>
        FirstCarrier,
        FirstHand,

        /// <summary>More cutters while the homes have no wood for the winter.</summary>
        Cold,

        /// <summary>For a move from another job: the later people of a work that matters most. Each other work keeps its first person.</summary>
        Chosen,
        Wanted,
        Usual,

        /// <summary>To build. Its people have no other work.</summary>
        Site,
        Last,

        /// <summary>The player said that it matters least, so it gets the hands that nobody else wants.</summary>
        Least,
    }

    private readonly World _world;
    private readonly int _city;
    private readonly Woods _woods;
    private readonly Foraging _foraging;
    private readonly HuntPlan _hunting;
    private readonly List<Workplace> _all = [];
    private readonly Dictionary<int, bool> _hasWork = [];
    private readonly Dictionary<int, int> _pay = [];
    private readonly FreeGoods _goods;
    private readonly Lazy<bool> _lacksFuel;
    private readonly Lazy<bool> _lacksCutters;
    private readonly Lazy<bool> _isHungry;

    /// <summary>A site waits for wood.</summary>
    private readonly Lazy<bool> _lacksLogs;

    public Openings(World world, int city, Woods woods, Foraging foraging, HuntPlan hunting, IReadOnlyList<(Entity Site, int People)> sites)
    {
        (_world, _city, _woods, _foraging, _hunting, _goods) = (world, city, woods, foraging, hunting, new(world, city));
        _lacksFuel = new(() => Homes.Pantry.MissingFuel(world, city) > 0);
        (_isHungry, _lacksLogs) = (new(() => Supply.IsHungry(world, city)), new(() => Supply.Spare(world, city, Good.Wood) < 0));
        _lacksCutters = new(() => _lacksFuel.Value && _all.Any(place => place.Building.Role == Role.Wood && place.IsUrgent && place.Workers.Count < place.Jobs && HasWork(place)));
        var workers = new Dictionary<int, List<Entity>>();
        foreach (var (person, job) in world.All<Job>())
        {
            if (!workers.TryGetValue(job.Workplace, out var all))
            {
                workers[job.Workplace] = all = [];
            }
            all.Add(person);
        }
        var known = new Dictionary<BuildingType, (Lazy<SupplyLevel> Supply, Importance Importance)>();
        foreach (var (entity, building) in Ownership.All<Building>(world, city))
        {
            var jobs = Money.Shops.Jobs(world, entity);
            if (jobs == 0 || !Storage.IsReady(world, entity))
            {
                continue;
            }
            if (!known.TryGetValue(building.Type, out var now))
            {
                known[building.Type] = now = (new(() => Supply.Of(world, city, building.Type)), Supply.ImportanceNow(world, city, building.Type));
            }
            _all.Add(new(entity, building, workers.GetValueOrDefault(entity.Id) ?? [], now.Supply)
            {
                Places = building.Role != Role.Tools || AskRules.HasWork(world, entity) ? jobs : 0,
                Importance = now.Importance,
                Wanted = building.Role == Role.Store ? StoreWork.Wanted(world, entity) : building.Role == Role.Square ? Deals.SquareWork.Wanted(world, entity) : int.MaxValue,
                IsLate = building.Role == Role.Store && StoreWork.IsLate(world, entity),
                Sellers = world.Has<Money.Selling>(entity) ? 1 : 0,
            });
        }

        // With a nearly empty chest, the daily work comes first. Each site keeps one person, so none of them stops.
        var most = Money.CoinRules.Of(world, city) is { Percent: < 100 } ? 1 : Construction.MostBuilders;
        foreach (var ((site, wanted), turn) in sites.Select((item, turn) => (item, turn)))
        {
            _all.Add(new(site, world.Get<Building>(site), workers.GetValueOrDefault(site.Id) ?? [], new(SupplyLevel.Fine))
            {
                Places = Crews.Places(world, site),
                Importance = Importance.Normal,
                Wanted = Math.Min(most, wanted),
                IsSite = true,
                IsShortOfPay = most == 1,
                Turn = turn,
                IsFirstSite = world.Has<FirstSite>(site),
            });
        }
    }

    /// <summary>The next person there helps with something urgent.</summary>
    public bool IsUrgent(Workplace place) => place.IsUrgent && RankOf(place, place.Workers.Count) <= Rank.Food;

    /// <summary>The people who work in the stores.</summary>
    public int Carriers => _all.Sum(place => place.Carriers);

    /// <summary>The people who work at the sites and at the tool benches.</summary>
    public int Builders => _all.Sum(place => place.IsSite || place.IsBench ? place.Workers.Count : 0);

    /// <summary>The people who are too many: another store needs the carriers now, or no tool is missing and no order waits any more.</summary>
    public IEnumerable<(Entity Person, Workplace Place)> TooMany() =>
        [.. _all.Where(place => (place.IsStore || place.IsBench || (place.IsShortOfPay && place.Jobs > 0)) && place.Workers.Count > place.Jobs)
            .SelectMany(place => place.Workers.Where(person => !HireSystem.Stays(_world, person))
                .TakeLast(place.Workers.Count - place.Jobs).Select(person => (person, place)))];

    /// <summary>
    /// The workplace that needs the next person most, or null when all are full. Only the first person of all stores may come
    /// from each other job, when goods wait for too long. All others come from a site.
    /// </summary>
    public Workplace? Best(bool isFromJob, bool withOthers, bool withSites, bool fromSites = false) => _all
        .Where(place => place.Workers.Count < place.Jobs && (place.IsSite || place.IsStore || IsAsked(place) || (!(Supply.StopsAtPlenty(place.Building.Type) && place.Supply == SupplyLevel.Plenty) && HasWork(place))) && (place.IsSite || place.IsBench ? withSites : place.IsStore ? (!isFromJob || CallsFromJobs(place) || (fromSites && Builders > 0)) : withOthers || (!isFromJob && IsAsked(place))))
        .OrderBy(place => isFromJob ? RankOf(place, place.Workers.Count) : FreeRankOf(place)).ThenByDescending(PayOf).ThenBy(place => place.Turn).ThenBy(place => place.Workers.Count).ThenBy(place => place.Entity.Id).FirstOrDefault();

    // People look first at the most important work, and then at the pay. The sites have their own order, because the player chose it.
    private int PayOf(Workplace place) => place.IsSite ? 0 : _pay.TryGetValue(place.Entity.Id, out var known) ? known : _pay[place.Entity.Id] = Money.PayRules.Rank(_world, place.Entity, _city);

    // The player asked for goods there. Also in a busy city, a free person goes.
    private bool IsAsked(Workplace place) => !_world.Has<Idled>(place.Entity) && AskRules.IsAskedToBring(_world, place.Entity);

    /// <summary>The places with the usual work of the city, and no sites.</summary>
    public IEnumerable<Workplace> Usual => _all.Where(place => !place.IsSite && !place.IsBench);

    /// <summary>This place has a free job, and the city has a use for it. For a store, its own rules say how many it needs.</summary>
    public bool IsFree(Workplace place) => place.Workers.Count < place.Jobs && !(Supply.StopsAtPlenty(place.Building.Type) && place.Supply == SupplyLevel.Plenty) && (place.IsStore || HasWork(place));

    /// <summary>The coins that a usual day brings there, in steps. Nearly the same pay is the same.</summary>
    public int DayOf(Workplace place) => PayOf(place);

    /// <summary>Nobody can come to this place now.</summary>
    public void Drop(Workplace place) => _all.Remove(place);

    /// <summary>
    /// The workplaces that can give a person to that one, the least useful first. Between two equal ones, nobody walks
    /// for a difference of one person, and nobody leaves an unimportant work for one that needs nobody.
    /// </summary>
    /// <param name="needy">The workplace that needs somebody.</param>
    /// <param name="withBuilders">Many people build, so a site can give one to each other work.</param>
    public IEnumerable<Workplace> LeastUseful(Workplace needy, bool withBuilders)
    {
        var (rank, count, isShunned) = (RankOf(needy, needy.Workers.Count), needy.Workers.Count, BetterPay.IsShunned(_world, _city, needy));
        return _all.Where(place => place.Workers.Count > 0 && place != needy && (!needy.IsBench || place.IsSite) && (!place.IsStore || IsUrgent(needy) || (needy.IsSite && place.Carriers > 1)) && (!needy.IsStore || (place.Workers.Count > 1 && (place.IsSite || CallsFromJobs(needy))))
                && (!place.IsSite || (needy.IsSite ? needy.IsFirstSite : withBuilders || needy.IsBench || needy.IsStore || IsUrgent(needy))))
            .Select(place => (Place: place, Rank: RankOf(place, place.Workers.Count - 1)))
            .Where(item => !(isShunned && BetterPay.IsClearlyLess(_world, _city, needy, item.Place)) && (item.Rank > rank || (needy.IsFirstSite && item.Place.IsSite) || (!needy.IsSite && item.Rank == rank && (item.Place.Importance != Importance.Low || needy.Importance == Importance.Low) && item.Place.Workers.Count - count >= 2 && !BetterPay.IsClearlyLess(_world, _city, needy, item.Place))))
            .OrderByDescending(item => item.Rank).ThenByDescending(item => item.Place.Workers.Count).ThenBy(item => item.Place.Entity.Id)
            .Select(item => item.Place);
    }

    /// <summary>
    /// How useful the job is that comes after this number of people. A move from one job to another compares only these, and
    /// nothing in it changes with the move itself. Else somebody would go to and fro for ever.
    /// </summary>
    private Rank RankOf(Workplace place, int before)
    {
        if (place.IsSite)
        {
            return Rank.Site;
        }
        var usual = UsualRankOf(place, before);
        return place.Importance switch
        {
            // The first drink, the first load that waits for long and the first hand for a good that is short are no choice.
            Importance.Low => (usual == Rank.FirstOfShort && (place.Building.Role != Role.Wood || _lacksLogs.Value)) || (before == 0 && place.Building.Role == Role.Water) || (usual == Rank.FirstCarrier && IsFirstCarrier(place)) ? usual : Rank.Last,
            Importance.High when usual > Rank.Chosen && CanMatter(place) => Rank.Chosen,
            _ => usual,
        };
    }

    /// <summary>
    /// The same for somebody who is free. An important work comes even before the first person of all others, except when the
    /// homes are cold. An unimportant one comes after all others.
    /// </summary>
    private Rank FreeRankOf(Workplace place) => RankOf(place, place.Workers.Count) is var rank && place.Importance == Importance.High && !place.IsSite
            && rank is > Rank.First and <= Rank.Chosen && CanMatter(place) && !_lacksCutters.Value ? Rank.First
        : place.Importance == Importance.Low && rank == Rank.Last ? Rank.Least
        : rank;

    // In a hunger, only the work for the food can matter most. And the city must have a use for more of its good.
    private bool CanMatter(Workplace place) => (!_isHungry.Value || Supply.IsForFood(_world, _city, place.Building.Type)) && (place.IsStore || (HasWork(place) && place.Supply != SupplyLevel.Plenty));

    private Rank UsualRankOf(Workplace place, int before)
    {
        if (place.IsStore)
        {
            // The second one comes after the builders, because a site has nobody else.
            return before <= place.Sellers ? Rank.FirstCarrier : Rank.Last;
        }
        if (place.Supply == SupplyLevel.Plenty || !HasWork(place))
        {
            return Rank.Last;
        }
        // Practice feeds and warms nobody. So it gets only free hands, except when the player wants more of it.
        if (place.Building.Role == Role.Training && place.Importance != Importance.High && !AskRules.IsAsked(_world, place.Entity))
        {
            return Rank.Last;
        }
        var isFirst = before == 0;
        if (place.IsShort && isFirst && _all.All(other => other == place || other.IsSite || other.Building.Role != place.Building.Role || other.Workers.Count == 0 || !HasWork(other)))
        {
            return Rank.FirstOfShort;
        }
        // A wall, a pot, a brick and the hunt can wait, and a cold home cannot. So all cutters come before the first digger.
        if (isFirst && !place.IsShort && place.Building.Role is (Role.Stone or Role.Clay or Role.Blocks or Role.Kiln or Role.Ore or Role.Charcoal or Role.Smelter or Role.Potter or Role.Hunt) && _lacksFuel.Value)
        {
            return Rank.Usual;
        }
        return place.IsShort && Supply.MakesFood(_world, _city, place.Building.Type) ? Rank.Food
            : isFirst ? Rank.FirstHand
            : place.IsShort ? (place.Building.Role == Role.Wood && _lacksFuel.Value ? Rank.Cold : Rank.Wanted)
            : Rank.Usual;
    }

    // Only the first person of all stores leaves another job for it.
    private bool CallsFromJobs(Workplace store) => store.Carriers == 0 && IsFirstCarrier(store);

    private bool IsFirstCarrier(Workplace store) => store.IsLate && _all.All(other => other == store || other.Carriers == 0);

    // The look at the trees, the plots and the goods takes time, and most of the time all jobs are full.
    private bool HasWork(Workplace place) => _hasWork.TryGetValue(place.Entity.Id, out var known)
        ? known
        : _hasWork[place.Entity.Id] = !_world.Has<Idled>(place.Entity) && WorkGoods.AreThere(_world, place.Entity, _goods) && place.Building.Role switch
        {
            Role.Wood => _woods.HasTree(_world, place.Entity),
            Role.Gather => _foraging.HasSource(_world, place.Entity, WildNeeds.Of(_world, _city)),
            Role.Hunt => _hunting.HasGame(_world, place.Entity),
            Role.Farm => Supply.HasFieldWork(_world, place.Entity),
            Role.School => Schools.HasLessons(_world, place.Entity),

            // While the homes get all the wood, nobody can work at a fire that is out.
            _ => Digging.HasLeft(_world, place.Building) && !WorkFire.WaitsForHomes(_world, place.Entity),
        };
}
