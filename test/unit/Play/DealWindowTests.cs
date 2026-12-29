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
    private static readonly DealPart Stone = DealPart.Goods(Good.Stone, 1);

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
        Assert.Null(DealRows.Ours(town.World, English, town.City));
        town.Town.Order(Draft(town, gives, gets).Order);
        town.Run(1);
        var line = DealRows.Ours(town.World, English, town.City)!;
        Assert.Equal(("2 logs for 6 stones", "The messenger walks there", false), (line.Text, line.State, line.IsRefused));
        town.Until(() => DealRows.Ours(town.World, English, town.City)!.State == "The messenger comes home", DealTown.Day);
        town.Until(() => DealRows.Ours(town.World, English, town.City)!.IsRefused, DealTown.Day);
        Assert.Equal("They said no: they want more for their stone", DealRows.Ours(town.World, English, town.City)!.State);

        // Their own offer waits at our store.
        town.Until(() => DealRows.Waiting(town.World, town.City) != null, DealTown.Day);
        var again = Draft(town, gives, gets);
        Assert.Equal(("First answer their offer", "They already said no to this."), (Obstacle(town, again), Guess(town, again).Words));
        var theirs = DealRows.Theirs(town.World, English, town.City)!;
        Assert.Equal(("", "Stone", 6), (theirs.Words, Assert.Single(theirs.Gives).Name, theirs.Gives[0].Amount));
        Assert.Null(theirs.Obstacle);
        town.Town.Answer(Purpose.Propose, Choice.Refuse);
        Assert.Equal("First change something", Obstacle(town, again));
        town.Until(() => DealRows.Ours(town.World, English, town.City) == null, 2 * DealTown.Day);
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

    [Fact]
    public void After_a_yes_to_another_offer_the_old_no_goes_away()
    {
        var town = new DealTown(theirs: [(Good.Wood, 70), (Good.Bread, 90), (Good.Stone, 200)]);
        town.Town.Order(Draft(town, [Wood], DealPart.Goods(Good.Stone, 3)).Order);
        town.Until(() => DealRows.Ours(town.World, English, town.City) is { IsRefused: true }, DealTown.Day);
        town.Run(1);
        town.Agree(town.City, [Stone], Wood);
        Assert.Null(DealRows.Ours(town.World, English, town.City));
    }

    [Fact]
    public void The_window_says_what_we_can_still_give_and_what_others_wait_for()
    {
        var town = new DealTown([(Good.Wood, 30), (Good.Bread, 90)]);
        town.Agree(0, [DealPart.Goods(Good.Wood, 12)], DealPart.Goods(Good.Bread, 1));
        var draft = new DealDraft(town.City);
        draft.Change(true, DealPart.Goods(Good.Wood, 1), 11);
        var guess = Guess(town, draft);
        Assert.Equal(("We can give only 6 logs.", "Already promised: 24 logs.", null as bool?), (guess.Words, guess.Reason, guess.IsYes));
        Assert.Equal("The stores do not have so much", Obstacle(town, draft));
    }

    [Fact]
    public void An_empty_window_says_at_once_why_no_messenger_can_go()
    {
        var town = new DealTown();
        Assert.Equal("First choose something", Obstacle(town, new(town.City)));
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Bread, 1));
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Stone, 1));
        Assert.Equal("Two deals go on already", Obstacle(town, new(town.City)));
        Assert.Equal("Only a present can go now: goods for nothing.", Guess(town, new(town.City)).Reason);
        var present = new DealDraft(town.City);
        present.Add(true, DealPart.Goods(Good.Stone, 1));
        town.Rest();
        Assert.Null(Obstacle(town, present));
    }

    [Fact]
    public void A_pause_takes_the_place_of_the_words_about_the_carriers()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Wood, 2)], DealPart.Goods(Good.Bread, 1));
        town.Until(() => town.World.All<Agreement>().Count > 0, DealTown.Day);
        foreach (var (entity, debt) in town.World.All<Agreement>())
        {
            town.World.Set(entity, debt with { Pause = Pause.Winter });
        }
        Assert.StartsWith("The carriers rest in the winter", Assert.Single(Assert.Single(DealRows.Agreed(town.World, English, town.City)).Gives).State, StringComparison.Ordinal);
    }
}
