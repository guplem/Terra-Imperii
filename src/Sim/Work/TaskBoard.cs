using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>
/// The walks with goods of one city. Who works at a place brings what it needs (<see cref="ForOwn"/>), and the people of a site
/// bring its goods (<see cref="Crews"/>). The people of a store fill it, and go for a home that is hungry or cold. Nobody else carries.
/// Each tick with a free person makes a new board.
/// </summary>
internal sealed partial class TaskBoard
{
    // All in the cost of a way: 10 for each cell of flat grass.
    // A need is worth a walk across the village: else short chores near the store always win, and a home waits for days.
    private const int NeedFirst = 1_000;
    private const int OwnPlace = 400;

    /// <summary>At a site, more than each way: first the trees, then the work with the goods that are there, and then the next load.</summary>
    private const int NextStep = 1_000_000;

    /// <summary>Who works in a store goes far for a home in need. So the way from the store counts less than the way of the person.</summary>
    private const int StoreRange = 4;
    private const int OldestPile = 400;

    /// <summary>After this time in the open, a pile soon calls louder than each other chore, so that nothing lies there for two days.</summary>
    private const int OldPile = Calendar.TicksPerDay * 3 / 4;
    private const int Forgotten = 4_000;
    private const int FullShelf = 300;
    private const int EmptyStore = 300;
    private const int HalfShelf = 40;

    /// <summary>A store below a number of the player calls for goods, but after the homes.</summary>
    private const int OwnShelf = 400;

    /// <summary>The player asked for these goods. It is louder than a workshop, and not as loud as a hungry or a cold home.</summary>
    private const int Asked = 500;

    /// <summary>Goods go to the store that is farthest from its goal, when it is not much farther than the nearest one.</summary>
    internal const int LowShelf = 300;

    /// <summary>The player asked for the good in this store, so it can be far.</summary>
    private const int OwnShelfFar = 2_000;

    private readonly World _world;
    private readonly Ways _ways;
    private readonly Ledger _ledger;
    private readonly Foraging _foraging;
    private readonly List<Entity>[] _sources = [.. Enumerable.Range(0, GoodKinds.Count).Select(_ => new List<Entity>())];

    // The places that want each good and are no store and no site.
    private readonly List<Entity>[] _wants = [.. Enumerable.Range(0, GoodKinds.Count).Select(_ => new List<Entity>())];
    private readonly List<Entity>?[] _loose = new List<Entity>?[GoodKinds.Count];
    private readonly List<Entity> _stores = [];
    private readonly List<Offer> _offers = [];
    private readonly int _city;
    private List<(Position Middle, int Room)>? _camps;
    private readonly Func<Entity, Good, int> _wishes;
    private int _version = 1;

    public TaskBoard(World world, int city, Ways ways, Ledger ledger, Foraging foraging, Func<Entity, Good, int> wishes)
    {
        (_world, _city, _ways, _ledger, _foraging, _wishes) = (world, city, ways, ledger, foraging, wishes);
        List<(Entity, Good)> needs = [];
        List<(Entity, Good)> extras = [];
        // The logs of a feast burn in the middle of a tick, and nobody else takes them.
        foreach (var (pile, content) in Ownership.All<Pile>(world, city).Where(item => !Pastimes.StageFeast.IsKept(world, item.Entity)))
        {
            _sources[(int)content.Good].Add(pile);
            if (content.Good != Good.Wood || Late(world, pile) > 0 || !GoesToCamp(world.Get<Position>(pile), content.Amount))
            {
                extras.Add((pile, content.Good));
            }
        }
        foreach (var (cart, content) in Ownership.All<Carrier>(world, city))
        {
            if (content.Load != Good.None)
            {
                _sources[(int)content.Load].Add(cart);
                extras.Add((cart, content.Load));
            }
            else if (Rests.IsAstray(world, ways, cart, content))
            {
                _offers.Add(new(ErrandKind.Park, Good.None) { From = cart, To = new(content.Home) });
            }
        }
        foreach (var (building, _) in Ownership.All<Stock>(world, city))
        {
            Read(building, needs, extras);
        }
        foreach (var (site, _) in Ownership.All<Site>(world, city))
        {
            _offers.Add(new(ErrandKind.Build, Good.None) { To = site, Site = site.Id });
        }
        foreach (var (old, _) in Ownership.All<Demolition>(world, city))
        {
            _offers.Add(new(ErrandKind.Demolish, Good.None) { To = old, Site = old.Id });
        }
        foreach (var (tree, felling) in world.All<Felling>().Where(item => Ownership.Of(world, new(item.Component.Site)) == city))
        {
            _offers.Add(new(ErrandKind.Chop, Good.None) { To = tree, Site = felling.Site });
        }
        foreach (var (into, good) in needs)
        {
            _offers.Add(new(ErrandKind.Haul, good) { To = into, Site = world.Has<Site>(into) ? into.Id : 0, IsNeed = true, IsForStore = Storage.IsStore(world, into), Asked = AskRules.LeftToBring(world, into, good) });
        }
        FromTheLand(needs);
        foreach (var (from, good) in extras)
        {
            var isStore = Storage.IsStore(world, from);
            _offers.Add(new(ErrandKind.Haul, good) { From = from, Keeps = isStore ? Storage.Limit(world, from, good) : 0 });
            if (!isStore)
            {
                (_loose[(int)good] ??= []).Add(from);
            }
        }
        AddGoals();
    }

    /// <summary>
    /// The best errand for a person of a store or of a site with empty hands, or null. The people of a store go first for a
    /// home in need, then for the own store, and then for what is near it. The people of a site do only the work of this site.
    /// </summary>
    public Errand? Best(Entity person, Position at, Job job)
    {
        var here = Cell.Of(at);
        var own = job.Workplace;
        var (isAdult, strength) = (Body.IsAdult(_world.Get<Citizen>(person), _world.Now), Body.MostWeight(_world.Get<Citizen>(person), _world.Now));
        var site = Crews.IsSite(_world, new(own)) ? own : 0;
        var home = site == 0 ? Reach(new(own)) : (Cell?)null;
        while (true)
        {
            Offer? best = null;
            var bestScore = int.MaxValue;
            foreach (var offer in _offers)
            {
                if (offer.Site != site || (offer.ForStore != 0 && offer.ForStore != own))
                {
                    continue;
                }
                Prepare(offer);
                if (!offer.IsOpen || (offer.Kind == ErrandKind.Park && !isAdult) || (offer.IsForMorning && Apart(here, offer.Start) > AtTheSource)
                    || (home is { } door && IsForNearer(offer, own, door)))
                {
                    continue;
                }
                var score = Apart(here, offer.Start) + offer.Base + (offer.Kind == ErrandKind.Haul && GoodKinds.Of(offer.Good).Weight > strength ? TooHeavy : 0);
                if (site != 0)
                {
                    score -= offer.Kind == ErrandKind.Chop ? 2 * NextStep : offer.Kind is ErrandKind.Build or ErrandKind.Demolish ? NextStep : 0;
                }
                if (home != null)
                {
                    score += offer.To.Id == own || offer.From.Id == own ? -OwnPlace : Apart(home.Value, offer.Start) / StoreRange;
                    score -= Turn(offer, own);
                }
                if (score < bestScore && _ways.CanReach(_world, here, offer.Start))
                {
                    (best, bestScore) = (offer, score);
                }
            }
            if (best == null)
            {
                return isAdult && site == 0 ? FirstPick(person) : null;
            }
            if (Accept(best, person) is { } errand)
            {
                return errand;
            }
        }
    }

    /// <summary>The place for goods that are already in the hands: the own site, someone who needs them, then a store.</summary>
    /// <param name="good">The good.</param>
    /// <param name="units">What the hands hold.</param>
    /// <param name="here">Where the person stands.</param>
    /// <param name="site">The site where the person works, or 0. Nobody brings goods to another one.</param>
    public Entity? PlaceFor(Good good, int units, Cell here, int site = 0)
    {
        if (site != 0 && _ledger.Room(new(site), good) > 0 && _ways.CanReach(_world, here, Reach(new(site))))
        {
            return new(site);
        }
        Entity? best = null;
        var bestScore = int.MaxValue;
        void See(Entity into, int bonus)
        {
            var goal = Reach(into);
            var score = Apart(here, goal) - bonus;
            if (score < bestScore && _ledger.Room(into, good) > 0 && _ways.CanReach(_world, here, goal))
            {
                (best, bestScore) = (into, score);
            }
        }
        foreach (var store in _stores)
        {
            // Less than for a home, because it comes first.
            See(store, Math.Min(OwnShelf, Call(store, good)));
        }
        if (best != null && GoodKinds.Of(good).IsFresh)
        {
            // The player reads that the berries go to the store. From there, all homes get some.
            return best;
        }
        foreach (var place in _wants[(int)good])
        {
            if (TakesAll(place, good, units))
            {
                See(place, NeedFirst + Pantry.Hurry(_world, place, good));
            }
        }
        return best;
    }

    // The errands of one tick change what is left, so each offer looks again before a person sees it.
    private void Prepare(Offer offer)
    {
        if (offer.Version == _version)
        {
            return;
        }
        offer.Version = _version;
        if (offer.Kind is ErrandKind.Build or ErrandKind.Demolish)
        {
            // Only the people of the site see it, so it needs no other limit.
            offer.IsOpen = offer.Kind == ErrandKind.Demolish || Construction.CanBuild(_world, offer.To);
            offer.Start = Reach(offer.To);
            return;
        }
        if (offer.Kind == ErrandKind.Gather)
        {
            offer.IsOpen = _ledger.Claims(offer.To.Id) == 0;
            return;
        }
        if (offer.Kind == ErrandKind.Chop)
        {
            offer.IsOpen = _ledger.Claims(offer.To.Id) == 0;
            offer.Start = Reach(offer.To);
            return;
        }
        if (offer.Kind == ErrandKind.Park)
        {
            // Only for somebody with nothing better to do.
            offer.IsOpen = _ledger.Claims(offer.From.Id) == 0 && Rests.CanPark(_world, _ways, offer.From);
            offer.Start = Cell.Of(_world.Get<Carrier>(offer.From).Poles);
            return;
        }
        // Most offers stay as they were: look for a partner only when the last one is used up.
        if (offer.IsOpen && IsWorth(offer, offer.From, offer.Start))
        {
            return;
        }
        offer.IsOpen = false;
        if (offer.WasClosed)
        {
            return;
        }
        if (offer.ForStore != 0 ? FindLoose(offer) : offer.IsNeed ? FindSource(offer) : FindStore(offer))
        {
            offer.IsOpen = true;
            return;
        }
        offer.WasClosed = true;
    }

    private bool FindSource(Offer offer)
    {
        if (Room(offer) <= 0)
        {
            return false;
        }
        var goal = Reach(offer.To);
        var best = int.MaxValue;
        foreach (var source in _sources[(int)offer.Good])
        {
            var start = Reach(source);
            // An old pile goes first, also when the shelf of the store is nearer. Else it lies there for ever.
            var apart = Apart(start, goal) - Late(_world, source);
            if (apart < best && source != offer.To && IsWorth(offer, source, start) && _ways.CanReach(_world, start, goal))
            {
                (best, offer.From, offer.Start) = (apart, source, start);
            }
        }
        offer.IsForMorning = offer.IsForStore && best != int.MaxValue && !LongHaul.IsTime(_world, offer.Start, goal, offer.To);

        // The length of the delivery hardly counts: else a far place loses against each small chore, for ever.
        offer.Base = (best / 10) - (offer.Asked > 0 ? NeedFirst + Asked
            : offer.IsForStore ? OwnShelf + (LowShelf * Room(offer) / Math.Max(1, StoreNeeds.Least(_world, offer.To, offer.Good)))
            : NeedFirst + Pantry.Hurry(_world, offer.To, offer.Good));
        return best != int.MaxValue;
    }

    private bool FindStore(Offer offer)
    {
        if (Available(offer, offer.From) <= 0)
        {
            return false;
        }
        offer.Start = Reach(offer.From);
        var best = int.MaxValue;
        foreach (var store in _stores)
        {
            var goal = Reach(store);
            var apart = Apart(offer.Start, goal) - Call(store, offer.Good);
            if (apart < best && !(offer.Keeps > 0 && StoreNeeds.IsLong(offer.Start, goal)) && _ledger.Room(store, offer.Good) > 0 && _ways.CanReach(_world, offer.Start, goal))
            {
                (best, offer.To) = (apart, store);
            }
        }
        // The way to the store is not a reason to leave goods behind: only the way to the goods counts.
        if (best == int.MaxValue)
        {
            return false;
        }
        var stored = _world.Get<Stock>(offer.To).Held[offer.Good];
        offer.Base = -Hurry(offer.From, offer.Good)
            - (EmptyStore * Math.Max(0, HalfShelf - stored) / HalfShelf);
        return true;
    }

    private Errand? Accept(Offer offer, Entity person)
    {
        _version++;
        if (offer.Kind == ErrandKind.Park)
        {
            return Promise(new(ErrandKind.Park, offer.To.Id, By: offer.From.Id), person);
        }
        if (IsDitch(offer))
        {
            return Promise(Digging(offer, person), person);
        }
        if (offer.Kind != ErrandKind.Haul)
        {
            return Promise(new(offer.Kind, offer.To.Id), person);
        }
        var lift = Hands.Empty.Room(offer.Good, Body.MostWeight(_world.Get<Citizen>(person), _world.Now));
        var most = Math.Min(Available(offer, offer.From), Room(offer));
        var haul = new Errand(ErrandKind.Haul, offer.To.Id, offer.From.Id, offer.Good, Math.Min(lift, most));
        return haul.Amount <= 0 ? null
            : Promise(Haulage.ByCart(_world, _ways, person, haul, most, cart => _ledger.Claims(cart.Id) == 0) ?? haul, person);
    }

    private void Read(Entity building, List<(Entity, Good)> needs, List<(Entity, Good)> extras)
    {
        var isStore = Storage.IsStore(_world, building);
        if (isStore)
        {
            _stores.Add(building);
        }
        var kind = _world.Get<Building>(building).Kind;
        var held = _world.Get<Stock>(building).Held;
        if (kind.NeedsTool && Storage.IsReady(_world, building) && _ledger.OldTools(building) is { Amount: > 0 } old)
        {
            _offers.Add(new(ErrandKind.Haul, old.Tool) { From = building, Keeps = _ledger.Available(building, old.Tool) - old.Amount });
        }
        var hasAsks = _world.Has<AskList>(building);

        // Who works at a place brings what it needs (`ForOwn`). A home in need and the animals of a stable have nobody else.
        var isSite = _world.Has<Site>(building);
        var isForOthers = isStore || isSite || Money.Shops.Jobs(_world, building) == 0;
        foreach (var good in GoodKinds.All)
        {
            var isNeeded = Storage.Wants(_world, building, good) || (isStore && StoreNeeds.Calls(_world, building, good));
            if (isNeeded && !isStore && !isSite)
            {
                _wants[(int)good].Add(building);
            }
            if (isForOthers && ((isNeeded && !Keepers.Brings(_world, building, good)) || (hasAsks && AskRules.LeftToBring(_world, building, good) > 0)))
            {
                needs.Add((building, good));
            }
            if (isStore && held[good] > Storage.Limit(_world, building, good))
            {
                // The player wants less of it here, so the rest goes to another store.
                extras.Add((building, good));
            }
            if ((isStore || !isNeeded) && held[good] > 0 && Storage.Offers(_world, building, good))
            {
                _sources[(int)good].Add(building);
                if (!isStore && !Storage.IsOnTable(kind, good) && (GoodKinds.Of(good).Stored || GoodKinds.IsArm(good)))
                {
                    extras.Add((building, good));
                }
            }
        }
    }

    private Cell Reach(Entity target) => Actions.Reach.Goal(_world, target);

    // The cost of a straight way over flat grass.
    private static int Apart(Cell a, Cell b) => CostMap.Straight(a, b);
}
