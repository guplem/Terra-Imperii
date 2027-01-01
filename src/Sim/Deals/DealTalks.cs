using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Deals;

/// <summary>A messenger brings a deal to the other city, and the answer home.</summary>
public static class DealTalks
{
    /// <summary>So long a no stays a no.</summary>
    public const int Season = Calendar.TicksPerSeason;

    /// <summary>After this time without a free person, a city forgets what it wanted to offer.</summary>
    private const int OfferLasts = Calendar.TicksPerDay / 2;

    /// <summary>What the neighbor said last, when our messenger is home again, or null.</summary>
    public static DealReply? LastReply(World world, int city, int listener) =>
        FindReply(world, city, listener) is { Reply.At: >= 0 } known ? known.Reply : null;

    /// <summary>The offer that a messenger of the first city carries to the other one now, or brings the answer to, or null.</summary>
    public static Deal? Offered(World world, int from, int to) =>
        DealRules.Between(world, from, to).Where(item => item.Deal.State == DealState.Offered && item.Deal.From == from).Select(item => item.Deal).FirstOrDefault();

    /// <summary>The city has an offer for the other one, also when it still waits in the square, or a messenger of the other one is on the way.</summary>
    internal static bool IsOffered(World world, int city, int other) => Offered(world, other, city) != null
        || DealRules.Between(world, city, other).Any(item => item.Deal.From == city && item.Deal.State is DealState.Offered or DealState.Waiting);

    /// <summary>Their messenger stands here with an offer and has no answer yet.</summary>
    public static bool IsWaiting(World world, int city, int host) => WhoWaits(world, city, host) != null;

    /// <summary>Their messenger with an offer who has no answer yet, or null. Another messenger of the same city can stand there too.</summary>
    public static Entity? WhoWaits(World world, int city, int host) => world.All<Journey>().Where(item =>
        item.Component is { Purpose: Purpose.Propose, Stage: Stage.Wait, Answer: Choice.None } && item.Component.Host == host && Ownership.Of(world, item.Entity) == city)
        .Select(item => (Entity?)item.Entity).FirstOrDefault();

    /// <summary>The other city said no to exactly this a short time ago, so it says the same again.</summary>
    public static bool IsAnswered(World world, int city, int other, DealParts gives, DealParts gets) =>
        world.All<SaidNo>().Any(item => item.Component.From == city && item.Component.To == other && item.Component.Gives.Equals(gives) && item.Component.Gets.Equals(gets));

    /// <summary>Our side of a deal: why we cannot promise it, or None.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">Our city.</param>
    /// <param name="other">The other one.</param>
    /// <param name="gives">What we would give.</param>
    /// <param name="order">The order that keeps these goods already, or none.</param>
    public static Refusal Check(World world, int city, int other, DealParts gives, Entity order = default)
    {
        foreach (var part in gives.Items)
        {
            if (!DealRules.CanGive(world, city, other, part, gives, order))
            {
                return part.Kind == DealKind.Goods ? Refusal.NothingThere : Refusal.WrongPlace;
            }
        }
        return Refusal.None;
    }

    /// <summary>The player puts an order in the list of the squares. Goods that are missing can still come, so nobody asks for them here.</summary>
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
        if (!Squares.Has(world, city))
        {
            return Refusal.NeedsSquare;
        }
        if (!DealRules.IsWhole(gives, gets) || gives.Items.Any(part => part.Kind != DealKind.Goods && !DealRules.CanGive(world, city, other, part)))
        {
            return Refusal.WrongPlace;
        }
        if (Squares.Open(world, city) >= Squares.MostOrders)
        {
            return Refusal.ListFull;
        }
        if (IsAnswered(world, city, other, gives, gets))
        {
            return Refusal.AlreadyAnswered;
        }
        world.Set(world.Create(), new Deal(city, other, gives, gets, DealState.Waiting, world.Now));
        return Refusal.None;
    }

    /// <summary>A present is together. The people of the square leave with the first loads, with no question.</summary>
    internal static void Present(World world, Entity entity, Deal deal)
    {
        world.Set(entity, deal with { State = DealState.Agreed, Since = world.Now });
        foreach (var part in deal.Gives.Items)
        {
            Promises.Begin(world, entity, deal.From, deal.To, part);
        }
    }

    /// <summary>The order has a no. It stays in the list of a player, and a computer city forgets it.</summary>
    internal static void Refuse(World world, Entity entity, Deal deal, Objection why)
    {
        CallBack(world, entity);
        if (world.Has<City>(new(deal.From)))
        {
            world.Destroy(entity);
        }
        else
        {
            world.Set(entity, deal with { State = DealState.Refused, Since = world.Now, Why = why });
        }
    }

    /// <summary>The order ends and no messenger brings an answer, so the player hears it here.</summary>
    internal static void TakeBack(World world, Entity entity, Deal deal, Objection why)
    {
        Refuse(world, entity, deal, why);
        if (deal.From == Ownership.FirstCity)
        {
            DealRules.Tell(world, why is Objection.Hungry or Objection.YouCannot ? NoticeKind.DealLapsed : NoticeKind.DealRefused, Severity.Info, deal);
        }
    }

    /// <summary>The offer ended, so its messenger stops at once and turns home.</summary>
    internal static void CallBack(World world, Entity deal)
    {
        foreach (var (person, journey) in world.All<Journey>())
        {
            if (journey is { Purpose: Purpose.Propose, Stage: Stage.Go or Stage.Wait } && journey.Subject == deal.Id)
            {
                world.Remove<Actions.Doing>(person);
            }
        }
    }

    /// <summary>
    /// A computer city sends an offer. With a square, it is an order there as for a player. Without one, only words can go, such as a
    /// peace. The offer after a no goes at once with anybody who is free, so it comes with the no. Its goods come together meanwhile.
    /// It is false when nobody can go now.
    /// </summary>
    internal static bool Send(World world, int city, Journey journey)
    {
        var entity = new Entity(journey.Subject);
        if (world.Get<Deal>(entity).IsAnswer && Envoys.Send(world, city, journey))
        {
            return true;
        }
        if (Squares.Has(world, city))
        {
            world.Set(entity, world.Get<Deal>(entity) with { State = DealState.Waiting, Topic = journey.Topic });
            return true;
        }
        if (Envoys.Send(world, city, journey))
        {
            return true;
        }
        world.Destroy(entity); // Nobody carries it.
        return false;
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
        // Only the people of a square bring goods together and fetch them.
        if (!DealRules.IsWhole(gives, gets) || (gives.Items.Concat(gets.Items).Any(part => part.Kind == DealKind.Goods) && !Squares.Has(world, city)))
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
            var leaves = isOver ? Departure.Now : DayTrip.When(world, offer.From, offer.To, Purpose.Propose, true);
            // In spring, the prices of the autumn are wrong. The no said the truth already.
            isOver |= leaves == Departure.Spring;
            if (!isOver && (leaves != Departure.Now || IsVisiting(world, offer)))
            {
                // One messenger of a city talks at a time. The offer comes after the visit, and on the next morning when the light is too short.
                world.Set(entity, offer with { At = offer.At + DealSystem.Interval });
                continue;
            }
            if (!isOver && !IsHeld(world, offer) && Offer(world, offer.From, offer.To, offer.Gives, offer.Gets, true) is { } journey)
            {
                isOver = Send(world, offer.From, journey);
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
    private static bool IsHeld(World world, OwnOffer offer) => DealRules.Running(world, offer.From, offer.To) >= DealRules.Most || IsSilenced(world, offer.From, offer.To, offer.Gives, offer.Gets);

    /// <summary>The city of this order closed its doors or sends soldiers, and the order is not about peace.</summary>
    internal static bool IsSilenced(World world, Deal order) => IsSilenced(world, order.From, order.To, order.Gives, order.Gets);

    private static bool IsSilenced(World world, int from, int to, DealParts gives, DealParts gets) => gives.Find(DealKind.Peace) is null && gets.Find(DealKind.Peace) is null
        && (Relations.Of(world, from, to).Stance == Stance.Closed || Raids.Of(world, from, to) != null);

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
        if (journey is { Answer: Choice.None, Until: 0 })
        {
            Refuse(world, entity, deal, Objection.NoWay); // The player read it when the messenger turned round.
            return;
        }
        if (FindReply(world, deal.To, deal.From) is { } known)
        {
            world.Set(known.Entity, known.Reply with { At = world.Now });
        }
        // On the way home, a house or the goods can go away. Then there is nothing to begin, and nobody broke a word.
        var isPossible = DealRules.IsPossible(world, entity, deal);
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
        Refuse(world, entity, deal, FindReply(world, deal.To, deal.From)?.Reply.Why ?? Objection.Useless);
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
