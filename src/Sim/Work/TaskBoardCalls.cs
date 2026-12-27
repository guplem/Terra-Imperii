using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Work;

/// <summary>How loud a place calls for goods, and how much of them an offer moves.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>More than each call and each way: a second person for a site, while the chest is nearly empty.</summary>
    private const int DailyFirst = 30_000;

    private Money.WorkPart? _first;

    /// <summary>A walk across the village, for the kind of work that the player pays better.</summary>
    private const int BetterPaid = 1_500;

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

    // With a nearly empty chest, the daily work comes first. Each site keeps one person, so none of them stops.
    private int Waits(Offer offer) => _isShort && offer.Kind != ErrandKind.Park && _world.Has<Site>(offer.To) && _ledger.HasHelp(offer.To) ? DailyFirst : 0;

    // The board asks for each offer, and one tick has one answer.
    private Money.WorkPart First => _first ??= Money.CoinRules.BudgetOf(_world, _city).First;

    // The work that pays more calls louder, but a home with no food or wood is as loud as it.
    private int PaysMore(Offer offer) => First == Money.WorkPart.None ? 0
        : Money.WageSystem.PartOf(offer.Kind, offer.Kind == ErrandKind.Chop || _world.Has<Site>(offer.To)) == First || (offer.IsNeed && Pantry.Hurry(_world, offer.To, offer.Good) >= Pantry.Hungry) ? BetterPaid : 0;

    // How much nearer a store seems for goods with no owner, because it has less than its least.
    private int Call(Entity store, Good good)
    {
        if (AskRules.LeftToBring(_world, store, good) > _ledger.Coming(store, good))
        {
            return OwnShelfFar;
        }
        var isOwn = ShelfRules.IsOwn(_world, store, good);
        if (!_shares.TryGetValue(good, out var share))
        {
            // One answer for all stores, because each one costs a look at the whole city.
            _shares[good] = share = Supply.Share(_world, _city, good);
        }
        var least = isOwn ? ShelfRules.OwnLeast(_world, store, good) : Math.Min(share, Storage.Limit(_world, store, good));
        var lack = least - _world.Get<Stock>(store).Held[good] - _ledger.Coming(store, good);
        return lack <= 0 ? 0 : isOwn ? OwnShelfFar : LowShelf * lack / least;
    }

    // A store asks only for its least or for what the player asked, so two stores never fill each other to the top.
    private int Room(Offer offer) => offer.IsForStore
        ? Math.Min(_ledger.Room(offer.To, offer.Good), Math.Max(offer.Asked, ShelfRules.OwnLeast(_world, offer.To, offer.Good) - _world.Get<Stock>(offer.To).Held[offer.Good]) - _ledger.Coming(offer.To, offer.Good))
        : _ledger.Room(offer.To, offer.Good);

    // A store gives to another store only what is over the least that the player fixed. A home, a site and a workshop can take all.
    // The tables of a market are for families, so no other place takes from them, and two markets never exchange their bread.
    private int Available(Offer offer, Entity from) => IsTable(from, offer.Good) && !_world.Has<Household>(offer.To) ? 0 : _ledger.Available(from, offer.Good)
        - ((offer.IsForStore || IsTable(offer.To, offer.Good)) && Storage.IsStore(_world, from) ? ShelfRules.OwnLeast(_world, from, offer.Good) : offer.Keeps);

    private bool IsTable(Entity place, Good good) => _world.TryGet<Building>(place, out var building) && Storage.IsOnTable(building.Kind, good) && Money.Shops.Jobs(_world, place) > building.Kind.Jobs;

    // The wish of the player waits for a hungry or a cold home.
    private int Hurry(Offer offer)
    {
        var hurry = Pantry.Hurry(_world, offer.To, offer.Good);
        return hurry < Pantry.Hungry ? hurry : hurry + (_hasFirst ? FirstOfAll : _hasAskedSite ? OldestSite + Asked : 0);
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

        public bool IsNeed { get; init; }

        /// <summary>The player asked for the good in this store.</summary>
        public bool IsForStore { get; init; }

        /// <summary>The units that the player asked for, and that did not arrive.</summary>
        public int Asked { get; init; }

        /// <summary>The units that stay at the source.</summary>
        public int Keeps { get; init; }

        public Cell Start { get; set; }

        public int Base { get; set; }

        public bool IsOpen { get; set; }

        /// <summary>No partner is left. During one tick, goods and room only get fewer.</summary>
        public bool WasClosed { get; set; }

        public int Version { get; set; }
    }
}
