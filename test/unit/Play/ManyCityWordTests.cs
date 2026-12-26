using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Notices;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What the screen says when the land has several neighbors.</summary>
public sealed class ManyCityWordTests
{
    private static readonly Texts English = Texts.Load("en");

    // Ours, Veii and Caere.
    private static (SmallTown Town, int Veii, int Caere) Three()
    {
        var (town, veii, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60)]);
        var caere = town.City(55, 15, "Caere");
        town.Building(BuildingType.Store, 53, 10, 0, (Good.Bread, 60)).For(town, caere);
        town.Settler(53, 18).For(town, caere);
        return (town, veii, caere);
    }

    [Fact]
    public void Each_neighbor_has_its_own_page_and_says_how_it_is_with_the_others()
    {
        var (town, veii, caere) = Three();
        Assert.Equal([veii, caere], NeighborNews.Known(town.World));
        Assert.Equal("Caere: not met yet", Assert.Single(RelationWords.Ties(town.World, English, veii)).Text);
        string Tie(Relation relation)
        {
            Relations.Change(town.World, veii, caere, _ => relation);
            return Assert.Single(RelationWords.Ties(town.World, English, veii)).Text;
        }
        Relation Met(int trust, Stance stance = Stance.Open) => new(veii, caere, new([new(RelationPart.Trust, RelationCause.Visits, trust * 10)]), stance, LastMessage: 1);
        Assert.Equal("Caere: calm", Tie(Met(0)));
        Assert.Equal("Caere: friends", Tie(Met(40)));
        Assert.Equal("Caere: no trust", Tie(Met(-40)));
        Assert.Equal("Caere: the doors are closed", Tie(Met(40, Stance.Closed)));
        town.World.Set(town.World.Create(), new Agreement(caere, veii, new(Good.Bread, 5), new(Good.Wood, 2), 1, true, 0, 0, 0));
        Assert.Equal("Caere: they trade", Tie(Met(0)));

        // A messenger of one city is no messenger of the other one.
        var guest = town.Settler(20, 60).For(town, caere);
        town.World.Set(guest, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal((guest.Id, null, guest.Id), (MessengerWords.Waiting(town.World, caere), MessengerWords.Waiting(town.World, veii), MessengerWords.Waiting(town.World)));
        Assert.StartsWith("A messenger from Caere", RelationWords.Summary(town.World, English, caere), StringComparison.Ordinal);
        Assert.DoesNotContain("messenger", RelationWords.Summary(town.World, English, veii), StringComparison.Ordinal);
    }

    [Fact]
    public void The_news_name_the_neighbor_and_a_click_opens_its_page()
    {
        var (town, veii, caere) = Three();
        Outcomes.Close(town.World, caere, Ownership.FirstCity);
        var notice = CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.DoorsClosed");
        Assert.StartsWith("Caere closed its doors to us", notice.Text, StringComparison.Ordinal);
        Assert.Equal(caere, notice.Target);
        Outcomes.Close(town.World, veii, Ownership.FirstCity);
        town.Run(100);
        Assert.StartsWith("No new family comes, because the doors of Veii and Caere are closed to us",
            CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.NoFamilies").Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_neighbor_has_a_flag_with_its_own_color_and_form()
    {
        var (town, veii, caere) = Three();
        Assert.Equal((CityFlag.Of(0), CityFlag.Of(1)), (CityFlag.Of(town.World, veii), CityFlag.Of(town.World, caere)));
        var flags = Enumerable.Range(0, CityFlag.Count).Select(CityFlag.Of).ToArray();
        Assert.Equal(GameChoices.MostNeighbors, flags.Length);
        double[] heights = [0.1, 0.25, 0.4, 0.55, 0.9];
        Assert.Equal(flags.Length, flags.Select(flag => flag.Cloth).Distinct().Count());
        Assert.Equal(flags.Length, flags.Select(flag => string.Join(' ', heights.Select(row => $"{flag.Length(row):0.00}"))).Distinct().Count());
        Assert.Equal(flags.Length, flags.Select(flag => string.Join(' ', heights.SelectMany(row => (bool[])[flag.IsLight(row, 0.1), flag.IsLight(row, 0.5)]))).Distinct().Count());
        Assert.All(flags, flag => Assert.All(heights, row => Assert.InRange(flag.Length(row), 0.1, 1.1)));
    }

    // The player reads "a messenger waits" and presses the key. The page must be the one with the button to talk.
    [Fact]
    public void The_key_opens_the_page_of_the_city_whose_messenger_waits()
    {
        var (town, veii, caere) = Three();
        Assert.Equal((veii, caere), (NeighborNews.ToOpen(town.World, null), NeighborNews.ToOpen(town.World, caere)));
        town.World.Set(town.Settler(20, 60).For(town, caere), new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal(caere, NeighborNews.ToOpen(town.World, veii));
        town.World.Set(town.Settler(21, 60).For(town, veii), new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal(veii, NeighborNews.ToOpen(town.World, veii));
    }

    // One messenger is enough for both to know each other.
    [Fact]
    public void Two_neighbors_agree_that_they_met()
    {
        var (town, veii, caere) = Three();
        string Tie(int city) => Assert.Single(RelationWords.Ties(town.World, English, city)).Text;
        Assert.Equal(("Caere: not met yet", "Veii: not met yet"), (Tie(veii), Tie(caere)));
        Relations.Change(town.World, veii, caere, relation => relation with { LastMessage = 1 });
        Assert.Equal(("Caere: calm", "Veii: calm"), (Tie(veii), Tie(caere)));
        Relations.Change(town.World, veii, caere, relation => relation with { Stance = Stance.Closed });
        Assert.Equal(("Caere: the doors are closed", "Veii: the doors are closed"), (Tie(veii), Tie(caere)));
    }

    [Fact]
    public void A_neighbor_that_nobody_met_has_a_flag_that_belongs_to_nobody()
    {
        var (town, veii, _) = Three();
        Assert.Equal(CityFlag.Of(town.World, veii), NeighborNews.FlagOf(town.World, veii));
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        Assert.Equal(CityFlag.Unknown, NeighborNews.FlagOf(town.World, veii));
        Assert.DoesNotContain(CityFlag.Unknown.Cloth, Enumerable.Range(0, CityFlag.Count).Select(place => CityFlag.Of(place).Cloth));
    }

    [Fact]
    public void A_thing_of_a_neighbor_has_the_flag_of_its_city_and_ours_has_none()
    {
        var (town, veii, caere) = Three();
        var (ours, theirs, others) = (town.Settler(20, 60), town.Settler(21, 60).For(town, veii), town.Settler(22, 60).For(town, caere));
        Assert.Null(NeighborNews.FlagOfThing(town.World, ours.Id));
        Assert.Equal((CityFlag.Of(0), CityFlag.Of(1)), (NeighborNews.FlagOfThing(town.World, theirs.Id), NeighborNews.FlagOfThing(town.World, others.Id)));
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        Assert.Equal(CityFlag.Unknown, NeighborNews.FlagOfThing(town.World, theirs.Id));
    }

    [Fact]
    public void Our_own_city_has_a_flag_that_no_neighbor_has()
    {
        var (town, _, _) = Three();
        var ours = CityFlag.Of(town.World, Ownership.FirstCity);
        Assert.DoesNotContain(ours.Cloth, Enumerable.Range(0, CityFlag.Count).Select(place => CityFlag.Of(place).Cloth));
    }

    [Fact]
    public void The_news_about_our_houses_on_foreign_land_name_the_city()
    {
        var (town, _, caere) = Three();
        var house = town.Building(BuildingType.Hut, 62, 24);
        town.Run(400);
        string Text() => CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.OnForeignLand").Text;
        if (!town.World.All<Grievance>().Any(item => item.Component.Place == house.Id))
        {
            town.World.Set(town.World.Create(), new Grievance(caere, Ownership.FirstCity, GrievanceCause.Building, Zone.West, house.Id, town.World.Get<Building>(house).Middle, 10, Talks.None, 0, 0));
        }
        Assert.StartsWith("One of our buildings stands on the land of Caere", Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_messenger_who_goes_home_happy_has_a_city()
    {
        var (town, _, caere) = Three();
        News.Report(town.World, NoticeKind.MatterSolved, Severity.Info, Ownership.Middle(town.World, caere), caere);
        Assert.StartsWith("A messenger of Caere goes home happy", CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.MatterSolved").Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NoticeKind.DealAgreed, "We have a deal with Caere")]
    [InlineData(NoticeKind.DealDone, "The deal with Caere is complete. Both cities kept their word")]
    [InlineData(NoticeKind.DealRefused, "Caere said no to our deal. The page says why")]
    [InlineData(NoticeKind.WeBrokeADeal, "We broke the deal with Caere, and people talk about it")]
    [InlineData(NoticeKind.TheyBrokeADeal, "Caere broke a deal. We owe them nothing any more")]
    public void News_of_a_deal_name_the_city_and_open_its_page(NoticeKind kind, string text)
    {
        var (town, _, caere) = Three();
        News.Report(town.World, kind, Severity.Info, SmallTown.At(20, 20), caere);
        var notice = Assert.Single(RuleNotices.News(town.World, English));
        Assert.Equal((text, caere, true), (notice.Text, notice.Target, RelationWords.IsAboutDeals(notice)));
    }
}
