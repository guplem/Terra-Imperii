using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// What a neighbor answers to a deal, what it proposes on its own, and its last demand.
public sealed class JudgeTests
{
    private const int Day = DealTown.Day;
    private static readonly DealParts None = DealParts.None;

    private static DealParts Parts(params DealPart[] parts) => new(parts);

    [Fact]
    public void Our_messenger_walks_there_and_brings_the_answer_home()
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        Wrong(town, GrievanceCause.Trees, 24);
        town.Town.Order(new ProposeDeal(town.City, Parts(DealPart.Goods(Good.Wood, 6)), Parts(DealPart.Peace)));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose), 2 * Day);
        var person = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Propose).Entity;
        Assert.Equal(0, Ownership.Of(town.World, person));
        Assert.Null(DealTalks.LastReply(town.World, town.City, 0));
        town.Until(() => town.World.Get<Journey>(person).Answer != Choice.None, Day);
        // They agreed, but we do not know it yet.
        Assert.Equal(Choice.Accept, town.World.Get<Journey>(person).Answer);
        Assert.Equal(DealState.Offered, Assert.Single(town.World.All<Deal>()).Component.State);
        Assert.Null(DealTalks.LastReply(town.World, town.City, 0));
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.Equal(DealState.Agreed, Assert.Single(town.World.All<Deal>()).Component.State);
        Assert.Equal(Stance.Open, town.Feels.Stance);
        Assert.True(town.IsNews(NoticeKind.DealAgreed));
        Assert.Equal(Objection.None, DealTalks.LastReply(town.World, town.City, 0)!.Why);
    }

    [Fact]
    public void A_low_offer_gets_a_price_and_that_price_is_enough()
    {
        var town = new DealTown();
        Outcomes.Close(town.World, town.City, 0);
        Wrong(town, GrievanceCause.Trees, 30);
        Propose(town, Parts(DealPart.Goods(Good.Wood, 1)), Parts(DealPart.Peace));
        var (order, said) = Assert.Single(town.World.All<Deal>(), item => item.Component.From == 0);
        Assert.Equal((DealState.Refused, Objection.TooLittle), (said.State, said.Why));
        town.Town.Order(new EndDeal(order.Id));
        Assert.Equal(Stance.Closed, town.Feels.Stance);
        Assert.True(town.IsNews(NoticeKind.DealRefused));
        var reply = DealTalks.LastReply(town.World, town.City, 0)!;
        Assert.Equal((Objection.TooLittle, 1, DealKind.Peace), (reply.Why, reply.Gives.Items.Single().Loads, reply.Gets.Items.Single().Kind));

        // What they want in its place comes as an offer of their own.
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, Day);
        var theirs = Assert.Single(town.World.All<Deal>(), item => item.Component.From != 0).Component;
        Assert.Equal((town.City, DealKind.Peace, true), (theirs.From, theirs.Gives.Items.Single().Kind, theirs.IsAnswer));
        Assert.True(theirs.Gets.Items.Sum(part => part.Loads) > 1);
        town.Town.Answer(Purpose.Propose, Choice.Accept);
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.Propose), Day);
        Assert.Equal(DealState.Agreed, Assert.Single(town.World.All<Deal>()).Component.State);
    }

    [Fact]
    public void Land_that_comes_back_is_a_part_of_the_price()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        Outcomes.Close(town.World, town.City, 0);
        var peace = Parts(DealPart.Peace);
        Assert.Equal(Objection.None, DealJudge.Of(town.World, town.City, 0, peace, Parts(DealPart.Land(house.Id))).Why);
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, peace, None).Why);
        // To keep the place costs goods.
        var keep = DealJudge.Of(town.World, town.City, 0, Parts(DealPart.Land(house.Id)), None);
        Assert.Equal(Objection.TooLittle, keep.Why);
        Assert.True(keep.Wants!.Items.Sum(part => part.Loads) >= 3);
    }

    [Fact]
    public void A_neighbor_gives_nothing_for_nothing_and_a_friend_pays_less()
    {
        var town = new DealTown();
        var family = Parts(DealPart.Goods(Good.Wood, 6));
        Assert.Equal(Objection.TooLittle, DealJudge.Of(town.World, town.City, 0, Parts(DealPart.Goods(Good.Wood, 2)), None).Why);
        var price = DealJudge.Of(town.World, town.City, 0, family, None).Wants!.Items.Sum(part => part.Loads);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, 40);
        Assert.True(DealJudge.Of(town.World, town.City, 0, family, None).Wants!.Items.Sum(part => part.Loads) < price);
    }

    // Nobody asks for blocks that it cannot build with yet.
    [Fact]
    public void A_neighbor_asks_for_blocks_only_when_it_can_build_with_them()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Block, 60)], DealTown.Rich);
        town.Meet(city);
        town.Run(1);
        Load[] Wants() => [.. (DealJudge.Of(town.World, city, 0, Parts(DealPart.Goods(Good.Wood, 2)), None).Wants ?? None).Items.Select(part => part.Load)];
        Assert.Empty(Wants());
        KnowledgeRules.Teach(town.World, [Piece.Arch], city);
        Assert.All(Wants(), load => Assert.Equal(Good.Block, load.Good));
        Assert.NotEmpty(Wants());
    }

    [Fact]
    public void It_says_why_it_cannot_agree()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        town.Run(1);
        Objection Why(DealParts gives, DealParts gets) => DealJudge.Of(town.World, town.City, 0, gives, gets).Why;
        Assert.Equal(Objection.WeCannot, Why(Parts(DealPart.Goods(Good.Stone, 1)), Parts(DealPart.Peace)));
        Assert.Equal(Objection.YouCannot, Why(None, Parts(DealPart.Goods(Good.Grain, 12))));
        Assert.Equal(Objection.NoHome, Why(None, Parts(DealPart.Family)));
        Assert.Equal(Objection.Useless, Why(None, Parts(DealPart.Teach(Piece.Weights))));
        Assert.Equal(Objection.WeCannot, Why(Parts(DealPart.View), Parts(DealPart.Peace)));
        var piece = DealRules.Lessons(town.World, town.City, 0).First();
        Assert.Equal(Objection.TooLittle, Why(Parts(DealPart.Teach(piece)), Parts(DealPart.Peace)));
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Attacked, -10);
        Assert.Equal(Objection.Distrust, Why(Parts(DealPart.Teach(piece)), Parts(DealPart.Peace)));
    }

    [Fact]
    public void Only_deals_with_something_to_do_run()
    {
        var town = new DealTown();
        // A peace only lasts, so it stops nothing.
        town.Agree(0, [DealPart.Peace]);
        Assert.Equal(0, DealRules.Running(town.World, 0, town.City));
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Stone, 1));
        Assert.Equal(1, DealRules.Running(town.World, 0, town.City));
    }

    [Fact]
    public void An_order_whose_messenger_is_gone_waits_for_another_one()
    {
        var town = new DealTown();
        town.Town.Order(new ProposeDeal(town.City, Parts(DealPart.Peace), None));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose), Day);
        OrderSystem.Stop(town.World, town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.Propose).Entity);
        town.Run(DealSystem.Interval);
        Assert.Contains(Assert.Single(town.World.All<Deal>()).Component.State, (DealState[])[DealState.Waiting, DealState.Offered]);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose), Day);
    }

    [Fact]
    public void Nobody_can_promise_goods_that_are_not_there()
    {
        var town = new DealTown();
        Send(town, Parts(DealPart.Peace), Parts(DealPart.Goods(Good.Stone, 6)));
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, Day);
        town.World.Set(town.Ours, Stock.Empty);
        town.Town.Order(new AnswerMessenger(town.Town.Messenger(Purpose.Propose), Choice.Accept));
        town.Run(2);
        Assert.Equal(Refusal.NothingThere, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
    }

    [Fact]
    public void A_city_that_is_afraid_offers_goods_for_peace()
    {
        var town = new DealTown();
        Relations.Remember(town.World, town.City, 0, RelationPart.Fear, RelationCause.Threat, 60, 60);
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Insult, -5);
        town.Town.YearLater();
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, 3 * Day);
        var deal = Assert.Single(town.World.All<Deal>()).Component;
        Assert.Equal((town.City, DealKind.Goods, DealKind.Peace), (deal.From, deal.Gives.Items[0].Kind, deal.Gets.Items[0].Kind));
        town.Town.Answer(Purpose.Propose, Choice.Refuse);
        // It asks again only after a year.
        Assert.Null(Proposals.Choose(town.World, town.City, 0, town.Feels));
        Assert.Empty(town.World.All<Deal>());
    }

    [Fact]
    public void A_neighbor_that_trusts_us_offers_to_teach()
    {
        var town = new DealTown();
        Relations.Remember(town.World, town.City, 0, RelationPart.Trust, RelationCause.Welcome, 20);
        town.Town.YearLater();
        town.Until(() => town.Town.Messenger(Purpose.Propose) != 0, 3 * Day);
        var deal = Assert.Single(town.World.All<Deal>()).Component;
        Assert.Equal(DealKind.Knowledge, deal.Gives.Items.Single().Kind);
        Assert.NotEmpty(deal.Gets.Items);
        town.Town.Answer(Purpose.Propose, Choice.Accept);
        town.Until(() => KnowledgeRules.Knows(town.World, deal.Gives.Items[0].Piece), 2 * Day);
    }

    private static void Wrong(DealTown town, GrievanceCause cause, int points) =>
        town.World.Set(town.World.Create(), new Grievance(town.City, 0, cause, Zone.West, 0, SmallTown.At(70, 58), points, Talks.Refused, 0, 1));

    // Sends our messenger and waits until this person is home.
    private static void Propose(DealTown town, DealParts gives, DealParts gets)
    {
        town.Rest();
        Assert.Equal(Refusal.None, DealTalks.Propose(town.World, 0, town.City, gives, gets));
        // The goods come together first, and then somebody walks there and home.
        town.Until(() => town.World.All<Deal>().All(item => item.Component.From != 0 || item.Component.State is DealState.Agreed or DealState.Refused), 3 * Day);
    }

    private static void Send(DealTown town, DealParts gives, DealParts gets) =>
        Assert.True(Envoys.Send(town.World, town.City, DealTalks.Offer(town.World, town.City, 0, gives, gets)!));

    // At home, a neighbor counts only with the goods that somebody of it saw. Our messenger says what we have.
    [Fact]
    public void With_fog_a_neighbor_asks_for_goods_only_when_it_heard_of_them()
    {
        var town = new DealTown();
        Sights.Begin(town.World, new Vision(true, true));
        DealParts? Wants(bool isAtHome) => DealJudge.Of(town.World, town.City, 0, new([DealPart.Goods(Good.Stone, 1)]), DealParts.None, isAtHome: isAtHome).Wants;
        Assert.NotNull(Wants(false));
        Assert.Null(Wants(true));
        town.World.Set(town.World.Create(), StoreNews.Look(town.World, town.City, 0));
        Assert.NotNull(Wants(true));
    }
}
