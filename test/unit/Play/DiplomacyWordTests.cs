using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DiplomacyWordTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly Texts English = Texts.Load("en");
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Fact]
    public void Each_answer_has_a_result_and_each_level_a_meaning()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            var keys = Enum.GetValues<Purpose>().SelectMany(purpose => Journey.ChoicesOf(purpose).Select(choice => $"result.{purpose}.{choice}"))
                .Concat(((string[])["Trust", "Fear", "Trade", "Grievances"]).SelectMany(part => Enumerable.Range(0, 3).Select(step => $"level.{part}.{step}")));
            Assert.Equal([], keys.Where(key => !texts.Has(key)));
        }
    }

    [Fact]
    public void A_messenger_at_the_store_speaks_and_offers_answers_with_their_results()
    {
        var (town, _, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => MessengerWords.Coming(town.World).Any(), 2 * Day);
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), notice => notice.Key == "notice.MessengerWaits");
        Assert.Null(MessengerWords.Waiting(town.World));
        var veii = NeighborNews.Known(town.World).Single();
        town.Until(() => MessengerWords.Waiting(town.World) is not null, Day);
        var person = MessengerWords.Waiting(town.World)!.Value;
        Assert.Contains("Veii", MessengerWords.Says(town.World, English, person), StringComparison.Ordinal);
        Assert.Equal(("A messenger waits", Level.Low, person), (RelationBrief.Now(town.World, English, veii).Words, RelationBrief.Now(town.World, English, veii).Level, RelationBrief.Now(town.World, English, veii).Helper));
        Assert.Empty(RelationWords.Character(town.World, English, Ownership.Of(town.World, new(person))));
        Assert.Equal(("Lives in Veii", "Waits for an answer"), (PersonWords.Job(town.World, English, person), PersonWords.Doing(town.World, English, person)));
        Assert.Contains(CityWords.AllNotices(town.World, English), notice => notice.Target == person && notice.Text == "A messenger from Veii waits for your answer, and leaves before dark");
        Assert.Equal(English["messenger.patience"], MessengerWords.Patience(town.World, English, person));
        var answers = MessengerWords.Answers(town.World, English, person);
        Assert.Equal([Choice.Welcome, Choice.SendAway], answers.Select(answer => answer.Choice));
        Assert.Equal(new Effect("Trust +8", true, true), Assert.Single(answers[0].Effects));
        Assert.False(answers[1].Effects[0].IsGood);
        Assert.All(answers, answer => Assert.Null(answer.Obstacle));
        town.Order(MessengerWords.Answer(person, Choice.Welcome));
        town.Run(2);
        Assert.Null(MessengerWords.Waiting(town.World));
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), notice => notice.Text.Contains("waits for your answer", StringComparison.Ordinal));
        Assert.StartsWith("Your answer is on its way to Veii", RelationWords.Summary(town.World, English, NeighborNews.Known(town.World).Single()), StringComparison.Ordinal);
        Assert.Equal("Goes home with the answer", PersonWords.Doing(town.World, English, person));
    }

    [Theory]
    [InlineData(600, ".soon")]
    [InlineData(2_000, ".day")]
    [InlineData(Clock.NightStart, "")]
    public void The_notice_says_when_the_messenger_leaves_and_only_what_is_true(int wait, string key)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var person = Ownership.All<Needs>(town.World, city)[0].Entity;
        town.World.Set(person, new Journey(0, Purpose.Warn, 0, Stage.Wait, town.World.Now, Load.None, Load.None, Until: town.World.Now + wait));
        Assert.Contains(CityWords.AllNotices(town.World, English), notice => notice.Text == English[$"notice.MessengerWaits{key}", "Veii"]
            && notice.Line == (key == ".soon" ? "The messenger leaves soon" : "Messenger from Veii"));
        Assert.Equal(English["messenger.patience.no"], MessengerWords.Patience(town.World, English, person.Id));
    }

    [Theory]
    [InlineData(300, "Leaves early tomorrow")]
    [InlineData(-900, "Leaves in spring")]
    public void An_order_says_when_its_messenger_leaves(int beforeDark, string words)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.WaitUntil(beforeDark > 0 ? Clock.NightStart - beforeDark : (3 * Calendar.TicksPerSeason) + beforeDark);
        Assert.Equal(words, DealRows.Leaves(town.World, English, city, false));
    }

    [Fact, Trait("Time", "Long")]
    public void An_answer_that_needs_goods_says_when_they_are_missing()
    {
        var (town, city, ours, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        town.Building(BuildingType.Quarry, 78, 60);
        town.Answer(Purpose.Complain, Choice.Refuse);
        town.Until(() => town.Messenger(Purpose.Warn) != 0, 5 * Day);
        town.World.Set(ours, Stock.Empty);
        var answers = MessengerWords.Answers(town.World, English, town.Messenger(Purpose.Warn));
        Assert.NotNull(answers.Single(answer => answer.Choice == Choice.Pay).Obstacle);
        Assert.Contains(answers.Single(answer => answer.Choice == Choice.Refuse).Effects, effect => effect is { Text: "They close their doors", IsGood: false });
        Assert.Contains("stone pit", MessengerWords.Says(town.World, English, town.Messenger(Purpose.Warn)), StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_shows_each_part_with_its_reasons_and_its_change()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        Assert.Equal((city, "Veii"), (NeighborNews.Known(town.World).Single(), RelationWords.Name(town.World, city)));
        Assert.StartsWith("You do not know each other", RelationWords.Summary(town.World, English, city), StringComparison.Ordinal);
        town.Answer(Purpose.Greet, Choice.Welcome);
        town.Building(BuildingType.Quarry, 68, 53);
        town.Run(600);
        var meters = RelationWords.Meters(town.World, English, city).ToDictionary(meter => meter.Name);
        Assert.Equal((8, 8), (meters["Trust"].Value, meters["Trust"].Change));
        Assert.Equal("Your first meeting was friendly", meters["Trust"].Reasons[0].Text);
        Assert.Equal(8, meters["Trust"].Past[^1]);
        Assert.StartsWith("Stone pit west of their homes", meters["Grievances"].Reasons[0].Text, StringComparison.Ordinal);
        Assert.NotNull(meters["Grievances"].Reasons[0].At);
        Assert.Equal(Level.Bad, meters["Grievances"].Level);
        Assert.Equal("Stone pit on their land", RelationBrief.Bad([.. meters.Values])[0].Brief);
        Assert.Equal(Level.Low, RelationWords.LevelOf(town.World, city));
    }

    [Fact]
    public void A_notice_about_the_trade_opens_the_page_and_one_about_a_messenger_goes_to_the_place()
    {
        Assert.True(RelationWords.IsOnThePage(new("", 0, Key: "notice.TradeStopped")));
        Assert.False(RelationWords.IsOnThePage(new("", 0, Key: "notice.MessengerWaits")));
    }

    [Fact]
    public void Payments_and_presents_say_how_much_it_is()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var agreement = town.World.Create();
        town.World.Set(agreement, new Agreement(city, 0, Load.None, new(Good.Wood, 2), 3, 90 * Day, 90 * Day));
        var debt = Assert.Single(RelationWords.Deals(town.World, English, city));
        Assert.Equal(("You owe them 6 logs", "They come for it. 3 trips to go", false), (debt.Text, debt.State, debt.IsView));
        Assert.Equal([("You owe", "6")], debt.Goods.Select(line => (line.Title, line.Signs[0].Number)));
        var draft = new DealDraft(city);
        draft.Add(true, DealPart.Goods(Good.Bread, 1));
        var promised = DealGuess.Of(town.World, English, draft).Reason;
        town.Order(draft.Order);
        town.Until(() => town.Feels(city).Trust > 0, Day);
        Assert.StartsWith($"Trust +{town.Feels(city).Trust}", promised, StringComparison.Ordinal);
    }

    // The goods stand below the words as signs, so the words do not repeat them.
    [Fact]
    public void A_messenger_with_a_need_shows_what_goes_and_what_comes()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var offer = town.World.Create();
        town.World.Set(offer, new Deal(city, 0, new([DealPart.Goods(Good.Wood, 3)]), new([DealPart.Goods(Good.Stone, 4)]), DealState.Offered, 0));
        var person = town.World.Create();
        town.World.Set(person, new Owner(city));
        town.World.Set(person, new Journey(0, Purpose.Propose, offer.Id, Stage.Wait, town.World.Now, Load.None, Load.None, Tone: Trait.Proud, Topic: Topic.Material));
        Assert.Equal("Veii wants to build, and we have no place to dig stone. Can you sell us some?", MessengerWords.Says(town.World, English, person.Id));
        Assert.Equal([(Good.Wood, "6"), (Good.Stone, "8")], MessengerWords.Goods(town.World, English, person.Id).Select(line => (line.Signs[0].Good, line.Signs[0].Number)));
        Assert.EndsWith(English["deal.cost"], MessengerWords.Answers(town.World, English, person.Id)[0].Result, StringComparison.Ordinal);
        town.World.Set(person, new Journey(0, Purpose.Greet, 0, Stage.Wait, town.World.Now, Load.None, new(Good.Wood, 1), Tone: Trait.Open));
        Assert.Empty(MessengerWords.Goods(town.World, English, person.Id));
    }

    [Fact]
    public void A_messenger_about_trees_names_the_whole_price_and_the_talks_show_the_character()
    {
        var (town, city, ours, _) = Neighbors.Two(Full, Fed);
        town.Answer(Purpose.Greet, Choice.Welcome);
        Assert.Single(RelationWords.Character(town.World, English, city));

        // The words about the yard, the prices and the pay are only for a city that shows them.
        string Says(int greed)
        {
            town.World.Set(new Entity(city), Character.Usual with { Greed = greed });
            return RelationWords.Character(town.World, English, city)[0];
        }
        Assert.Contains("high prices", Says(70), StringComparison.Ordinal);
        Assert.Contains("a little greedy", Says(69), StringComparison.Ordinal);
        Assert.Contains("a little proud", Says(31), StringComparison.Ordinal);
        Assert.Contains("pay their own workers well", Says(30), StringComparison.Ordinal);
        var person = town.World.All<Journey>().Select(item => item.Entity.Id).DefaultIfEmpty(town.World.Create().Id).First();
        var trees = town.World.Create();
        town.World.Set(trees, new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 60), 20, Talks.None, 0));
        town.World.Set(new(person), new Journey(0, Purpose.ComplainOfTrees, trees.Id, Stage.Wait, town.World.Now, Load.None, new(Good.Wood, 2), Tone: Trait.Hot, Loads: 4));
        town.World.Set(new(person), new Owner(city));
        Assert.Contains("Pay 8 logs", MessengerWords.Says(town.World, English, person), StringComparison.Ordinal);
        town.World.Set(ours, new Stock(Amounts.Of((Good.Wood, 7))));
        var pay = MessengerWords.Answers(town.World, English, person).Single(answer => answer.Choice == Choice.Pay);
        Assert.Contains("8 logs", pay.Title, StringComparison.Ordinal);
        Assert.NotNull(pay.Obstacle);
        Assert.Equal(("Pay", "7/8", true), (pay.Price!.Title, pay.Price.Signs[0].Number, pay.Price.Signs[0].IsMissing));
        Assert.Null(MessengerWords.Answers(town.World, English, person).Single(answer => answer.Choice == Choice.Refuse).Price);
    }

    [Theory]
    [InlineData(Stage.Go, Choice.None, "talks.None")]
    [InlineData(Stage.Wait, Choice.None, "talks.waits")]
    [InlineData(Stage.Wait, Choice.Refuse, "talks.answered")]
    [InlineData(Stage.Return, Choice.Refuse, "talks.answered")]
    [InlineData(Stage.Return, Choice.None, "talks.unanswered")]
    public void A_wrong_says_what_happened_as_soon_as_the_messenger_spoke(Stage stage, Choice answer, string key)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var mill = town.Building(BuildingType.Mill, 78, 60);
        var wrong = town.World.Create();
        town.World.Set(wrong, new Grievance(
            city, 0, GrievanceCause.Building, Zone.West, mill.Id, town.World.Get<Building>(mill).Middle, 20, Talks.None, 0));
        town.World.Set(town.World.Create(), new Journey(0, Purpose.Complain, wrong.Id, stage, 0, Load.None, Load.None, answer));

        // A carrier with the same number as subject has nothing to do with it.
        town.World.Set(town.World.Create(), new Journey(0, Purpose.Trade, wrong.Id, Stage.Return, 0, Load.None, Load.None));
        var reason = RelationWords.Meters(town.World, English, city).Single(meter => meter.Name == "Grievances").Reasons[0];
        Assert.EndsWith(English[key], reason.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_speech_of_a_messenger_ends_with_one_sign()
    {
        Assert.Equal("“How is life here?”", MessengerWords.Quote("How is life here?"));
        Assert.Equal("“We are neighbors.”", MessengerWords.Quote("We are neighbors"));
    }

    [Fact]
    public void Goods_that_wait_say_why_and_the_summary_does_not_call_them_on_the_way()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var agreement = town.World.Create();
        var trade = new Agreement(city, 0, new(Good.Bread, 3), new(Good.Wood, 1), 3, 90 * Day, 90 * Day, Carriers: 2);
        town.World.Set(agreement, trade);
        var running = RelationWords.Summary(town.World, English, city);
        town.World.Set(agreement, trade with { Pause = Pause.WeNeedOurs });
        var deal = Assert.Single(RelationWords.Deals(town.World, English, city));
        Assert.Equal((English["trade.WeNeedOurs"], true), (deal.State, deal.IsWaiting));
        Assert.NotEqual(running, RelationWords.Summary(town.World, English, city));
        Assert.Equal(English["summary.trade-waits"], RelationWords.Summary(town.World, English, city));
    }

    [Fact]
    public void Behind_closed_doors_nobody_threatens_to_close_them()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var person = town.World.Create();
        town.World.Set(person, new Owner(city));
        town.World.Set(town.World.Create(), new Relation(city, 0, RelationReasons.None, Stance.Closed, 0, 0));
        var mill = town.Building(BuildingType.Mill, 78, 60);
        foreach (var purpose in new[] { Purpose.Warn, Purpose.WarnOfTrees, Purpose.ComplainOfViolence })
        {
            var isMill = purpose == Purpose.Warn;
            var wrong = town.World.Create();
            town.World.Set(wrong, new Grievance(
                city, 0, isMill ? GrievanceCause.Building : purpose == Purpose.WarnOfTrees ? GrievanceCause.Trees : GrievanceCause.Violence, Zone.West, isMill ? mill.Id : 0,
                town.World.Get<Building>(mill).Middle, 20, Talks.Failed, 0, 2));
            town.World.Set(person, new Journey(0, purpose, wrong.Id, Stage.Wait, town.World.Now, Load.None, new(Good.Wood, 2), IsClosed: true));
            var answers = MessengerWords.Answers(town.World, English, person.Id);
            Assert.NotEmpty(answers);
            Assert.DoesNotContain("They close their doors", answers.SelectMany(answer => answer.Effects).Select(effect => effect.Text));
            Assert.DoesNotContain(answers, answer => answer.Result.StartsWith("result.", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Closed_doors_always_say_what_opens_them()
    {
        var (town, city, _, theirs) = Neighbors.Two(Full, Fed);
        town.World.Set(town.World.Create(), new Relation(city, 0, RelationReasons.None, Stance.Closed, 0, 0));
        string Summary() => RelationWords.Summary(town.World, English, city);
        Assert.EndsWith("One load as a present opens the doors.", Summary(), StringComparison.Ordinal);
        town.World.Set(town.World.Create(), new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 60), 24, Talks.Failed, 0, 2));
        Assert.EndsWith("About 2 loads as a present pay for everything and open the doors.", Summary(), StringComparison.Ordinal);
        var draft = new DealDraft(city);
        draft.Add(true, DealPart.Goods(Good.Wood, 1));
        Assert.Contains("Grievances −", DealGuess.Of(town.World, English, draft).Reason, StringComparison.Ordinal);
        town.Run(60);
        Assert.Contains(CityWords.AllNotices(town.World, English), notice =>
            notice.Key == "notice.NoFamilies" && notice.Text.EndsWith(RelationWords.WayOut(town.World, English, city), StringComparison.Ordinal));

        var mill = town.Building(BuildingType.Mill, 78, 60);
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.West, mill.Id, town.World.Get<Building>(mill).Middle, 20, Talks.Failed, 0, 2, true));
        Assert.Contains("Take our buildings off their land", Summary(), StringComparison.Ordinal);

        // Nobody lives there any more, so nothing is closed and nothing can open.
        foreach (var (person, _) in Ownership.All<Citizen>(town.World, city))
        {
            town.World.Destroy(person);
        }
        Assert.Equal("Nobody lives in Veii any more.", Summary());
        Assert.Equal(("The houses are empty", false), RelationWords.StanceOf(town.World, English, city));
        Assert.True(town.World.Has<Building>(theirs));
    }

    [Fact]
    public void A_messenger_whose_matter_is_solved_says_thank_you_and_asks_for_nothing()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var mill = town.Building(BuildingType.Mill, 78, 60);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        var person = town.Messenger(Purpose.Complain);
        Assert.Contains("mill", MessengerWords.Says(town.World, English, person), StringComparison.Ordinal);
        town.World.Destroy(mill);
        Assert.Equal(English["message.solved"], MessengerWords.Says(town.World, English, person));
        Assert.Empty(MessengerWords.Answers(town.World, English, person));
        town.Run(120);
        Assert.False(MessengerWords.IsAnswerOnTheWay(town.World, city));
    }

    [Fact]
    public void In_the_fog_the_reasons_say_who_told_them_and_what_they_did_not_see_yet()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        // Its land reaches far to the north, where nobody lives.
        town.Site(BuildingType.Temple, 52, 3).For(town, city);
        town.Meet(city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        var quarry = town.Building(BuildingType.Quarry, 62, 5);
        var trader = Ownership.All<Citizen>(town.World, city)[0].Entity;
        town.World.Set(trader, SmallTown.At(66, 9));
        town.World.Set(trader, new Journey(Ownership.FirstCity, Purpose.Trade, 0, Stage.Return, town.World.Now, Load.None, Load.None));
        town.Run(20);
        town.World.Remove<Journey>(trader);
        town.World.Set(trader, SmallTown.At(88, 58));
        town.Run(220);
        string Reason(string meter) => RelationWords.Meters(town.World, English, city).Single(item => item.Name == meter).Reasons[0].Text;
        Assert.StartsWith("Stone pit northwest of their homes. Their traders told them about it.", Reason("Grievances"), StringComparison.Ordinal);
        Assert.Equal("You build close to them. Their traders told them about your stone pit", Reason("Fear"));
        Assert.Equal("One of our buildings stands on their land, and they do not like it.", RelationWords.Summary(town.World, English, city));
        town.World.Destroy(quarry);
        Assert.EndsWith("They did not see yet that it is gone", Reason("Grievances"), StringComparison.Ordinal);
        Assert.Equal("All is quiet.", RelationWords.Summary(town.World, English, city));
    }

    [Fact]
    public void A_shared_view_is_an_agreement_on_the_page()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        IReadOnlyList<TradeLine> Deals() => RelationWords.Deals(town.World, English, city);
        Assert.Equal(English["deal.none"], RelationWords.NextDeal(town.World, English, city, Deals()));
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        var trade = town.World.Create();
        town.World.Set(trade, new Agreement(city, 0, new(Good.Bread, 3), new(Good.Wood, 1), 3, 90 * Day, 90 * Day, Carriers: 2));
        Assert.Equal(English["deal.view.none"], RelationWords.NextDeal(town.World, English, city, Deals()));
        town.World.Destroy(trade);
        town.World.Set(town.World.Create(), new SharedView(city, 0, Calendar.TicksPerYear));
        var deal = Assert.Single(Deals());
        Assert.Equal(("It ends in Spring, day 1, year 2", false, true), (deal.State, deal.IsWaiting, deal.IsView));
        Assert.Null(RelationWords.NextDeal(town.World, English, city, Deals()));
        Assert.Equal("All is quiet.", RelationWords.Summary(town.World, English, city));
    }
}
