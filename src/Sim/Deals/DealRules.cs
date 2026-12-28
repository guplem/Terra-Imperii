using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>What a side can promise, and what happens when a deal begins, ends well or breaks.</summary>
public static class DealRules
{
    /// <summary>Two running deals with one city. More of them would not be clear on the page.</summary>
    public const int Most = 2;
    private const int Broken = 20;
    private const int Heard = 8;

    /// <summary>The agreed deals of the two cities.</summary>
    public static IReadOnlyList<(Entity Entity, Deal Deal)> Between(World world, int a, int b) =>
        [.. world.All<Deal>().Where(item => item.Component.IsBetween(a, b))];

    public static IReadOnlyList<(Entity Entity, Promise Promise)> PromisesOf(World world, Entity deal) =>
        [.. world.All<Promise>().Where(item => item.Component.Deal == deal.Id)];

    /// <summary>The two cities promised each other that nobody attacks.</summary>
    public static bool HavePeace(World world, int a, int b) => world.All<Promise>().Any(item =>
        item.Component.Part.Kind == DealKind.Peace && ((item.Component.Giver == a && item.Component.Taker == b) || (item.Component.Giver == b && item.Component.Taker == a)));

    /// <summary>The giver has it now, and the taker can take it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="giver">The city that would promise it.</param>
    /// <param name="taker">The other city.</param>
    /// <param name="part">The part.</param>
    /// <param name="all">All that the giver would promise in this deal. Two parts can need the same goods.</param>
    public static bool CanGive(World world, int giver, int taker, DealPart part, DealParts? all = null) => part.Kind switch
    {
        DealKind.Goods or DealKind.Tribute => JourneySteps.InStores(world, giver, part.Load.Good) >= Owed(world, giver, part.Load.Good, all ?? new([part]), false),
        // Nobody promises one place or one peace two times.
        DealKind.Land => (IsGuest(world, giver, taker, part.Place) || IsGuest(world, taker, giver, part.Place))
            && !world.All<Promise>().Any(item => item.Component.Part.Kind == DealKind.Land && item.Component.Part.Place == part.Place),
        DealKind.Peace => !HavePeace(world, giver, taker),
        DealKind.Knowledge => CanTeach(world, giver, taker, part.Piece),
        DealKind.People => Movers.Family(world, giver, taker) != null,
        DealKind.Trade => Market.HasRoom(world, giver, taker),
        DealKind.View => SharedViews.CanOffer(world, giver, taker),
        _ => true,
    };

    /// <summary>Both sides still have what they said, so the deal can begin.</summary>
    internal static bool IsPossible(World world, Deal deal) =>
        deal.Gives.Items.All(part => CanGive(world, deal.From, deal.To, part, deal.Gives)) && deal.Gets.Items.All(part => CanGive(world, deal.To, deal.From, part, deal.Gets));

    /// <summary>The amount of a good that the city promised already, and that it would promise with these parts.</summary>
    /// <param name="world">The world.</param>
    /// <param name="giver">The city.</param>
    /// <param name="good">The good.</param>
    /// <param name="parts">The new parts.</param>
    /// <param name="isWholeYear">Count each payment of a tribute, and not only the next one.</param>
    internal static int Owed(World world, int giver, Good good, DealParts parts, bool isWholeYear)
    {
        int Trips(DealPart part, int left) => isWholeYear || part.Kind != DealKind.Tribute ? left : ((left - 1) % part.Loads) + 1;
        return parts.Items.Where(part => IsGoods(part) && part.Load.Good == good).Sum(part => part.Load.Amount * Trips(part, part.Loads * (part.Kind == DealKind.Tribute ? DealKinds.Payments : 1)))
            + world.All<Promise>().Where(item => item.Component.Giver == giver && item.Component.Left > 0 && IsGoods(item.Component.Part) && item.Component.Part.Load.Good == good)
                .Sum(item => item.Component.Part.Load.Amount * Trips(item.Component.Part, item.Component.Left));
    }

    private static bool IsGoods(DealPart part) => part.Kind is DealKind.Goods or DealKind.Tribute;

    /// <summary>
    /// The pieces that one city can teach the other one today, and that nobody promised yet. One of a closed stage of the pupil is here
    /// too: it sleeps there until its stage opens. A piece that sleeps in the own city is no lesson for others.
    /// </summary>
    public static IEnumerable<Piece> Lessons(World world, int giver, int taker) => KnowledgeRules.Of(world, giver) is not { } known ? []
        : known.Pieces.Items.Where(item => item.IsKnown && CanTeach(world, giver, taker, item.Piece)).Select(item => item.Piece);

    /// <summary>The exchange of each day that the neighbor would offer today, or null.</summary>
    public static Agreement? FairTrade(World world, int city, int other)
    {
        var trust = Relations.Of(world, city, other).Trust;
        return trust > Character.Of(world, city).LeastTrust && Market.HasRoom(world, city, other) ? Market.Offer(world, city, other, trust) : null;
    }

    /// <summary>The buildings of the owner that stand on the land of the host.</summary>
    public static IEnumerable<Entity> Guests(World world, int owner, int host)
    {
        var territory = new Territory();
        return [.. Ownership.All<Building>(world, owner).Select(item => item.Entity).Where(building => territory.Host(world, building) == host)];
    }

    /// <summary>The form of both lists: something is in them, nothing twice, and a trade has two sides.</summary>
    internal static bool IsWhole(DealParts gives, DealParts gets)
    {
        return gives.Items.Count + gets.Items.Count > 0 && IsClear(gives) && IsClear(gets)
            && gives.Items.Count(part => part.Kind == DealKind.Trade) == gets.Items.Count(part => part.Kind == DealKind.Trade)
            && !(gives.Find(DealKind.Peace) != null && gets.Find(DealKind.Peace) != null)
            && !gives.Items.Any(part => part.Kind == DealKind.Land && gets.Items.Any(other => other.Kind == DealKind.Land && other.Place == part.Place));

        // One part for each good, place and piece.
        static bool IsClear(DealParts parts) => parts.Items.Count <= DealParts.Most
            && parts.Items.Select(part => (part.Kind, part.Kind == DealKind.Trade ? Good.None : part.Load.Good, part.Place, part.Piece)).Distinct().Count() == parts.Items.Count;
    }

    /// <summary>Both sides said yes, and both know it. Each part begins.</summary>
    internal static void Agree(World world, Entity entity, Deal deal, Entity messenger = default)
    {
        world.Set(entity, deal with { State = DealState.Agreed, Since = world.Now });
        if (deal.Has(DealKind.Peace))
        {
            MakePeace(world, entity, deal.From, deal.To);
        }
        if (deal.Gives.Find(DealKind.Trade) is { } gives && deal.Gets.Find(DealKind.Trade) is { } gets)
        {
            // The people of a neighbor carry. The player has other work for the own ones.
            var isOurs = deal.From == Ownership.FirstCity;
            var (carrier, partner) = isOurs ? (deal.To, deal.From) : (deal.From, deal.To);
            world.Set(world.Create(), new Agreement(
                carrier, partner, isOurs ? gets.Load : gives.Load, isOurs ? gives.Load : gets.Load, 1, true, world.Now, 0, 0, Reason: entity.Id));
            // As after each trade, the neighbor waits before it offers the next one.
            Relations.Change(world, carrier, partner, relation => relation with { NextOffer = Math.Max(relation.NextOffer, world.Now + Calendar.TicksPerDay) });
        }
        foreach (var giver in (int[])[deal.From, deal.To])
        {
            foreach (var part in deal.GivenBy(giver).Items.Where(part => part.Kind != DealKind.Trade))
            {
                Promises.Begin(world, entity, giver, deal.OtherOf(giver), part);
            }
        }
        Tell(world, NoticeKind.DealAgreed, Severity.Info, deal, messenger.Id);
        EndIfKept(world, entity);
    }

    /// <summary>The soldiers go home, the war ends and the doors open. The price of the deal pays for the old wrongs. See <see cref="OldWrong"/>.</summary>
    private static void MakePeace(World world, Entity deal, int a, int b)
    {
        foreach (var (victim, offender) in ((int, int)[])[(a, b), (b, a)])
        {
            OldWrongs.Settle(world, deal, victim, offender);
            if (Relations.Of(world, victim, offender).Stance == Stance.Closed)
            {
                Relations.Change(world, victim, offender, relation => relation with { Stance = Stance.Open, Since = world.Now, NextOffer = 0 });
                Relations.Reconcile(world, victim, offender);
            }
            if (Raids.Find(world, victim, offender) is { } known)
            {
                Raids.End(world, known.Entity, known.Raid, false);
            }
        }
        Raids.StopFights(world, a, b);
        Wars.End(world, a, b);
    }

    /// <summary>One part is done.</summary>
    internal static void Keep(World world, Entity promise)
    {
        var deal = new Entity(world.Get<Promise>(promise).Deal);
        Promises.End(world, promise, world.Get<Promise>(promise));
        EndIfKept(world, deal);
    }

    /// <summary>
    /// A part cannot come any more, and it is nobody's fault. Nobody gets trust or blame for it. But when it was a part of
    /// the price for a peace, nobody paid, so the old wrongs are open again.
    /// </summary>
    internal static void Forget(World world, Entity promise)
    {
        var known = world.Get<Promise>(promise);
        var deal = new Entity(known.Deal);
        Promises.End(world, promise, known);
        OldWrongs.Restore(world, deal, known.Giver);
        var cut = world.Get<Deal>(deal) with { IsCut = true };
        world.Set(deal, cut);
        Tell(world, NoticeKind.PartLapsed, Severity.Info, cut);
        EndIfKept(world, deal);
    }

    /// <summary>The deal did not begin. Nobody broke a word.</summary>
    internal static void Lapse(World world, Entity entity, Deal deal, Entity messenger = default)
    {
        world.Destroy(entity);
        Tell(world, NoticeKind.DealLapsed, Severity.Info, deal, messenger.Id);
    }

    /// <summary>
    /// One side did not do what it promised. The other side owes nothing any more, and everybody hears of it.
    /// </summary>
    internal static void Break(World world, Entity entity, int breaker)
    {
        var deal = world.Get<Deal>(entity);
        var victim = deal.OtherOf(breaker);
        var points = deal.GivenBy(breaker).Items.Append(deal.Gets.Find(DealKind.Peace)).Append(deal.Gives.Find(DealKind.Peace))
            .Max(part => part is null ? 0 : DealKinds.Of(part.Kind).Wrong);
        Drop(world, entity, breaker);
        foreach (var (city, _) in world.All<City>())
        {
            if (city.Id == victim)
            {
                Blame(world, victim, breaker, points);
            }
            else if (city.Id != breaker && Ownership.HasPeople(world, city.Id))
            {
                Relations.Remember(world, city.Id, breaker, RelationPart.Trust, RelationCause.HeardOfBrokenDeal, Character.Of(world, city.Id).Bad(Heard));
            }
        }
        Tell(world, breaker == Ownership.FirstCity ? NoticeKind.WeBrokeADeal : NoticeKind.TheyBrokeADeal, Severity.Warning, deal);
        if (deal.Has(DealKind.Peace) && victim != Ownership.FirstCity && Relations.Of(world, victim, breaker).Stance == Stance.Open)
        {
            Outcomes.Close(world, victim, breaker);
        }
    }

    /// <summary>The city struck people of the other one. A promise of peace does not survive that.</summary>
    internal static void Attacked(World world, int offender, int victim)
    {
        foreach (var (entity, deal) in Between(world, offender, victim))
        {
            // The end of one deal closes the doors, and that ends the other one.
            if (world.Has<Deal>(entity) && deal.State == DealState.Agreed && deal.Has(DealKind.Peace))
            {
                Break(world, entity, offender);
            }
        }
    }

    /// <summary>All between the two cities is over, and it is nobody's fault.</summary>
    internal static void DropAll(World world, int a, int b)
    {
        foreach (var (entity, deal) in Between(world, a, b))
        {
            if (deal.State == DealState.Agreed)
            {
                Drop(world, entity);
            }
        }
    }

    /// <summary>The deal ends before its time.</summary>
    /// <param name="world">The world.</param>
    /// <param name="entity">The deal.</param>
    /// <param name="breaker">The city that broke it, or null when nobody did. Whoever kept the word owes nothing any more.</param>
    internal static void Drop(World world, Entity entity, int? breaker = null)
    {
        int[] debtors = world.TryGet<Deal>(entity, out var deal)
            ? [.. ((int[])[deal.From, deal.To]).Where(city => (breaker ?? city) == city && OldWrongs.IsUnpaid(world, entity, city))]
            : [];
        foreach (var (promise, known) in PromisesOf(world, entity))
        {
            Promises.End(world, promise, known);
        }
        // Its trade was a part of the price.
        foreach (var (trade, agreement) in world.All<Agreement>())
        {
            if (agreement.Owed == 0 && agreement.Reason == entity.Id)
            {
                world.Destroy(trade);
            }
        }
        OldWrongs.Close(world, entity, debtors);
        world.Destroy(entity);
    }

    /// <summary>
    /// The city still has something to do or to keep, so to end the deal is to break the word. The peace binds both. Who did
    /// all and only waits for the other side can let it go.
    /// </summary>
    public static bool IsBreach(World world, Entity entity, int city) =>
        PromisesOf(world, entity).Any(item => item.Promise.Giver == city || item.Promise.Part.Kind == DealKind.Peace);

    /// <summary>The player stops a deal. See <see cref="IsBreach"/>.</summary>
    internal static Refusal End(World world, Entity entity, int city)
    {
        if (!world.TryGet<Deal>(entity, out var deal) || (deal.From != city && deal.To != city))
        {
            return Refusal.Gone;
        }
        if (deal.State != DealState.Agreed)
        {
            return Refusal.NotReady;
        }
        if (IsBreach(world, entity, city))
        {
            Break(world, entity, city);
        }
        else
        {
            Drop(world, entity);
        }
        return Refusal.None;
    }

    /// <summary>The city whose player reads the news of the deal. A deal of two neighbors has none.</summary>
    internal static int Reader(Deal deal) => deal.From == Ownership.FirstCity || deal.To == Ownership.FirstCity ? Ownership.FirstCity : deal.To;

    /// <summary>The city that the player reads about.</summary>
    internal static int Neighbor(Deal deal) => deal.From == Ownership.FirstCity ? deal.To : deal.From;

    /// <summary>Tells the player about a deal.</summary>
    /// <param name="world">The world.</param>
    /// <param name="kind">What happened.</param>
    /// <param name="severity">How bad it is.</param>
    /// <param name="deal">The deal.</param>
    /// <param name="messenger">Who brought the news, or 0.</param>
    internal static void Tell(World world, NoticeKind kind, Severity severity, Deal deal, int messenger = 0) =>
        News.Report(world, kind, severity, Ownership.Middle(world, Neighbor(deal)), messenger, city: Reader(deal), neighbor: Neighbor(deal));

    private static void Blame(World world, int victim, int breaker, int points)
    {
        var at = Ownership.Middle(world, breaker);
        world.Set(world.Create(), new Grievance(
            victim, breaker, GrievanceCause.BrokenDeal, Grievances.ZoneOf(world, victim, at), 0, at, points, Talks.None, world.Now));
        Relations.Remember(world, victim, breaker, RelationPart.Trust, RelationCause.BrokenDeal, Character.Of(world, victim).Bad(Broken), 60);
    }

    private static void EndIfKept(World world, Entity entity)
    {
        if (!world.TryGet<Deal>(entity, out var deal) || PromisesOf(world, entity).Count > 0)
        {
            return;
        }
        OldWrongs.Close(world, entity);
        world.Destroy(entity);
        // A trade alone says it by its carriers. And when a part never came, nobody praises both cities.
        if (deal.IsCut || deal.Gives.Items.Concat(deal.Gets.Items).All(part => part.Kind == DealKind.Trade))
        {
            return;
        }
        foreach (var (city, other) in ((int, int)[])[(deal.From, deal.To), (deal.To, deal.From)])
        {
            if (city != Ownership.FirstCity)
            {
                Relations.Remember(world, city, other, RelationPart.Trust, RelationCause.KeptDeal, Character.Of(world, city).Good(6), 24);
            }
        }
    }

    private static bool IsGuest(World world, int owner, int host, int building) =>
        world.Has<Building>(new(building)) && Ownership.Of(world, new(building)) == owner && new Territory().Host(world, new(building)) == host;

    private static bool CanTeach(World world, int giver, int taker, Piece piece)
    {
        if (piece == Piece.None || !KnowledgeRules.Knows(world, piece, giver) || Sleepers.IsHidden(world, giver, piece) || KnowledgeRules.Of(world, taker) is not { } known
            || world.All<Promise>().Any(item => item.Component.Taker == taker && item.Component.Part.Piece == piece))
        {
            return false;
        }
        var people = Culture.Of(world, taker);
        return KnowledgeRules.IsNear(known, Books.Row(people, piece)) && Books.Helps(people, piece);
    }
}
