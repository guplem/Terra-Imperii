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
    /// <summary>What the neighbor said last, when our messenger is home again, or null.</summary>
    public static DealReply? LastReply(World world, int city, int listener) =>
        FindReply(world, city, listener) is { Reply.At: >= 0 } known ? known.Reply : null;

    /// <summary>The deal that a messenger carries now, or null.</summary>
    public static Deal? Open(World world, int a, int b) =>
        DealRules.Between(world, a, b).Where(item => item.Deal.State == DealState.Offered).Select(item => item.Deal).FirstOrDefault();

    /// <summary>Our side of a deal: why we cannot promise it, or None.</summary>
    public static Refusal Check(World world, int city, int other, DealParts gives)
    {
        foreach (var part in gives.Items)
        {
            if (!DealRules.CanGive(world, city, other, part, gives))
            {
                return part.Kind is DealKind.Goods or DealKind.Tribute ? Refusal.NothingThere : Refusal.WrongPlace;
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
        if (Open(world, city, other) != null)
        {
            return Refusal.MessengerOnTheWay;
        }
        if (DealRules.Between(world, city, other).Count(item => item.Deal.State == DealState.Agreed) >= DealRules.Most)
        {
            return Refusal.EnoughDeals;
        }
        var refusal = Check(world, city, other, gives);
        if (refusal != Refusal.None)
        {
            return refusal;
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

    /// <summary>The words of a messenger with this deal. The deal is in the world, and goes away when nobody carries it.</summary>
    internal static Journey? Offer(World world, int city, int other, DealParts gives, DealParts gets)
    {
        if (!DealRules.IsWhole(gives, gets))
        {
            return null;
        }
        var deal = world.Create();
        world.Set(deal, new Deal(city, other, gives, gets, DealState.Offered, world.Now));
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
        world.Set(known?.Entity ?? world.Create(), new DealReply(deal.To, deal.From, verdict.Why, verdict.Wants ?? DealParts.None, deal.Gets, -1, verdict.About is { } part ? new([part]) : DealParts.None));
        world.Set(messenger, journey with { Answer = verdict.Why == Objection.None ? Choice.Accept : Choice.Refuse });
    }

    /// <summary>The messenger is home. Now both cities know the answer.</summary>
    internal static void Home(World world, Journey journey)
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
            DealRules.Agree(world, entity, deal);
            return;
        }
        if (journey.Answer == Choice.Accept)
        {
            DealRules.Lapse(world, entity, deal);
            return;
        }
        world.Destroy(entity);
        if (deal.From == Ownership.FirstCity)
        {
            News.Report(world, NoticeKind.DealRefused, Severity.Info, DealRules.MiddleOfNeighbor(world, deal), DealRules.Neighbor(deal));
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
