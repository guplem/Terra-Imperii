using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>A messenger brings a deal to the other city, and the answer home.</summary>
public static class DealTalks
{
    /// <summary>So long a no stays a no.</summary>
    public const int Season = Calendar.TicksPerYear / 4;

    /// <summary>After this time without a free person, a city forgets what it wanted to offer.</summary>
    private const int OfferLasts = Calendar.TicksPerDay / 2;

    /// <summary>What the neighbor said last, when our messenger is home again, or null.</summary>
    public static DealReply? LastReply(World world, int city, int listener) =>
        FindReply(world, city, listener) is { Reply.At: >= 0 } known ? known.Reply : null;

    /// <summary>The offer that a messenger of the first city carries to the other one now, or brings the answer to, or null.</summary>
    public static Deal? Offered(World world, int from, int to) =>
        DealRules.Between(world, from, to).Where(item => item.Deal.State == DealState.Offered && item.Deal.From == from).Select(item => item.Deal).FirstOrDefault();

    /// <summary>A messenger of one of the two cities is on the way with an offer.</summary>
    internal static bool IsOffered(World world, int a, int b) => Offered(world, a, b) != null || Offered(world, b, a) != null;

    /// <summary>Their messenger stands at our store with an offer and has no answer yet.</summary>
    public static bool IsWaiting(World world, int city, int host) => WhoWaits(world, city, host) != null;

    /// <summary>Their messenger with an offer who has no answer yet, or null. Another messenger of the same city can stand there too.</summary>
    public static Entity? WhoWaits(World world, int city, int host) => world.All<Journey>().Where(item =>
        item.Component is { Purpose: Purpose.Propose, Stage: Stage.Wait, Answer: Choice.None } && item.Component.Host == host && Ownership.Of(world, item.Entity) == city)
        .Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>The other city said no to exactly this a short time ago, so it says the same again.</summary>
    public static bool IsAnswered(World world, int city, int other, DealParts gives, DealParts gets) =>
        world.All<SaidNo>().Any(item => item.Component.From == city && item.Component.To == other && item.Component.Gives.Equals(gives) && item.Component.Gets.Equals(gets));

    /// <summary>Our side of a deal: why we cannot promise it, or None.</summary>
    public static Refusal Check(World world, int city, int other, DealParts gives)
    {
        foreach (var part in gives.Items)
        {
            if (!DealRules.CanGive(world, city, other, part, gives))
            {
                return part.Kind == DealKind.Goods ? Refusal.NothingThere : Refusal.WrongPlace;
            }
        }
        return Refusal.None;
    }

    /// <summary>One of our people walks to the other city with the deal.</summary>
    internal static Refusal Propose(World world, int city, int other, DealParts gives, DealParts gets)
    {
        if (city == other || !Ownership.Cities(world).Contains(other) || !Ownership.HasPeople(world, other))
        {
            return Refusal.Gone;
        }
        if (!Sights.Knows(world, city, other))
        {
            return Refusal.NotMet;
        }
        var refusal = Check(world, city, other, gives);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        if (Presents.AreCarried(city) && DealRules.IsOnlyGoods(gives, gets))
        {
            return Present(world, city, other, gives, gets);
        }
        if (DealRules.Running(world, city, other) >= DealRules.Most)
        {
            return Refusal.EnoughDeals;
        }
        if (Offered(world, city, other) != null)
        {
            return Refusal.MessengerOnTheWay;
        }
        if (IsWaiting(world, other, city))
        {
            return Refusal.OfferWaits;
        }
        if (IsAnswered(world, city, other, gives, gets))
        {
            return Refusal.AlreadyAnswered;
        }
        if (Offer(world, city, other, gives, gets) is not { } journey)
        {
            return Refusal.WrongPlace;
        }
        if (Envoys.Send(world, city, journey))
        {
            return Refusal.None;
        }
        world.Destroy(new(journey.Subject));
        return Refusal.NobodyCanGo;
    }

    // Nobody says no to goods for nothing, so nobody asks first: the people leave with the first loads.
    private static Refusal Present(World world, int city, int other, DealParts gives, DealParts gets)
    {
        if (!DealRules.IsWhole(gives, gets))
        {
            return Refusal.WrongPlace;
        }
        if (!Envoys.CanGo(world, city))
        {
            return Refusal.NobodyCanGo;
        }
        var deal = world.Create();
        world.Set(deal, new Deal(city, other, gives, gets, DealState.Agreed, world.Now));
        foreach (var part in gives.Items)
        {
            Promises.Begin(world, deal, city, other, part);
        }
        foreach (var (promise, known) in DealRules.PromisesOf(world, deal))
        {
            Presents.Send(world, promise, known);
        }
        return Refusal.None;
    }

    /// <summary>The words of a messenger with this deal. The deal is in the world, and goes away when nobody carries it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city that offers.</param>
    /// <param name="other">The city that hears it.</param>
    /// <param name="gives">What the first one gives.</param>
    /// <param name="gets">What the other one gives.</param>
    /// <param name="isAnswer">It follows a no to an offer of the other city.</param>
    internal static Journey? Offer(World world, int city, int other, DealParts gives, DealParts gets, bool isAnswer = false)
    {
        if (!DealRules.IsWhole(gives, gets))
        {
            return null;
        }
        var deal = world.Create();
        world.Set(deal, new Deal(city, other, gives, gets, DealState.Offered, world.Now, IsAnswer: isAnswer));
        return new(other, Purpose.Propose, deal.Id, Stage.Go, world.Now, Load.None, Load.None);
    }

    /// <summary>A neighbor hears the messenger of another city, and answers with its own goals.</summary>
    internal static void Hear(World world, Entity messenger, Journey journey)
    {
        if (!world.TryGet<Deal>(new(journey.Subject), out var deal))
        {
            return;
        }
        var verdict = DealJudge.Of(world, deal.To, deal.From, deal.Gets, deal.Gives);
        var known = FindReply(world, deal.To, deal.From);
        world.Set(known?.Entity ?? world.Create(), new DealReply(deal.To, deal.From, verdict.Why, deal.Gives, deal.Gets, -1, verdict.About is { } part ? new([part]) : DealParts.None));
        world.Set(messenger, journey with { Answer = verdict.Why == Objection.None ? Choice.Accept : Choice.Refuse });
        // One offer for each no, and a no to that one ends the matter.
        if (verdict is { Why: not Objection.None, Wants: { } wants } && !deal.IsAnswer && !IsSilent(world, deal))
        {
            Forget(world, deal.To, deal.From);
            world.Set(world.Create(), new OwnOffer(deal.To, deal.From, deal.Gets, wants, world.Now));
        }
    }

    /// <summary>Who said no and wants something else sends its own messenger as soon as somebody can go.</summary>
    internal static void SendOwnOffers(World world)
    {
        foreach (var (entity, offer) in world.All<OwnOffer>())
        {
            var isOver = world.Now - offer.At > OfferLasts || !Ownership.HasPeople(world, offer.From) || !Ownership.HasPeople(world, offer.To);
            if (!isOver && IsVisiting(world, offer))
            {
                // One messenger of a city talks at a time. The offer comes after the visit, also when that is long.
                world.Set(entity, offer with { At = offer.At + DealSystem.Interval });
                continue;
            }
            if (!isOver && !IsHeld(world, offer) && Offer(world, offer.From, offer.To, offer.Gives, offer.Gets, true) is { } journey)
            {
                isOver = Envoys.Send(world, offer.From, journey);
                if (!isOver)
                {
                    world.Destroy(new(journey.Subject)); // Nobody carries it yet.
                }
            }
            if (isOver)
            {
                world.Destroy(entity);
            }
        }
        foreach (var (entity, silence) in world.All<Silence>())
        {
            if (world.Now >= silence.Until)
            {
                world.Destroy(entity);
            }
        }
        foreach (var (entity, no) in world.All<SaidNo>())
        {
            if (world.Now >= no.Until)
            {
                world.Destroy(entity);
            }
        }
    }

    private static bool IsVisiting(World world, OwnOffer offer)
    {
        var city = offer.From;
        return Ownership.All<Journey>(world, city).Any(item => item.Component.Host == offer.To && item.Component.Stage != Stage.Return && item.Component.Choices.Count > 0);
    }

    // Soldiers and closed doors stop the talk, but not the one about peace.
    private static bool IsHeld(World world, OwnOffer offer) => DealRules.Running(world, offer.From, offer.To) >= DealRules.Most
        || (offer.Gives.Find(DealKind.Peace) is null && offer.Gets.Find(DealKind.Peace) is null
            && (Relations.Of(world, offer.From, offer.To).Stance == Stance.Closed || Raids.Of(world, offer.From, offer.To) != null));

    // They came with their own price for it, and we did not want it.
    private static bool IsSilent(World world, Deal deal) =>
        world.All<Silence>().Any(item => item.Component.From == deal.To && item.Component.To == deal.From && item.Component.About.Equals(deal.Gets));

    private static void Forget(World world, int from, int to)
    {
        foreach (var (entity, offer) in world.All<OwnOffer>())
        {
            if (offer.From == from && offer.To == to)
            {
                world.Destroy(entity);
            }
        }
    }

    /// <summary>The messenger is home. Now both cities know the answer.</summary>
    internal static void Home(World world, Entity messenger, Journey journey)
    {
        var entity = new Entity(journey.Subject);
        if (!world.TryGet<Deal>(entity, out var deal) || deal.State != DealState.Offered)
        {
            return;
        }
        if (FindReply(world, deal.To, deal.From) is { } known)
        {
            world.Set(known.Entity, known.Reply with { At = world.Now });
        }
        // On the way home, a house or the goods can go away. Then there is nothing to begin, and nobody broke a word.
        var isPossible = DealRules.IsPossible(world, deal);
        if (journey.Answer == Choice.Accept && isPossible)
        {
            DealRules.Agree(world, entity, deal, messenger);
            return;
        }
        if (journey.Answer == Choice.Accept)
        {
            DealRules.Lapse(world, entity, deal, messenger);
            return;
        }
        world.Destroy(entity);
        if (!IsAnswered(world, deal.From, deal.To, deal.Gives, deal.Gets))
        {
            world.Set(world.Create(), new SaidNo(deal.From, deal.To, deal.Gives, deal.Gets, world.Now + Season));
        }
        if (deal.IsAnswer)
        {
            world.Set(world.Create(), new Silence(deal.From, deal.To, deal.Gives, world.Now + Season));
        }
        if (deal.From == Ownership.FirstCity)
        {
            DealRules.Tell(world, NoticeKind.DealRefused, Severity.Info, deal, messenger.Id);
        }
    }

    private static (Entity Entity, DealReply Reply)? FindReply(World world, int city, int listener)
    {
        foreach (var item in world.All<DealReply>())
        {
            if (item.Component.City == city && item.Component.Listener == listener)
            {
                return item;
            }
        }
        return null;
    }
}
