using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Xunit;

namespace Terra.Play.Tests;

// The window of a deal says in time what stops it.
public sealed class DealWindowTests
{
    private static readonly Texts English = Texts.Load("en");

    private static readonly DealPart Wood = DealPart.Goods(Good.Wood, 1);

    private static Terra.Sim.Deals.Deal Offer(int from, int to, DealPart[] gives, DealPart[] gets, DealState state = DealState.Offered) =>
        new(from, to, new(gives), new(gets), state, 0);

    private static GuessLine Guess(DealTown town, DealDraft draft) => DealGuess.Of(town.World, English, draft);

    private static string? Obstacle(DealTown town, DealDraft draft) => DealGuess.Obstacle(town.World, English, draft);

    private static DealDraft Draft(DealTown town, DealPart[] gives, params DealPart[] gets)
    {
        var draft = new DealDraft(town.City);
        foreach (var (part, isOffer) in gives.Select(part => (part, true)).Concat(gets.Select(part => (part, false))))
        {
            draft.Add(isOffer, part);
        }
        return draft;
    }

    // The same words come before the offer and after it, and the same offer has no new answer in the same season.
    [Fact]
    public void A_no_says_its_reason_and_the_same_offer_again_changes_nothing()
    {
        var town = new DealTown(theirs: [(Good.Wood, 70), (Good.Bread, 90), (Good.Stone, 200)]);
        DealPart[] gives = [Wood];
        var gets = DealPart.Goods(Good.Stone, 3);
        SquareOrder? Ours() => SquareRows.Orders(town.World, English).FirstOrDefault(row => row.City == town.City);
        town.Town.Order(Draft(town, gives, gets).Order);
        town.Run(1);
        Assert.Equal("2 logs for 6 stones", Ours()!.Text);
        town.Until(() => Ours()!.State == "The messenger comes home", 2 * DealTown.Day);
        town.Until(() => Ours()!.Step == OrderStep.No, DealTown.Day);
        Assert.Equal("They said no: they want more for their stone", Ours()!.State);

        // Their own offer waits at our square.
        town.Until(() => DealRows.Waiting(town.World, town.City) != null, DealTown.Day);
        var again = Draft(town, gives, gets);
        Assert.Equal(("First change something", "They already said no to this."), (Obstacle(town, again), Guess(town, again).Words));
        var theirs = DealRows.Theirs(town.World, English, town.City)!;
        Assert.Equal(("", "Stone", 6), (theirs.Words, Assert.Single(theirs.Gives).Name, theirs.Gives[0].Amount));
        Assert.Null(theirs.Obstacle);
        town.Town.Answer(Purpose.Propose, Choice.Refuse);
    }

    [Fact]
    public void Their_offer_says_what_we_have_of_it()
    {
        var town = new DealTown();
        var deal = town.World.Create();
        town.World.Set(deal, Offer(town.City, 0, [DealPart.Peace], [DealPart.Goods(Good.Wood, 2)]));
        var person = Ownership.All<Citizen>(town.World, town.City)[0].Entity;
        town.World.Set(person, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        HaveLine Have() => Assert.Single(DealRows.Theirs(town.World, English, town.City)!.Have);
        Assert.Equal(("We have 70 logs.", false), (Have().Text, Have().IsShort));
        town.World.Set(town.Ours, Stock.Empty);
        Assert.Equal(("The stores have no wood.", true), (Have().Text, Have().IsShort));
        Assert.NotNull(DealRows.Theirs(town.World, English, town.City)!.Obstacle);
    }

    // A player who fears to lose the knowledge never teaches it, so the words stand in the window and not only in a tip.
    [Fact]
    public void The_window_says_that_we_still_know_what_we_teach()
    {
        var town = new DealTown();
        KnowledgeRules.Teach(town.World, [Piece.Mortar]);
        KnowledgeRules.Change(town.World, town.City, all => all with { Pieces = Learnings.None });
        var lesson = DealPart.Teach(Piece.Mortar);
        Assert.Equal("We still know what we teach.", DealWords.Keeps(English, Draft(town, [lesson, Wood]).Gives));
        Assert.Equal("", DealWords.Keeps(English, Draft(town, [Wood]).Gives));

        string Asked(DealPart part)
        {
            var deal = town.World.Create();
            town.World.Set(deal, Offer(town.City, 0, [Wood], [part]));
            town.World.Set(Ownership.All<Citizen>(town.World, town.City)[0].Entity, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
            return DealRows.Theirs(town.World, English, town.City)!.Keeps;
        }
        Assert.Equal("We still know what we teach.", Asked(lesson));
        Assert.Equal("", Asked(DealPart.Goods(Good.Stone, 1)));
    }

    [Fact]
    public void The_window_says_what_we_can_still_give_and_what_others_wait_for()
    {
        var town = new DealTown([(Good.Wood, 30), (Good.Bread, 90)]);
        town.Agree(0, [DealPart.Goods(Good.Wood, 12)], DealPart.Goods(Good.Bread, 1));
        var draft = new DealDraft(town.City);
        draft.Change(true, DealPart.Goods(Good.Wood, 1), DealPart.MostLoads);
        var guess = Guess(town, draft);
        Assert.Equal(("We have only 6 logs now.", "Already promised: 24 logs. The order waits until there is more.", null as bool?), (guess.Words, guess.Reason, guess.IsYes));

        // The order can wait for more, so this is no obstacle.
        Assert.Null(Obstacle(town, draft));
    }

    [Fact]
    public void An_empty_window_says_at_once_why_no_order_is_possible()
    {
        var town = new DealTown();
        Assert.Equal("First choose something", Obstacle(town, new(town.City)));
        Assert.Equal("It needs a square", Obstacle(new(squares: false), new(town.City)));
    }

    [Fact]
    public void In_the_winter_and_without_a_square_nobody_says_that_they_go()
    {
        var town = new DealTown();
        while (!Clock.IsWinter(town.World.Now))
        {
            town.Run(DealTown.Day / 4);
        }
        town.Agree(0, [DealPart.Goods(Good.Wood, 2)], DealPart.Goods(Good.Bread, 1));
        AgreedDeal Row() => Assert.Single(DealRows.Agreed(town.World, English, town.City));
        Assert.Equal(("They come in spring", "We go in spring"), (Row().Gives[0].State, Row().Gets[0].State));
        town.World.Destroy(town.Square);
        Assert.Equal("It needs a square", Row().Gets[0].State);
    }
}
