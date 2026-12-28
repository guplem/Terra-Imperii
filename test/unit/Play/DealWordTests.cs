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

// The page of the deals: what we give, what we get, until when, and a new deal that the player puts together.
public sealed class DealWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private static readonly DealKind[] Named = [DealKind.Trade, DealKind.Peace, DealKind.Knowledge, DealKind.People, DealKind.View];

    private static readonly string[] Buttons = ["deal.back", "deal.stop", "deal.stop-sure", "deal.once", "deal.season", "deal.send", "deal.take-price", "page.make-deal"];

    private static readonly DealPart Wood = DealPart.Goods(Good.Wood, 1);

    private static Terra.Sim.Deals.Deal Offer(int from, int to, DealPart[] gives, DealPart[] gets, DealState state = DealState.Offered) =>
        new(from, to, new(gives), new(gets), state, 0);

    private static DealOption Option(DealTown town, bool isGift, string id) =>
        DealWords.Options(town.World, English, town.City, isGift).Single(option => option.Id == id);

    [Fact]
    public void A_click_puts_a_part_in_and_the_next_one_takes_it_out()
    {
        var draft = new DealDraft(7);
        draft.Change(true, Wood, 1);
        draft.Change(true, Wood, 1);
        draft.Toggle(false, DealPart.Peace);
        Assert.Equal((2, true), (draft.Chosen(true, Wood)!.Loads, draft.Chosen(false, DealPart.Peace) != null));

        // Peace binds both cities, so only one side can sell it.
        draft.Toggle(true, DealPart.Peace);
        Assert.Empty(draft.Gets.Items);
        draft.Toggle(true, DealPart.Peace);
        draft.Change(true, Wood, -1);
        Assert.Equal(DealPart.Goods(Good.Wood, 1), Assert.Single(draft.Gives.Items));
        draft.Change(true, Wood, -1);
        Assert.True(draft.IsEmpty);
        for (var i = 0; i < 20; i++)
        {
            draft.Change(false, Wood, 1);
        }
        Assert.Equal(DealPart.MostLoads, draft.Chosen(false, Wood)!.Loads);
    }

    [Fact]
    public void A_full_side_takes_nothing_more_and_says_so()
    {
        var town = new DealTown();
        var draft = new DealDraft(town.City);
        for (var place = 1; place <= 5; place++)
        {
            draft.Toggle(true, DealPart.Land(place));
        }
        draft.Toggle(true, DealPart.View);
        Assert.Equal((DealParts.Most, "They"), (draft.Gives.Items.Count, DealWords.Hint(town.World, English, draft)[..4]));
        var before = draft.Gives;
        draft.Change(true, Wood, 1);
        Assert.Equal(before, draft.Gives);
        Assert.Equal("No more than 6 things fit on one side.", DealWords.Hint(town.World, English, draft));
        draft.Toggle(true, DealPart.View);
        Assert.Equal("They", DealWords.Hint(town.World, English, draft)[..4]);

        // Goods of each season must fit in it.
        draft.Clear();
        draft.Change(true, Wood, 9);
        draft.ChangeRhythm();
        Assert.Equal(DealPart.MostEachSeason, draft.Chosen(true, Wood)!.Loads);
        Assert.Equal("No more than 4 trips in one season.", DealWords.Hint(town.World, English, draft));
        draft.Clear();
        draft.Change(true, Wood, 13);
        Assert.Equal("No more than 12 trips for one good.", DealWords.Hint(town.World, English, draft));
    }

    [Fact]
    public void The_page_says_what_a_broken_word_costs()
    {
        var town = new DealTown();
        var paid = town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Tribute(Good.Stone, 1));
        DealLine Row() => DealWords.Rows(town.World, English, town.City).Single(row => row.Id == paid.Id);
        Assert.True(Row().IsBreach);
        town.Until(() => town.World.All<Promise>().All(item => item.Component.Giver != 0), 2 * DealTown.Day);

        // We did our part, so we can let them go.
        Assert.False(Row().IsBreach);
        Assert.Contains("nobody is angry", Row().Cost, StringComparison.Ordinal);
        Assert.DoesNotContain("doors", DealWords.Cost(town.World, English, false), StringComparison.Ordinal);
        Assert.Contains("doors", DealWords.Cost(town.World, English, true), StringComparison.Ordinal);

        // A deal that nobody of us can break has no such cost.
        var draft = new DealDraft(town.City);
        Assert.Null(DealWords.Cost(town.World, English, draft));
        draft.Change(false, Wood, 1);
        Assert.Null(DealWords.Cost(town.World, English, draft));
        draft.Change(true, Wood, 1);
        Assert.DoesNotContain("doors", DealWords.Cost(town.World, English, draft), StringComparison.Ordinal);
        draft.Toggle(false, DealPart.Peace);
        Assert.Contains("doors", DealWords.Cost(town.World, English, draft), StringComparison.Ordinal);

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
        Assert.Equal("The place of the hut for ever", Assert.Single(Assert.Single(DealWords.Rows(town.World, English, town.City)).Gets));
    }

    // The rules can still say no, for example when nobody is free to go.
    [Fact]
    public void The_new_deal_stays_on_the_page_until_a_messenger_has_it()
    {
        var town = new DealTown();
        var draft = new DealDraft(town.City);
        draft.Change(true, Wood, 2);
        Assert.False(draft.IsOnTheWay(town.World));
        Assert.False(draft.IsEmpty);
        town.Town.Order(draft.Order);
        town.Run(1);
        Assert.True(draft.IsOnTheWay(town.World));
        Assert.True(draft.IsEmpty);
        Assert.False(draft.IsOnTheWay(town.World));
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
    public void The_words_name_the_part_that_they_do_not_want()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        var draft = new DealDraft(town.City);
        draft.Change(true, Wood, 4);
        draft.Toggle(false, DealPart.Peace);
        draft.Change(false, DealPart.Goods(Good.Stone, 1), 1);
        Assert.Equal("They need this for themselves: 2 stones.", DealWords.Hint(town.World, English, draft));
        town.Town.Order(draft.Order);
        town.Until(() => DealTalks.LastReply(town.World, town.City, 0) != null, 3 * DealTown.Day);
        Assert.Equal($"{RelationWords.Name(town.World, town.City)} said no. They need this for themselves: 2 stones.", DealWords.Reply(town.World, English, town.City));
    }

    [Fact]
    public void Goods_come_once_or_in_each_season()
    {
        var draft = new DealDraft(7);
        draft.Change(true, Wood, 2);
        draft.Toggle(false, DealPart.View);
        draft.ChangeRhythm();
        Assert.Equal(DealPart.Tribute(Good.Wood, 2), Assert.Single(draft.Gives.Items));
        Assert.Equal(DealPart.View, Assert.Single(draft.Gets.Items));
        draft.Change(true, Wood, 1);
        Assert.Equal(DealPart.Tribute(Good.Wood, 3), Assert.Single(draft.Gives.Items));
        draft.ChangeRhythm();
        Assert.Equal(DealPart.Goods(Good.Wood, 3), Assert.Single(draft.Gives.Items));
        draft.Take(new([DealPart.Tribute(Good.Stone, 1)]), DealParts.None);
        Assert.True(draft.IsEachSeason);
        draft.Clear();
        Assert.True(draft is { IsEmpty: true, IsEachSeason: false });
    }

    [Fact]
    public void A_trade_has_both_sides_and_the_neighbor_agrees_to_its_own_offer()
    {
        var town = new DealTown([(Good.Wood, 90), (Good.Bread, 90)], [(Good.Stone, 90), (Good.Bread, 90)]);
        var trade = Option(town, false, "GetTrade");
        Assert.Equal((Good.Stone, Good.Wood), (trade.Trade!.Brings.Good, trade.Trade.Takes.Good));
        Assert.Contains("stones for", trade.Name, StringComparison.Ordinal);
        var draft = new DealDraft(town.City);
        draft.Toggle(trade.Trade);
        Assert.Equal((1, 1, Objection.None), (draft.Gives.Items.Count, draft.Gets.Items.Count, draft.Opinion(town.World).Why));
        draft.Toggle(trade.Trade);
        Assert.True(draft.IsEmpty);
    }

    [Fact]
    public void The_page_offers_only_what_each_side_can_give()
    {
        var town = new DealTown([(Good.Wood, 70), (Good.Bread, 90)], [(Good.Stone, 40), (Good.Bread, 90)]);
        string[] Ids(bool isGift) => [.. DealWords.Options(town.World, English, town.City, isGift).Select(option => option.Id)];
        Assert.Contains("GiveWood", Ids(true));
        Assert.DoesNotContain("GiveStone", Ids(true));
        Assert.Contains("GetStone", Ids(false));
        Assert.Contains("GetPeace", Ids(false));
        Assert.DoesNotContain("GetLand0", Ids(false));
        town.Guest(true);
        Assert.Equal("The land below the hut", Option(town, true, "GiveLand0").Name);
        Assert.Equal("The place of the hut for ever", Option(town, false, "GetLand0").Name);
        town.Agree(town.City, [DealPart.Peace], DealPart.Goods(Good.Wood, 1));
        Assert.DoesNotContain("GetPeace", Ids(false));

        // A lesson that opens a building comes first.
        var known = KnowledgeRules.Of(town.World, town.City)!;
        var lessons = Ids(false).Where(id => id.StartsWith("GetTeach", StringComparison.Ordinal)).Select(id => Option(town, false, id).Part.Piece).ToArray();
        Assert.All(lessons, piece => Assert.True(known.Knows(piece)));
    }

    [Fact]
    public void What_is_in_the_deal_can_always_go_out_again()
    {
        var town = new DealTown();
        var house = town.Guest(true);
        var draft = new DealDraft(town.City);
        draft.Toggle(true, DealPart.Land(house.Id));
        draft.Change(true, Wood, 1);
        draft.ChangeRhythm();
        town.World.Destroy(house);
        town.World.Set(town.Ours, Stock.Empty);
        var options = DealWords.Options(town.World, English, town.City, true, draft);
        Assert.Equal((1, 1), (options.Count(option => option.IsGoods), options.Count(option => option.Name == "A piece of land")));
        Assert.All(options.Where(option => option.Id.StartsWith("GiveOther", StringComparison.Ordinal)), option => Assert.NotNull(draft.Chosen(true, option.Part)));
        Assert.DoesNotContain(DealWords.Options(town.World, English, town.City, true), option => option.IsGoods);
    }

    [Fact]
    public void A_running_deal_says_what_is_left_and_until_when()
    {
        var town = new DealTown();
        var deal = town.Agree(0, [DealPart.Goods(Good.Wood, 2)], DealPart.Peace);
        var row = Assert.Single(DealWords.Rows(town.World, English, town.City));
        Assert.Equal(deal.Id, row.Id);

        // Four seasons to carry, and the winter does not count. The peace ends after one year, so it has its own end.
        Assert.Equal("Spring, year 1", CityWords.Date(English, town.World.Now));
        Assert.Equal("4 logs. Trips to go: 2. Until: Summer, year 2", Assert.Single(row.Gives));
        Assert.Equal("Peace. Until: Spring, year 2", Assert.Single(row.Gets));

        // The page of the neighbor lists only the trade of each day.
        Assert.Empty(RelationWords.Deals(town.World, English, town.City));
    }

    [Fact]
    public void The_page_says_what_they_will_think_and_why_nobody_can_go()
    {
        var town = new DealTown();
        var draft = new DealDraft(town.City);
        Assert.Equal("Choose what you give and what you want.", DealWords.Hint(town.World, English, draft));
        Assert.Equal("Choose what you give and what you want.", DealWords.Obstacle(town.World, English, draft));
        Assert.Equal(("What do you want?", Level.Good), Now());
        draft.Change(false, DealPart.Goods(Good.Stone, 1), 1);
        Assert.Equal("They will probably want more for it.", DealWords.Hint(town.World, English, draft));
        Assert.Null(DealWords.Obstacle(town.World, English, draft));
        Assert.Equal(("They want more", Level.Low), Now());
        draft.Change(true, Wood, 3);
        Assert.Equal("They will probably say yes.", DealWords.Hint(town.World, English, draft));
        Assert.Equal(("Probably yes", Level.Good), Now());

        town.Town.Order(draft.Order);
        town.Run(1);
        Assert.Equal("Our last messenger is not home yet", DealWords.Obstacle(town.World, English, draft));
        Assert.Equal(("A messenger is away", Level.Low), Now());
        (string, Level) Now() => (DealWords.Now(town.World, English, draft).Words, DealWords.Now(town.World, English, draft).Level);
        draft.Change(true, Wood, 12);
        Assert.Equal(12, draft.Chosen(true, Wood)!.Loads);
    }

    [Fact]
    public void In_the_fog_the_page_tells_no_secret_of_the_neighbor()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90)]);
        Assert.DoesNotContain(DealWords.Options(town.World, English, town.City, false), option => option.Id == "GetStone");
        var land = town.World.All<Terra.Sim.Terrain.Land>()[0].Entity;
        town.World.Set(land, new Vision(true, true));
        Assert.Contains(DealWords.Options(town.World, English, town.City, false), option => option.Id == "GetStone");
        var draft = new DealDraft(town.City);
        draft.Change(true, Wood, 1);
        Assert.Equal("Nobody knows what they will say. The messenger brings the answer.", DealWords.Hint(town.World, English, draft));

        Assert.Null(DealWords.IsLikely(town.World, draft));

        // Nobody finds the way to a city that we do not know.
        town.World.Remove<SightMap>(land);
        Assert.Equal(English["refusal.NotMet"], DealWords.Obstacle(town.World, English, draft));
    }

    [Fact]
    public void Two_deals_are_enough_and_empty_stores_promise_nothing()
    {
        var town = new DealTown([(Good.Bread, 90)]);
        var draft = new DealDraft(town.City);
        draft.Change(true, Wood, 1);
        Assert.Equal(English["choice.not-enough"], DealWords.Obstacle(town.World, English, draft));
        town.Agree(town.City, [DealPart.Peace]);
        town.Agree(town.City, [DealPart.View]);
        Assert.Equal(English["refusal.EnoughDeals"], DealWords.Obstacle(town.World, English, draft));
    }

    [Fact]
    public void The_answer_says_the_price_or_the_reason()
    {
        var town = new DealTown();
        Assert.Null(DealWords.Reply(town.World, English, town.City));
        var reply = town.World.Create();
        var name = RelationWords.Name(town.World, town.City);
        town.World.Set(reply, new DealReply(town.City, 0, Objection.TooLittle, new([DealPart.Goods(Good.Wood, 2)]), new([DealPart.Peace]), 5, DealParts.None));
        Assert.Equal($"{name} said no. For peace, they want 4 logs.", DealWords.Reply(town.World, English, town.City));

        // We would give the peace, and get nothing.
        town.World.Set(reply, town.World.Get<DealReply>(reply) with { Gets = DealParts.None });
        Assert.Equal($"{name} said no. They want 4 logs.", DealWords.Reply(town.World, English, town.City));

        // Our messenger still walks home.
        town.World.Set(reply, town.World.Get<DealReply>(reply) with { At = -1 });
        Assert.Null(DealWords.Reply(town.World, English, town.City));
        foreach (var why in Enum.GetValues<Objection>().Where(why => why != Objection.None))
        {
            town.World.Set(reply, new DealReply(town.City, 0, why, DealParts.None, DealParts.None, 5, new([Wood])));
            Assert.StartsWith($"{name} said no.", DealWords.Reply(town.World, English, town.City), StringComparison.Ordinal);
        }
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
        Assert.Contains(" proposes a deal. We give you peace. You give us 4 logs", MessengerWords.Says(town.World, English, person.Id), StringComparison.Ordinal);
        Assert.DoesNotContain(MessengerWords.Answers(town.World, English, person.Id), answer => answer.Obstacle is not null);
        town.World.Set(town.Ours, Stock.Empty);
        Assert.Contains(MessengerWords.Answers(town.World, English, person.Id), answer => answer.Obstacle is not null);
    }

    // They began the deal, so the page of the deals did not say it before.
    [Fact]
    public void The_answer_to_their_offer_says_that_a_lesson_sleeps()
    {
        var town = new DealTown();
        var deal = town.World.Create();
        town.World.Set(deal, Offer(town.City, 0, [DealPart.Teach(Piece.Bricks)], [DealPart.Goods(Good.Stone, 1)]));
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
    public void Each_part_and_each_answer_of_a_deal_has_words()
    {
        var keys = Enum.GetValues<Objection>().Select(why => $"deal.hint.{why}")
            .Concat(Enum.GetValues<Objection>().Where(why => why != Objection.None).Select(why => $"deal.reply.{why}"))
            .Concat(Named.SelectMany(kind => (string[])[$"deal.part.{kind}", kind == DealKind.View ? "deal.help.View.ours" : $"deal.help.{kind}"]))
            .Concat(Buttons.SelectMany(key => (string[])[key, $"{key}.help"]));
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }
}
