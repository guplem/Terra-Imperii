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

// The window of a deal: what can go on each side, what they will probably say, and how an agreed deal goes on.
public sealed class DealWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private static readonly DealPart Wood = DealPart.Goods(Good.Wood, 1);
    private static readonly DealPart Stone = DealPart.Goods(Good.Stone, 1);

    private static Terra.Sim.Deals.Deal Offer(int from, int to, DealPart[] gives, DealPart[] gets, DealState state = DealState.Offered) =>
        new(from, to, new(gives), new(gets), state, 0);

    private static string[] Board(DealTown town, bool isOffer, DealDraft? draft = null) =>
        [.. DealBoard.Of(town.World, English, draft ?? new(town.City), isOffer).Select(card => card.Id)];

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

    [Fact]
    public void Each_thing_goes_in_one_time_and_its_number_changes()
    {
        var draft = new DealDraft(7);
        draft.Add(true, Wood);
        draft.Add(true, Wood);
        draft.Change(true, Wood, 1);
        draft.Add(false, DealPart.Peace);
        Assert.Equal(2, draft.Chosen(true, Wood)!.Loads);

        // Peace binds both cities, so only one side can sell it. It keeps its side with each length.
        draft.Add(true, DealPart.Peace);
        draft.SetPeace(Peaces.ThreeYears);
        Assert.Equal(Peaces.ThreeYears, Assert.Single(draft.Gets.Items).Seasons);
        Assert.Single(draft.Gives.Items);
        draft.Remove(false, DealPart.Peace);
        draft.Change(true, Wood, -1);
        Assert.Equal(Wood, Assert.Single(draft.Gives.Items));
        draft.Change(true, Wood, -1);
        Assert.True(draft.IsEmpty);
        draft.Change(false, Wood, 20);
        Assert.Equal(DealPart.MostLoads, draft.Chosen(false, Wood)!.Loads);
    }

    [Fact]
    public void A_full_side_takes_nothing_more_and_says_so()
    {
        var town = new DealTown();
        var draft = Draft(town, [.. Enumerable.Range(1, DealParts.Most).Select(DealPart.Land)]);
        var before = draft.Gives;
        draft.Add(true, Wood);
        Assert.Equal((before, "No more than 6 things fit on one side."), (draft.Gives, Guess(town, draft).Words));
        draft.Remove(true, DealPart.Land(1));
        Assert.Null(draft.Limit);
        draft.Clear();
        draft.Change(true, Wood, 13);
        Assert.Equal("No more than 12 trips for one good.", Guess(town, draft).Words);
    }

    [Fact]
    public void The_board_shows_only_what_can_still_go_on_this_side()
    {
        var town = new DealTown([(Good.Wood, 70), (Good.Bread, 90)], [(Good.Stone, 40), (Good.Bread, 90)]);
        Assert.Equal((true, false, true), (Board(town, true).Contains("Wood"), Board(town, true).Contains("Stone"), Board(town, false).Contains("Stone")));
        Assert.DoesNotContain("Land", Board(town, false));
        town.Guest(true);
        DealCard Land(bool isOffer) => DealBoard.Of(town.World, English, new(town.City), isOffer).Single(card => card.Id == "Land");
        Assert.Equal(("Land", "It goes away: hut", "It stays: hut"), (Land(true).Name, Land(true).Line, Land(false).Line));

        // What is in the deal is a card and no tile. A peace on one side is no tile of the other one.
        var draft = Draft(town, [Wood], DealPart.Peace);
        Assert.DoesNotContain("Wood", Board(town, true, draft));
        Assert.DoesNotContain("Peace", Board(town, true, draft));
        Assert.Contains("Wood", Board(town, true));

        // A lesson that opens a building comes first, and each one is something that they know.
        var known = KnowledgeRules.Of(town.World, town.City)!;
        var lessons = DealBoard.Of(town.World, English, new(town.City), false).Where(card => card.Part.Kind == DealKind.Knowledge).ToArray();
        Assert.NotEmpty(lessons);
        Assert.All(lessons, card => Assert.True(card.Name == "Lesson" && card.Line.Length > 0 && known.Knows(card.Part.Piece)));
    }

    [Fact]
    public void While_a_peace_goes_on_the_board_has_only_a_longer_one()
    {
        var town = new DealTown();
        DealPart? Peace() => DealBoard.Of(town.World, English, new(town.City), false).FirstOrDefault(card => card.Id == "Peace")?.Part;
        Assert.Equal(Peaces.Year, Peace()!.Seasons);
        town.Agree(0, [DealPart.PeaceFor(Peaces.Year)]);
        Assert.Equal(Peaces.ThreeYears, Peace()!.Seasons);
        Assert.False(DealBoard.IsPossible(town.World, new(town.City), Peaces.Season));
        town.Agree(0, [DealPart.PeaceFor(Peaces.ThreeYears)]);
        Assert.Null(Peace());
    }

    [Fact]
    public void The_window_says_what_they_will_think_and_why()
    {
        var town = new DealTown();
        var draft = new DealDraft(town.City);
        Assert.Equal((English["deal.guess.empty"], "First choose something"), (Guess(town, draft).Words, Obstacle(town, draft)));
        draft.Change(false, Stone, 1);
        draft.Change(true, Wood, 1);
        draft.Change(false, Stone, 3);
        Assert.Equal(("They will probably want more.", false), (Guess(town, draft).Words, Guess(town, draft).IsYes));
        Assert.Null(Obstacle(town, draft));
        draft.Change(true, Wood, 6);
        Assert.Equal(("They will probably say yes.", true), (Guess(town, draft).Words, Guess(town, draft).IsYes));

        town.Town.Order(draft.Order);
        town.Run(1);
        Assert.Equal("The messenger is not back yet", Obstacle(town, draft));

        // A present needs no messenger.
        Assert.Null(Obstacle(town, Draft(town, [Wood])));
        Assert.Equal(("You ask for nothing: it is a present.", true), (Guess(town, Draft(town, [Wood])).Words, Guess(town, Draft(town, [Wood])).Reason.Contains("Trust +", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_words_name_what_they_need_for_themselves()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        var draft = Draft(town, [DealPart.Goods(Good.Wood, 4)], DealPart.Peace, Stone);
        Assert.Equal("They will probably say no: they need their stone.", Guess(town, draft).Words);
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
    public void An_agreed_deal_shows_both_sides_until_all_is_done()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Wood, 3)], DealPart.Goods(Good.Stone, 1), DealPart.Peace);
        AgreedDeal Row() => Assert.Single(DealRows.Agreed(town.World, English, town.City));
        Assert.Equal(("Agreed deal", "They come for it", "0 of 6"), (Row().Title, Row().Gives[0].State, Row().Gives[0].Count));
        Assert.Equal(("They bring it", "0 of 2"), (Row().Gets[0].State, Row().Gets[0].Count));

        // Four seasons to carry, and the winter does not count. The peace ends after one year, so it has its own end.
        Assert.Equal(("Before: Summer, year 2", "Until: Spring, year 2", ""), (Row().Gives[0].More, Row().Gets[1].State, Row().Gets[1].Count));
        town.Until(() => town.World.All<Promise>().Count == 1, 3 * DealTown.Day);

        // The peace still lasts, and what is done stays in sight.
        Assert.Equal(("They have it", "6 of 6", Level.Good), (Row().Gives[0].State, Row().Gives[0].Count, Row().Gives[0].Level));
        Assert.Equal(("Here already", "2 of 2"), (Row().Gets[0].State, Row().Gets[0].Count));

        // The page of the neighbor lists only payments beside the deals.
        Assert.Empty(RelationWords.Deals(town.World, English, town.City));
        Assert.NotEqual(English["deal.none"], RelationWords.NextDeal(town.World, English, town.City, []));
    }

    [Fact]
    public void What_never_came_does_not_look_done()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Goods(Good.Stone, 3)], DealPart.Peace);
        var (promise, known) = town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods);
        town.World.Set(promise, known with { Left = 2 });
        DealRules.Forget(town.World, promise);
        var line = Assert.Single(Assert.Single(DealRows.Agreed(town.World, English, town.City)).Gives);
        Assert.Equal(("Never came", "2 of 6", Level.Bad), (line.State, line.Count, line.Level));
    }

    [Fact]
    public void A_present_goes_with_our_own_people()
    {
        var town = new DealTown();
        var draft = Draft(town, [DealPart.Goods(Good.Wood, 5)]);
        Assert.False(draft.IsOnTheWay(town.World));
        town.Town.Order(draft.Order);
        town.Run(1);

        // The rules can say no, so the window keeps the draft until somebody has it.
        Assert.True(draft.IsOnTheWay(town.World));
        Assert.True(draft.IsEmpty);
        Assert.False(draft.IsOnTheWay(town.World));
        var row = Assert.Single(DealRows.Agreed(town.World, English, town.City));
        Assert.Equal(("Present", "We bring it", "0 of 10", false), (row.Title, row.Gives[0].State, row.Gives[0].Count, row.IsBreach));
    }

    [Fact]
    public void The_page_says_what_a_broken_word_costs()
    {
        var town = new DealTown();
        var paid = town.Agree(0, [Wood], DealPart.Goods(Good.Stone, 6));
        AgreedDeal Row() => DealRows.Agreed(town.World, English, town.City).Single(row => row.Id == paid.Id);
        Assert.True(Row().IsBreach);
        town.Until(() => town.World.All<Promise>().All(item => item.Component.Giver != 0), 2 * DealTown.Day);

        // We did our part, so we can let them go.
        Assert.False(Row().IsBreach);
        Assert.Contains("nobody is angry", Row().Cost, StringComparison.Ordinal);

        // A deal that nobody of us can break has no such cost, and nobody owes a present.
        string? Cost(DealDraft draft) => DealWords.Cost(town.World, English, draft);
        Assert.Null(Cost(new(town.City)));
        Assert.Null(Cost(Draft(town, [], Wood)));
        Assert.Null(Cost(Draft(town, [Wood])));
        Assert.DoesNotContain("doors", Cost(Draft(town, [Wood], Stone)), StringComparison.Ordinal);
        Assert.Contains("doors", Cost(Draft(town, [Wood], DealPart.Peace)), StringComparison.Ordinal);

        // With one neighbor, nobody else hears of it.
        Assert.DoesNotContain("other cities", DealWords.Cost(town.World, English, true), StringComparison.Ordinal);
        town.Town.City(60, 20, "Cumae");
        Assert.Contains("other cities", DealWords.Cost(town.World, English, true), StringComparison.Ordinal);
    }

    [Fact]
    public void A_place_for_ever_has_no_last_day()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        town.Agree(town.City, [DealPart.Land(house.Id)]);
        Assert.Equal("For ever", Assert.Single(Assert.Single(DealRows.Agreed(town.World, English, town.City)).Gets).State);
    }

    [Fact]
    public void A_notice_about_a_deal_opens_the_page_with_the_reason()
    {
        Terra.Play.Words.Notice Of(NoticeKind kind) => new("", 0, Key: $"notice.{kind}");
        Assert.All((NoticeKind[])[NoticeKind.DealAgreed, NoticeKind.DealRefused, NoticeKind.DealLapsed, NoticeKind.PartLapsed], kind =>
            Assert.True(RelationWords.IsOnThePage(Of(kind)) && RelationWords.IsAboutDeals(Of(kind))));
        Assert.False(RelationWords.IsAboutDeals(Of(NoticeKind.DoorsClosed)));
    }

    [Fact]
    public void In_the_fog_the_window_tells_no_secret_and_says_when_we_saw_it()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        town.Run((5 * Calendar.TicksPerDay) + 10);
        Assert.DoesNotContain("Stone", Board(town, false));
        Sights.Begin(town.World, new Vision(true, true));
        Assert.Contains("Stone", Board(town, false));
        var draft = Draft(town, [DealPart.Goods(Good.Wood, 2)], DealPart.Goods(Good.Bread, 1));

        // Nobody finds the way to a city that we do not know.
        Assert.Equal("We do not know where they live", Obstacle(town, draft));
        Sights.Tell(town.World, town.City, 0, Teller.Friend);
        Assert.Equal(("We do not know what they will say.", "Nobody of us saw their stores.", null), (Guess(town, draft).Words, Guess(town, draft).Reason, Guess(town, draft).IsYes));

        var news = town.World.Create();
        var seen = StoreNews.Look(town.World, 0, town.City) with { Seen = (4 * Calendar.TicksPerDay) + 100, Wood = 0, FoodDays = 2_000 };
        town.World.Set(news, seen);
        Assert.Equal(("They will probably say yes.", "In spring they were short of wood."), (Guess(town, draft).Words, Guess(town, draft).Reason));
        town.World.Set(news, seen with { Seen = 100 });
        Assert.Equal("More than a year ago they were short of wood.", Guess(town, draft).Reason);
        draft.Add(false, DealPart.Family);
        Assert.Equal("From here, nobody knows if they have room for a family.", Guess(town, draft).Reason);
    }

    [Fact]
    public void Two_deals_are_enough_and_empty_stores_promise_nothing()
    {
        var town = new DealTown([(Good.Bread, 90)]);
        Assert.Equal("The stores do not have so much", Obstacle(town, Draft(town, [Wood], Stone)));
        var draft = Draft(town, [DealPart.Goods(Good.Bread, 1)], Stone);

        // A peace and news only last, so they stop nothing.
        town.Agree(town.City, [DealPart.Peace]);
        town.Agree(town.City, [DealPart.View]);
        Assert.Null(Obstacle(town, draft));
        town.Agree(town.City, [Stone], DealPart.Goods(Good.Bread, 1));
        town.Agree(town.City, [Stone], DealPart.Goods(Good.Bread, 1));
        Assert.Equal("Two deals go on already", Obstacle(town, draft));
    }

    [Fact]
    public void The_face_beside_the_name_has_words()
    {
        var town = new DealTown();
        (Level, string) Mood(int trust, Stance stance = Stance.Open)
        {
            Relations.Change(town.World, town.City, 0, relation => relation with { Reasons = new([new(RelationPart.Trust, RelationCause.Gift, 10 * trust)]), Stance = stance });
            return RelationWords.Mood(town.World, English, town.City);
        }
        Assert.Equal((Level.Good, "We get on well"), Mood(5));
        Assert.Equal((Level.Good, "They trust us"), Mood(40));
        Assert.Equal((Level.Low, "They do not trust us"), Mood(-20));
        Assert.Equal((Level.Bad, "They do not trust us"), Mood(5, Stance.Closed));
        town.World.Set(town.World.Create(), new Grievance(town.City, 0, GrievanceCause.Trees, Zone.West, 0, Terra.Sim.Tests.SmallTown.At(70, 58), 20, Talks.Refused, 0, 1));
        Assert.Equal((Level.Low, "They have complaints"), Mood(5));
    }

    [Fact]
    public void The_page_says_that_there_is_a_war()
    {
        var town = new DealTown();
        Wars.Begin(town.World, town.City, 0);
        Assert.Equal(("There is a war", true), RelationWords.StanceOf(town.World, English, town.City));
    }

    [Fact]
    public void A_messenger_says_the_whole_deal_and_an_empty_store_cannot_accept()
    {
        var town = new DealTown();
        var deal = town.World.Create();
        town.World.Set(deal, Offer(town.City, 0, [DealPart.Peace], [DealPart.Goods(Good.Wood, 2)]));
        var person = Ownership.All<Citizen>(town.World, town.City)[0].Entity;
        town.World.Set(person, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        Assert.Contains(" proposes a deal. We give you peace for one year. You give us 4 logs", MessengerWords.Says(town.World, English, person.Id), StringComparison.Ordinal);
        Assert.DoesNotContain(MessengerWords.Answers(town.World, English, person.Id), answer => answer.Obstacle is not null);
        town.World.Set(town.Ours, Stock.Empty);
        Assert.Contains(MessengerWords.Answers(town.World, English, person.Id), answer => answer.Obstacle is not null);
    }

    // They began the deal, so the window did not say it before.
    [Fact]
    public void The_answer_to_their_offer_says_that_a_lesson_sleeps()
    {
        var town = new DealTown();
        var deal = town.World.Create();
        town.World.Set(deal, Offer(town.City, 0, [DealPart.Teach(Piece.Bricks)], [DealPart.Goods(Good.Stone, 6)]));
        var person = Ownership.All<Citizen>(town.World, town.City)[0].Entity;
        town.World.Set(person, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        string Yes() => MessengerWords.Answers(town.World, English, person.Id).Single(answer => answer.Choice == Choice.Accept).Result;
        Assert.DoesNotContain("stage", Yes() + MessengerWords.Says(town.World, English, person.Id), StringComparison.Ordinal);
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(0, 0));
        Assert.EndsWith("Fired bricks: useful only from the stage Town on.", Yes(), StringComparison.Ordinal);

        // It stands in the message too, so nobody must find the tip of the button.
        Assert.EndsWith(". Fired bricks: useful only from the stage Town on", MessengerWords.Says(town.World, English, person.Id), StringComparison.Ordinal);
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

    [Fact]
    public void Each_part_and_each_answer_of_a_deal_has_words()
    {
        DealKind[] others = [DealKind.Peace, DealKind.Land, DealKind.Knowledge, DealKind.People, DealKind.View];
        string[] keys =
        [
            .. Enum.GetValues<Objection>().Where(why => why is not (Objection.None or Objection.TooLittle)).Select(why => $"deal.why.{why}"),
            .. GoodKinds.Traded.Select(good => $"deal.their.{good}"),
            .. others.SelectMany(kind => (string[])[$"deal.card.{kind}", $"deal.their.{kind}", $"deal.done.{kind}"]),
            .. others.Except([DealKind.Peace, DealKind.View]).SelectMany(kind => (string[])[$"deal.state.{kind}.ours", $"deal.state.{kind}.theirs"]),
            .. Peaces.Lengths.SelectMany(length => (string[])[$"deal.length.{length}", $"deal.length.{length}.help", $"deal.part.Peace.{length}"]),
            .. Enum.GetValues<Season>().Select(season => $"deal.when.{season}"),
        ];
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }

    // The person decided it: a deal has one turn, and nobody answers an offer with another price (#537).
    [Theory]
    [InlineData("es", "contraoferta", "Volver", "Cada estación")]
    [InlineData("en", "counter offer", "counteroffer", "Each season")]
    public void No_word_speaks_of_a_second_turn(string language, params string[] banned)
    {
        var texts = Texts.Load(language);
        Assert.Equal([], texts.Keys.Where(key => banned.Any(word => (key.StartsWith("deal.", StringComparison.Ordinal) ? $"{texts[key]}" : "").Contains(word, StringComparison.OrdinalIgnoreCase))));
    }
}
