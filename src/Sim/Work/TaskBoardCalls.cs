using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>How loud a place calls for goods, and how much of them an offer moves.</summary>
internal sealed partial class TaskBoard
{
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

    private Errand Promise(Errand errand, Entity person)
    {
        _ledger.Add(errand, _world.Get<Hands>(person));
        return errand;
    }

    // The cutters bring these logs to the stack of their camp, and the carriers find them there. What has no room in the
    // stack is for everybody.
    private bool GoesToCamp(Position logs, int amount)
    {
        _camps ??= [.. Ownership.All<Building>(_world, _city)
            .Where(item => item.Component.Role == Role.Wood && Storage.IsReady(_world, item.Entity) && HireSystem.Workers(_world, item.Entity).Count > 0)
            .Select(item => (item.Component.Middle, _ledger.Room(item.Entity, Good.Wood)))];
        var camp = _camps.FindIndex(camp => camp.Room >= amount && OwnWork.IsForCamp(logs, camp.Middle));
        if (camp < 0)
        {
            return false;
        }
        _camps[camp] = (_camps[camp].Middle, _camps[camp].Room - amount);
        return true;
    }

    // How much nearer a store seems for goods with no owner, because its shelf is far from the goal.
    private int Call(Entity store, Good good)
    {
        if (AskRules.LeftToBring(_world, store, good) > _ledger.Coming(store, good)
            || ShelfRules.OwnLeast(_world, store, good) > _world.Get<Stock>(store).Held[good] + _ledger.Coming(store, good))
        {
            return OwnShelfFar;
        }
        return LowShelf * Math.Max(0, _ledger.Room(store, good)) / Math.Max(1, Storage.Limit(_world, store, good));
    }

    // A store asks only for its least or for what the player asked, so two stores never fill each other to the top.
    private int Room(Offer offer) => offer.IsForStore
        ? Math.Min(_ledger.Room(offer.To, offer.Good), Math.Max(offer.Asked, StoreNeeds.Least(_world, offer.To, offer.Good) - _world.Get<Stock>(offer.To).Held[offer.Good]) - _ledger.Coming(offer.To, offer.Good))
        : Math.Min(_ledger.Room(offer.To, offer.Good), offer.Share);

    // The most that a site may take, because the older ones come first. A house whose family is out already counts as one of them.
    private int Share(Entity site, Good good)
    {
        var goal = Reach(site);
        bool CanCome(Entity other) => _ways.CanReach(_world, Reach(other), goal);
        var promised = SiteOrder.Promised(_world, _city, site, good, other => _ledger.Room(other, good), CanCome);
        return promised == 0 ? int.MaxValue
            : Math.Max(0, _sources[(int)good].Sum(source => CanCome(source) ? Math.Max(0, _ledger.Available(source, good)) : 0) - promised);
    }

    // A store gives to another store only what is over its least: see `StoreNeeds.Keeps`. A home, a site and a workshop can take all.
    // A home gets what it can pay, or what the city gives it. The tables of a market are for families, so no other place takes
    // from them, and two markets never exchange their bread.
    private int Available(Offer offer, Entity from) => _world.Has<Household>(offer.To) ? Free(from, offer.Good) is > 0 and var left ? Math.Min(left, _wishes(offer.To, offer.Good)) : 0
        : IsTable(from, offer.Good) ? 0 : Free(from, offer.Good)
        - ((offer.IsForStore || IsTable(offer.To, offer.Good)) && Storage.IsStore(_world, from) ? StoreNeeds.Keeps(_world, from, offer.To, offer.Good) : offer.Keeps);

    // A place to train keeps the arms of its own rack.
    private int Free(Entity from, Good good) => _ledger.Available(from, good) - (GoodKinds.IsArm(good) ? Combat.Racks.Stay(_world, from, good) : 0);

    private bool IsWorth(Offer offer, Entity from, Cell start) => Math.Min(Room(offer), Available(offer, from)) is > 0 and var amount
        && (!offer.IsForStore || !Storage.IsStore(_world, from) || LongHaul.IsWorth(_world, start, Reach(offer.To), offer.To, offer.Good, amount));

    // The home can pay all that these hands leave there, or the city gives it. Any other place takes what has room.
    private bool TakesAll(Entity place, Good good, int units) =>
        !_world.Has<Household>(place) || _wishes(place, good) >= Math.Min(units, _ledger.Room(place, good));

    private bool IsTable(Entity place, Good good) => _world.TryGet<Building>(place, out var building) && Storage.IsOnTable(building.Kind, good) && Money.Shops.IsCounter(_world, place);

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
        if (Storage.IsStore(_world, from))
        {
            // Too much for this store, but it lies well there.
            return 0;
        }
        var held = _world.Get<Stock>(from).Held[good];
        return held * FullShelf / Math.Max(1, Storage.Limit(_world, from, good));
    }

    /// <summary>How much nearer an old pile seems, in the cost of a way. It is zero for a new pile and for a shelf.</summary>
    internal static int Late(World world, Entity from) =>
        world.TryGet<Pile>(from, out var pile) ? (int)Math.Clamp(world.Now - pile.Since - OldPile, 0, Forgotten) : 0;

    private sealed class Offer(ErrandKind kind, Good good)
    {
        public ErrandKind Kind { get; } = kind;

        public Good Good { get; } = good;

        public Entity To { get; set; }

        public Entity From { get; set; }

        /// <summary>The site whose work it is, or 0. Only its people see the offer.</summary>
        public int Site { get; init; }

        public bool IsNeed { get; init; }

        /// <summary>The player asked for the good in this store.</summary>
        public bool IsForStore { get; init; }

        /// <summary>The units that the player asked for, and that did not arrive.</summary>
        public int Asked { get; init; }

        /// <summary>The store whose own people bring this good up to its goal, or 0. Nobody else sees the offer.</summary>
        public int ForStore { get; init; }

        /// <summary>The most that the site may take now: see <see cref="TaskBoard.Share"/>.</summary>
        public int Share { get; set; } = int.MaxValue;

        /// <summary>The units that stay at the source.</summary>
        public int Keeps { get; init; }

        public Cell Start { get; set; }

        /// <summary>From store to store over a long way, so it begins in the morning.</summary>
        public bool IsForMorning { get; set; }

        public int Base { get; set; }

        public bool IsOpen { get; set; }

        /// <summary>No partner is left. During one tick, goods and room only get fewer.</summary>
        public bool WasClosed { get; set; }

        public int Version { get; set; }
    }
}
