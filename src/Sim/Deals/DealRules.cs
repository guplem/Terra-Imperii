using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>What a side can promise, and what happens when a deal begins, ends well or breaks.</summary>
public static class DealRules
{
    /// <summary>A computer city offers nothing new while two deals with one city run. See <see cref="Running"/>.</summary>
    public const int Most = 2;
    private const int Broken = 20;
    private const int Heard = 8;

    /// <summary>The trust for a deal that both kept.</summary>
    private const int Usual = 6;

    /// <summary>All deals of the two cities, also the offers.</summary>
    public static IReadOnlyList<(Entity Entity, Deal Deal)> Between(World world, int a, int b) =>
        [.. world.All<Deal>().Where(item => item.Component.IsBetween(a, b))];

    public static IReadOnlyList<(Entity Entity, Promise Promise)> PromisesOf(World world, Entity deal) =>
        [.. world.All<Promise>().Where(item => item.Component.Deal == deal.Id)];

    /// <summary>The two cities promised each other that nobody attacks.</summary>
    public static bool HavePeace(World world, int a, int b) => Peaces.Are(world, a, b);

    /// <summary>The peace of this deal still lasts. A short one can be over long before the last load of its price.</summary>
    public static bool HasPeace(World world, Entity deal) => PromisesOf(world, deal).Any(item => item.Promise.Part.Kind == DealKind.Peace);

    /// <summary>When somebody of this city can leave for the other one. They come home in the light, and nobody is on the way in winter.</summary>
    public static Departure Leaves(World world, int city, int other, Purpose purpose) => DayTrip.When(world, city, other, purpose);

    /// <summary>
    /// The agreed deals in which somebody still has something to do. A peace or a shared view only lasts, and it can last for years, so it
    /// must not stop the next deal. A present neither: it can open closed doors, so there must always be a way for it.
    /// </summary>
    public static int Running(World world, int a, int b) => Between(world, a, b)
        .Count(item => item.Deal.State == DealState.Agreed && !item.Deal.IsPresentOf(item.Deal.From) && PromisesOf(world, item.Entity).Any(known => !known.Promise.IsLasting));

    /// <summary>The giver has it now, and the taker can take it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="giver">The city that would promise it.</param>
    /// <param name="taker">The other city.</param>
    /// <param name="part">The part.</param>
    /// <param name="all">All that the giver would promise in this deal. Two parts can need the same goods.</param>
    /// <param name="order">The order that keeps these goods already, or none.</param>
    public static bool CanGive(World world, int giver, int taker, DealPart part, DealParts? all = null, Entity order = default) => part.Kind switch
    {
        DealKind.Goods => Stored(world, giver, part.Load.Good) >= Owed(world, giver, part.Load.Good, all ?? new([part]), order: order),
        // Nobody promises one place two times.
        DealKind.Land => (IsGuest(world, giver, taker, part.Place) || IsGuest(world, taker, giver, part.Place))
            && !world.All<Promise>().Any(item => item.Component.Part.Kind == DealKind.Land && item.Component.Part.Place == part.Place),
        DealKind.Peace => Peaces.IsLonger(world, giver, taker, part.Seasons),
        DealKind.Knowledge => CanTeach(world, giver, taker, part.Piece),
        DealKind.People => Movers.Family(world, giver, taker) != null,
        DealKind.View => SharedViews.CanOffer(world, giver, taker),
        _ => true,
    };

    /// <summary>Both sides still have what they said, so the deal can begin.</summary>
    internal static bool IsPossible(World world, Entity entity, Deal deal) =>
        deal.Gives.Items.All(part => CanGive(world, deal.From, deal.To, part, deal.Gives, entity)) && deal.Gets.Items.All(part => CanGive(world, deal.To, deal.From, part, deal.Gets));

    /// <summary>What of this good lies in the stores and the squares of the city, and how much of that it promised already.</summary>
    public static (int Stored, int Promised) Stock(World world, int city, Good good) =>
        (Stored(world, city, good), Owed(world, city, good, DealParts.None));

    private static int Stored(World world, int city, Good good) => JourneySteps.InStores(world, city, good) + Squares.Held(world, city, good);

    /// <summary>
    /// The amount of a good that the city promised already, and that it would promise with these parts. An offer on the way counts too,
    /// because the other city can say yes. What somebody already carries there does not lie here any more.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="giver">The city.</param>
    /// <param name="good">The good.</param>
    /// <param name="parts">The new parts.</param>
    /// <param name="taker">Counts only what this city would get, or null for all.</param>
    /// <param name="order">This offer does not count, because the parts are its own.</param>
    internal static int Owed(World world, int giver, Good good, DealParts parts, int? taker = null, Entity order = default) =>
        parts.Items.Where(part => part.Kind == DealKind.Goods && part.Load.Good == good).Sum(part => part.Load.Amount * part.Loads)
        + world.All<Promise>().Where(item => item.Component.Giver == giver && (taker ?? item.Component.Taker) == item.Component.Taker && item.Component.Part.Kind == DealKind.Goods && item.Component.Part.Load.Good == good)
            .Sum(item => Math.Max(0, item.Component.Missing - Squares.Away(world, item.Entity)))
        + world.All<Deal>().Where(item => item.Component.State == DealState.Offered && item.Entity != order && item.Component.From == giver && (taker ?? item.Component.To) == item.Component.To)
            .SelectMany(item => Squares.GoodsOf(item.Component)).Where(part => part.Load.Good == good).Sum(part => part.Whole.Amount);

    /// <summary>The part of <see cref="Owed"/> that does not lie in a square yet. The stores must still have so much.</summary>
    internal static int ToBring(World world, int giver, Good good, DealParts parts, int? taker = null) =>
        Owed(world, giver, good, parts, taker) - Squares.Bundles(world, giver).Where(bundle => bundle.Good == good && (taker ?? bundle.Neighbor) == bundle.Neighbor
            && world.Get<Deal>(new(bundle.Deal)).State != DealState.Waiting).Sum(bundle => bundle.Held);

    /// <summary>
    /// The pieces that one city can teach the other one today, and that nobody promised yet. One of a closed stage of the pupil is here
    /// too: it sleeps there until its stage opens. A piece that sleeps in the own city is no lesson for others.
    /// </summary>
    public static IEnumerable<Piece> Lessons(World world, int giver, int taker) => KnowledgeRules.Of(world, giver) is not { } known ? []
        : known.Pieces.Items.Where(item => CanTeach(world, giver, taker, item.Piece)).Select(item => item.Piece);

    /// <summary>The buildings of the owner that stand on the land of the host.</summary>
    public static IEnumerable<Entity> Guests(World world, int owner, int host)
    {
        var territory = new Territory();
        return [.. Ownership.All<Building>(world, owner).Select(item => item.Entity).Where(building => territory.Host(world, building) == host)];
    }

    /// <summary>The form of both lists: something is in them, and nothing twice.</summary>
    internal static bool IsWhole(DealParts gives, DealParts gets)
    {
        return gives.Items.Count + gets.Items.Count > 0 && IsClear(gives) && IsClear(gets)
            && !(gives.Find(DealKind.Peace) != null && gets.Find(DealKind.Peace) != null)
            && !gives.Items.Any(part => part.Kind == DealKind.Land && gets.Items.Any(other => other.Kind == DealKind.Land && other.Place == part.Place));

        // One part for each good, place and piece.
        static bool IsClear(DealParts parts) => parts.Items.Count <= DealParts.Most
            && parts.Items.Select(part => (part.Kind, part.Load.Good, part.Place, part.Piece)).Distinct().Count() == parts.Items.Count;
    }

    /// <summary>A present that nobody has to ask for. A lesson or a family is not: the other city can have no use or no home for it.</summary>
    public static bool IsOnlyGoods(DealParts gives, DealParts gets) => gets.Items.Count == 0 && gives.Items.Count > 0 && gives.Items.All(part => part.Kind == DealKind.Goods);

    /// <summary>Both sides said yes, and both know it. Each part begins.</summary>
    internal static void Agree(World world, Entity entity, Deal deal, Entity messenger = default)
    {
        world.Set(entity, deal with { State = DealState.Agreed, Since = world.Now });
        if (deal.Has(DealKind.Peace))
        {
            Peaces.Make(world, entity, deal);
        }
        foreach (var giver in (int[])[deal.From, deal.To])
        {
            foreach (var part in deal.GivenBy(giver).Items)
            {
                Promises.Begin(world, entity, giver, deal.OtherOf(giver), part);
            }
        }
        Tell(world, NoticeKind.DealAgreed, Severity.Info, deal, messenger.Id);
        EndIfKept(world, entity);
    }

    /// <summary>One part is done.</summary>
    internal static void Keep(World world, Entity promise)
    {
        var known = world.Get<Promise>(promise);
        var deal = new Entity(known.Deal);
        Promises.End(world, promise, known);
        if (known.Part.Kind == DealKind.Peace && Peaces.IsShort(world.Get<Deal>(deal)))
        {
            // The old wrongs only slept. The doors stay open.
            OldWrongs.Close(world, deal, known.Giver, known.Taker);
        }
        if (known.Part.Kind == DealKind.Peace)
        {
            Tell(world, NoticeKind.PeaceEnded, Severity.Info, world.Get<Deal>(deal));
        }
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
        var before = world.Get<Deal>(deal);
        DealParts lost = new([.. before.LostBy(known.Giver).Items, known.Part with { Loads = known.Left }]);
        var cut = known.Giver == before.From ? before with { IsCut = true, LostGives = lost } : before with { IsCut = true, LostGets = lost };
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
        var hasPeace = HasPeace(world, entity);
        var points = deal.GivenBy(breaker).Items.Select(part => part.Kind).Where(kind => kind != DealKind.Peace).Concat(hasPeace ? [DealKind.Peace] : (DealKind[])[])
            .Select(kind => DealKinds.Of(kind).Wrong).DefaultIfEmpty(0).Max();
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
        if (hasPeace && victim != Ownership.FirstCity && Relations.Of(world, victim, breaker).Stance == Stance.Open)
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
            if (world.Has<Deal>(entity) && deal.State == DealState.Agreed && HasPeace(world, entity))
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
        // What only slept in a short peace wakes up, also when somebody paid for the sleep.
        int[] debtors = world.TryGet<Deal>(entity, out var deal)
            ? [.. ((int[])[deal.From, deal.To]).Where(city => Peaces.IsShort(deal) || ((breaker ?? city) == city && OldWrongs.IsUnpaid(world, entity, city)))]
            : [];
        foreach (var (promise, known) in PromisesOf(world, entity))
        {
            Promises.End(world, promise, known);
        }
        OldWrongs.Close(world, entity, debtors);
        world.Destroy(entity);
    }

    /// <summary>
    /// The city still has something to do or to keep, so to end the deal is to break the word. The peace binds both. Who did
    /// all and only waits for the other side can let it go, and nobody owes goods for nothing.
    /// </summary>
    public static bool IsBreach(World world, Entity entity, int city) =>
        !(world.TryGet<Deal>(entity, out var deal) && IsOnlyGoods(deal.GivenBy(city), deal.GivenBy(deal.OtherOf(city)))) && PromisesOf(world, entity).Any(item => item.Promise.Giver == city || item.Promise.Part.Kind == DealKind.Peace);

    /// <summary>
    /// The player stops a deal. See <see cref="IsBreach"/>. An own order with no answer ends with no blame, and its goods are free again.
    /// </summary>
    internal static Refusal End(World world, Entity entity, int city)
    {
        if (!world.TryGet<Deal>(entity, out var deal) || (deal.From != city && deal.To != city))
        {
            return Refusal.Gone;
        }
        if (deal.State != DealState.Agreed)
        {
            if (deal.From != city)
            {
                return Refusal.NotReady;
            }
            DealTalks.CallBack(world, entity);
            world.Destroy(entity);
            return Refusal.None;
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

    /// <summary>The player read the yes, and takes the order off the list. The deal itself goes on.</summary>
    internal static Refusal Close(World world, Entity entity, int city)
    {
        if (!world.TryGet<Deal>(entity, out var deal) || deal.From != city)
        {
            return Refusal.Gone;
        }
        if (deal.State != DealState.Agreed)
        {
            return Refusal.NotReady;
        }
        world.Set(entity, deal with { IsClosed = true });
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

    /// <summary>Both cities kept this deal. One with a part that never came counts for nobody.</summary>
    internal static void CountKept(World world, Deal deal)
    {
        foreach (var city in deal.IsCut ? [] : (int[])[deal.From, deal.To])
        {
            Statistics.Add(world, city, Statistic.DealsKept);
        }
    }

    private static void EndIfKept(World world, Entity entity)
    {
        if (!world.TryGet<Deal>(entity, out var deal) || PromisesOf(world, entity).Count > 0)
        {
            return;
        }
        OldWrongs.Close(world, entity);
        world.Destroy(entity);
        CountKept(world, deal);
        // When a part never came, nobody praises both cities. And who got some goods as a present said thanks for them already.
        if (deal.IsCut || IsOnlyGoods(deal.Gives, deal.Gets))
        {
            return;
        }
        var praise = deal.Gives.Items.Concat(deal.Gets.Items).ToArray() is [{ Kind: DealKind.Peace } peace] ? Peaces.Praise(peace) : Usual;
        foreach (var (city, other) in ((int, int)[])[(deal.From, deal.To), (deal.To, deal.From)])
        {
            if (city != Ownership.FirstCity)
            {
                Relations.Remember(world, city, other, RelationPart.Trust, RelationCause.KeptDeal, Character.Of(world, city).Good(praise), 30);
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
