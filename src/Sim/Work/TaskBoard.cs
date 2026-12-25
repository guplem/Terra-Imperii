using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>
/// The work that is for everybody in one city: carry goods and build. Each tick with a free person makes a new board.
/// A thing that needs goods asks for them first. Only the goods that nobody needs go to a store.
/// </summary>
internal sealed class TaskBoard
{
    // All in the cost of a way: 10 for each cell of flat grass.
    // A need is worth a walk across the village: else short chores near the store always win, and a site waits for days.
    private const int NeedFirst = 1_000;
    private const int BuildFirst = 900;
    private const int OwnPlace = 400;
    private const int OldestPile = 400;
    private const int OldestSite = 2_000;

    /// <summary>Louder than any age and any way. The player chose this site.</summary>
    private const int FirstOfAll = 20_000;

    /// <summary>After this time in the open, a pile soon calls louder than each other chore, so that nothing lies there for two days.</summary>
    private const int OldPile = Calendar.TicksPerDay * 3 / 4;
    private const int Forgotten = 4_000;
    private const int FullShelf = 300;
    private const int EmptyStore = 300;
    private const int HalfShelf = 40;

    private readonly World _world;
    private readonly Ways _ways;
    private readonly Ledger _ledger;
    private readonly List<Entity>[] _sources = [.. Enumerable.Range(0, GoodKinds.Count).Select(_ => new List<Entity>())];
    private readonly List<Entity> _stores = [];
    private readonly List<Offer> _offers = [];
    private readonly bool _hasFirst;
    private int _version = 1;

    public TaskBoard(World world, int city, Ways ways, Ledger ledger)
    {
        (_world, _ways, _ledger) = (world, ways, ledger);
        _hasFirst = Ownership.All<FirstSite>(world, city).Count > 0;
        List<(Entity, Good)> needs = [];
        List<(Entity, Good)> extras = [];
        foreach (var (pile, content) in Ownership.All<Pile>(world, city))
        {
            _sources[(int)content.Good].Add(pile);
            extras.Add((pile, content.Good));
        }
        foreach (var (cart, content) in Ownership.All<Carrier>(world, city))
        {
            if (content.Load != Good.None)
            {
                _sources[(int)content.Load].Add(cart);
                extras.Add((cart, content.Load));
            }
            else if (!Rests.IsHome(world, cart, content))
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
            _offers.Add(new(ErrandKind.Build, Good.None) { To = site });
        }
        foreach (var (old, _) in Ownership.All<Demolition>(world, city))
        {
            _offers.Add(new(ErrandKind.Demolish, Good.None) { To = old });
        }
        foreach (var (tree, _) in world.All<Felling>().Where(item => Ownership.Of(world, new(item.Component.Site)) == city))
        {
            _offers.Add(new(ErrandKind.Chop, Good.None) { To = tree });
        }
        foreach (var (into, good) in needs)
        {
            _offers.Add(new(ErrandKind.Haul, good) { To = into, IsNeed = true });
        }
        foreach (var (from, good) in extras)
        {
            _offers.Add(new(ErrandKind.Haul, good) { From = from });
        }
    }

    /// <summary>
    /// The best errand for a person with empty hands, or null. A person with a job who waits for work prefers what
    /// helps the own workplace, and then what is near it.
    /// </summary>
    public Errand? Best(Entity person, Position at, Job? job)
    {
        var here = Cell.Of(at);
        var own = job?.Workplace ?? 0;
        var isAdult = Body.IsAdult(_world.Get<Citizen>(person), _world.Now);
        var home = _world.Has<Building>(new(own)) ? Reach(new(own)) : (Cell?)null;
        while (true)
        {
            Offer? best = null;
            var bestScore = int.MaxValue;
            foreach (var offer in _offers)
            {
                Prepare(offer);
                if (!offer.IsOpen || (offer.Kind == ErrandKind.Park && !isAdult))
                {
                    continue;
                }
                var score = Apart(here, offer.Start) + offer.Base;
                if (home != null)
                {
                    score += offer.To.Id == own || offer.From.Id == own ? -OwnPlace : Apart(home.Value, offer.Start);
                }
                if (score < bestScore && _ways.CanReach(_world, here, offer.Start))
                {
                    (best, bestScore) = (offer, score);
                }
            }
            if (best == null)
            {
                return null;
            }
            if (Accept(best, person) is { } errand)
            {
                return errand;
            }
        }
    }

    /// <summary>The place for goods that are already in the hands: someone who needs them, then a store.</summary>
    public Entity? PlaceFor(Good good, Cell here)
    {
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
            See(store, 0);
        }
        foreach (var offer in _offers.Where(offer => offer.IsNeed && offer.Good == good))
        {
            See(offer.To, NeedFirst + (_world.Has<FirstSite>(offer.To) ? FirstOfAll : _hasFirst ? Hurry(offer) : 0));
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
        if (offer.Kind == ErrandKind.Build)
        {
            offer.IsOpen = _ledger.Claims(offer.To.Id) < Construction.MostBuilders && Construction.CanBuild(_world, offer.To);
            (offer.Start, offer.Base) = (Reach(offer.To), -BuildFirst - Patience(offer.To));
            return;
        }
        if (offer.Kind == ErrandKind.Demolish)
        {
            offer.IsOpen = _ledger.Claims(offer.To.Id) < Construction.MostBuilders;
            (offer.Start, offer.Base) = (Reach(offer.To), -BuildFirst - Patience(offer.To));
            return;
        }
        if (offer.Kind == ErrandKind.Chop)
        {
            offer.IsOpen = _ledger.Claims(offer.To.Id) == 0;
            offer.Start = Reach(offer.To);
            offer.Base = -BuildFirst - Patience(new(_world.Get<Felling>(offer.To).Site));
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
        if (offer.IsOpen && _ledger.Room(offer.To, offer.Good) > 0 && _ledger.Available(offer.From, offer.Good) > 0)
        {
            return;
        }
        offer.IsOpen = false;
        if (offer.WasClosed)
        {
            return;
        }
        if (offer.IsNeed ? FindSource(offer) : FindStore(offer))
        {
            offer.IsOpen = true;
            return;
        }
        offer.WasClosed = true;
    }

    private bool FindSource(Offer offer)
    {
        if (_ledger.Room(offer.To, offer.Good) <= 0)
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
            if (apart < best && _ledger.Available(source, offer.Good) > 0 && _ways.CanReach(_world, start, goal))
            {
                (best, offer.From, offer.Start) = (apart, source, start);
            }
        }
        // The length of the delivery hardly counts: else a far site loses against each small chore, for ever.
        offer.Base = (best / 10) - NeedFirst - Patience(offer.To) - Hurry(offer);
        return best != int.MaxValue;
    }

    private bool FindStore(Offer offer)
    {
        if (_ledger.Available(offer.From, offer.Good) <= 0)
        {
            return false;
        }
        offer.Start = Reach(offer.From);
        var best = int.MaxValue;
        foreach (var store in _stores)
        {
            var goal = Reach(store);
            var apart = Apart(offer.Start, goal);
            if (apart < best && _ledger.Room(store, offer.Good) > 0 && _ways.CanReach(_world, offer.Start, goal))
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

    // The wish of the player waits for a hungry or a cold home.
    private int Hurry(Offer offer)
    {
        var hurry = Pantry.Hurry(_world, offer.To, offer.Good);
        return _hasFirst && hurry >= Pantry.Hungry ? hurry + FirstOfAll : hurry;
    }

    // An old site or an old demolition calls louder than a new one.
    private int Patience(Entity into)
    {
        if (_world.Has<FirstSite>(into))
        {
            return FirstOfAll;
        }
        long since = _world.TryGet<Site>(into, out var site) ? site.Since
            : _world.TryGet<Demolition>(into, out var demolition) ? demolition.Since
            : _world.Now;
        return (int)Math.Min(OldestSite, (_world.Now - since) / 3);
    }

    // An old pile or a full shelf calls louder, so a far place is never forgotten.
    private int Hurry(Entity from, Good good)
    {
        if (_world.TryGet<Pile>(from, out var pile))
        {
            return (int)Math.Min(OldestPile, (_world.Now - pile.Since) / 5) + Late(_world, from);
        }
        if (_world.Has<Carrier>(from))
        {
            // It has no age, but nobody leaves a full cart on the road for long.
            return OldestPile;
        }
        var held = _world.Get<Stock>(from).Held[good];
        return held * FullShelf / Math.Max(1, Storage.Limit(_world, from, good));
    }

    /// <summary>How much nearer an old pile seems, in the cost of a way. It is zero for a new pile and for a shelf.</summary>
    internal static int Late(World world, Entity from) =>
        world.TryGet<Pile>(from, out var pile) ? (int)Math.Clamp(world.Now - pile.Since - OldPile, 0, Forgotten) : 0;

    private Errand? Accept(Offer offer, Entity person)
    {
        _version++;
        if (offer.Kind == ErrandKind.Park)
        {
            return Promise(new(ErrandKind.Park, offer.To.Id, By: offer.From.Id), person);
        }
        if (offer.Kind != ErrandKind.Haul)
        {
            return Promise(new(offer.Kind, offer.To.Id), person);
        }
        var lift = Hands.Empty.Room(offer.Good, Body.MostWeight(_world.Get<Citizen>(person), _world.Now));
        var most = Math.Min(_ledger.Available(offer.From, offer.Good), _ledger.Room(offer.To, offer.Good));
        var haul = new Errand(ErrandKind.Haul, offer.To.Id, offer.From.Id, offer.Good, Math.Min(lift, most));
        return haul.Amount <= 0 ? null
            : Promise(Haulage.ByCart(_world, _ways, person, haul, most, cart => _ledger.Claims(cart.Id) == 0) ?? haul, person);
    }

    private Errand Promise(Errand errand, Entity person)
    {
        _ledger.Add(errand, _world.Get<Hands>(person));
        return errand;
    }

    private void Read(Entity building, List<(Entity, Good)> needs, List<(Entity, Good)> extras)
    {
        var isStore = Storage.IsStore(_world, building);
        if (isStore)
        {
            _stores.Add(building);
        }
        var held = _world.Get<Stock>(building).Held;
        foreach (var good in GoodKinds.All)
        {
            if (Storage.Wants(_world, building, good))
            {
                needs.Add((building, good));
            }
            else if (held[good] > 0 && Storage.Offers(_world, building, good))
            {
                _sources[(int)good].Add(building);
                if (!isStore && GoodKinds.Of(good).Stored)
                {
                    extras.Add((building, good));
                }
            }
        }
    }

    private Cell Reach(Entity target) => Actions.Reach.Goal(_world, target);

    // The cost of a straight way over flat grass.
    private static int Apart(Cell a, Cell b) => CostMap.Straight(a, b);

    private sealed class Offer(ErrandKind kind, Good good)
    {
        public ErrandKind Kind { get; } = kind;

        public Good Good { get; } = good;

        public Entity To { get; set; }

        public Entity From { get; set; }

        public bool IsNeed { get; init; }

        public Cell Start { get; set; }

        public int Base { get; set; }

        public bool IsOpen { get; set; }

        /// <summary>No partner is left. During one tick, goods and room only get fewer.</summary>
        public bool WasClosed { get; set; }

        public int Version { get; set; }
    }
}
