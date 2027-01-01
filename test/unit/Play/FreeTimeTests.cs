using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Hearing;
using Terra.Play.Orders;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

// What the player reads and orders about the free time of the people.
public sealed class FreeTimeTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();

    private Hand Look(Entity me, int x = 0, int y = 1) =>
        new Handwork(_town.World, English, me.Id).Look(_town.World.Get<Position>(me)!, new Vector2(x, y));

    [Theory]
    [InlineData(BuildingType.Market, "order.out.Browse", 12)]
    [InlineData(BuildingType.Temple, "order.out.Pray", 16)]
    public void A_right_click_sends_as_many_people_as_the_place_holds(BuildingType type, string text, int places)
    {
        var building = _town.Building(type, 30, 30);
        var people = Enumerable.Range(0, 20).Select(i => _town.Settler(10 + i, 20, i == 0 ? 3 : 25).Id).ToArray();
        var click = new SmartClick(_town.World).At(people, building.Id, _town.World.Get<Position>(building))!;
        Assert.Equal((Answer.Go, text), (click.Answer, click.Text));
        Assert.Equal(places, click.Orders.Cast<GoOut>().Select(order => order.Person).Distinct().Count());
        Assert.DoesNotContain(click.Orders, order => order is GoOut { Person: var person } && person == people[0]);
        foreach (var order in click.Orders)
        {
            _town.Order(order);
        }
        _town.Run(1);

        // A market in a city with coins still looks for its seller, and that is no work for a child.
        var isMarket = type == BuildingType.Market;
        Assert.Equal(isMarket ? "order.work" : "order.out-full", new SmartClick(_town.World).At([people[19]], building.Id, _town.World.Get<Position>(building))!.Text);
        Assert.Equal(isMarket ? "refusal.TooYoung" : "order.out-young", new SmartClick(_town.World).At([people[0]], building.Id, _town.World.Get<Position>(building))!.Text);
    }

    [Fact]
    public void The_words_say_where_a_free_person_goes_and_what_the_person_does_there()
    {
        var market = _town.Building(BuildingType.Market, 30, 30);
        var (guest, host) = (_town.Settler(30, 45), _town.Settler(20, 20));
        _town.Order(new GoOut(guest.Id, market.Id));
        _town.Run(2);
        Assert.Equal("Goes to the market", PersonWords.Doing(_town.World, English, guest.Id));
        _town.Until(() => _town.World.TryGet<Doing>(guest, out var doing) && doing.Act.Deed == Deed.Browse, 1_000);
        Assert.Equal("Looks around at the market", PersonWords.Doing(_town.World, English, guest.Id));
        _town.World.Set(host, new Visit(Deed.Browse, market.Id, 0, 1));
        _town.World.Set(host, new Doing(Act.Visit(Deed.Browse, market, 90), 0, 90));
        Assert.Equal("Shows things at the market for pleasure", PersonWords.Doing(_town.World, English, host.Id));
    }

    [Theory]
    [InlineData(Deed.Pray, "Prays to the gods")]
    [InlineData(Deed.Talk, "Talks with the neighbors")]
    public void A_led_person_has_the_same_words(Deed deed, string words)
    {
        var me = _town.Puppet(20, 20);
        _town.World.Set(me, new Doing(new Act(deed, Amount: 90), 0, 90));
        Assert.Equal(words, PersonWords.Doing(_town.World, English, me.Id));
    }

    [Fact]
    public void A_led_person_prays_in_the_temple()
    {
        var temple = _town.Building(BuildingType.Temple, 30, 30);
        var place = _town.World.Get<Building>(temple)!;
        var me = _town.Puppet(20, 20);
        _town.World.Set(me, place.Entrance.Center);
        Assert.Equal("Go in: Pray", Look(me).Choices[0].Text);
        _town.World.Set(me, place.Middle);
        var pray = Look(me).Choices[0];
        Assert.Equal("Pray", pray.Text);
        _town.Order(new Perform(me.Id, pray.Act));
        _town.Run(Company.Ticks + 5);
        Assert.NotNull(Joys.Of(_town.World, me, Sim.Moods.MoodCause.Temple));
    }

    [Fact]
    public void The_key_talks_only_with_a_person_in_front_and_when_there_is_nothing_else_to_do()
    {
        var me = _town.Puppet(20, 20);
        _town.World.Set(me, Needs.Fresh);
        var friend = _town.Settler(20, 21);
        _town.World.Set(friend, SmallTown.At(20, 20) with { Z = SmallTown.At(20, 20).Z + 1_500 });
        var talk = Assert.Single(Look(me).Choices);
        Assert.StartsWith("Talk with ", talk.Text, StringComparison.Ordinal);
        Assert.Empty(Look(me, 0, -1).Choices);
        _town.Order(new Perform(me.Id, talk.Act));
        _town.Run(1);
        Assert.Equal(Deed.Talk, _town.World.Get<Doing>(me)!.Act.Deed);
        _town.World.Remove<Doing>(me);
        _town.World.Set(_town.Tree(20, 21), SmallTown.At(20, 20) with { Z = SmallTown.At(20, 20).Z + 1_000 });
        Assert.DoesNotContain(Look(me).Choices, choice => choice.Act.Deed == Deed.Talk);
    }

    [Fact]
    public void A_family_has_a_fire_while_somebody_sits_at_it_and_no_log_is_gone()
    {
        var (home, other) = (_town.Building(BuildingType.Hut, 20, 20), _town.Building(BuildingType.Hut, 30, 30));
        var mother = _town.Settler(20, 20);
        _town.World.Set(mother, new Resident(home.Id));
        _town.World.Set(mother, new Doing(Act.Visit(Deed.Rest, home, 80), 0, 80));
        Assert.Equal([home.Id], HomeFires.Lit(_town.World));
        _town.World.Set(other, new Hearth(_town.World.Now + 10));
        Assert.Equal([home.Id, other.Id], HomeFires.Lit(_town.World).Order());
        Assert.Contains(new TownPlace(TownSound.Hearth, _town.World.Get<Position>(home)!, 1), TownEar.Listen(_town.World));
    }

    // The world of the screen has no home for a stranger while nobody looks at that house.
    [Fact]
    public void A_house_that_nobody_looks_at_has_no_fire_in_the_evening()
    {
        var house = _town.Building(BuildingType.Hut, 30, 30);
        var stranger = _town.Person(30, 30);
        _town.World.Set(stranger, new Doing(Act.Visit(Deed.Rest, house, 80), 0, 80));
        Assert.Empty(HomeFires.Lit(_town.World));
        _town.World.Set(stranger, new Resident(house.Id));
        Assert.Equal([house.Id], HomeFires.Lit(_town.World));
    }

    [Theory]
    [InlineData(0, false, true)]
    [InlineData(3 * Calendar.TicksPerSeason, false, false)]
    [InlineData(3 * Calendar.TicksPerSeason, true, true)]
    public void A_led_body_sits_only_at_a_real_fire_and_in_winter_that_takes_a_log(int now, bool isLit, bool sits)
    {
        _town.Run(now + 10);
        var home = _town.Building(BuildingType.Hut, 20, 20);
        var me = _town.Puppet(21, 21);
        _town.World.Set(me, Needs.Fresh);
        _town.World.Set(me, new Resident(home.Id));
        if (isLit)
        {
            _town.World.Set(home, new Hearth(_town.World.Now + 500));
        }
        Assert.Equal(sits, Look(me).Choices.Any(choice => choice.Act.Deed == Deed.Rest));

        // The picture, the smoke and the sound ask the same.
        _town.World.Set(me, new Doing(Act.Visit(Deed.Rest, home, 80), 0, 80));
        Assert.Equal(sits, HomeFires.Lit(_town.World).Contains(home.Id));
    }
}
