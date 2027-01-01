using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// What the player reads and gives for a bush, for high grass and for small stones.
public sealed class GatherWordTests
{
    private const int Season = Calendar.TicksPerSeason;

    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");

    private readonly SmallTown _town = new();

    private World World => _town.World;

    private Response Click(Entity target, params Entity[] people) =>
        new SmartClick(World).At([.. people.Select(person => person.Id)], target.Id, World.Get<Position>(target)!)!;

    [Fact]
    public void A_click_on_a_bush_sends_each_person_to_another_bush_of_the_group()
    {
        _town.WaitUntil(Season + 10);
        _town.Building(BuildingType.Store, 20, 20);
        var (first, second, far) = (_town.Wild(WildType.BerryBush, 40, 40), _town.Wild(WildType.BerryBush, 42, 40), _town.Wild(WildType.BerryBush, 60, 40));
        var (me, other, third) = (_town.Person(38, 40), _town.Person(39, 42), _town.Person(30, 40));
        Assert.Equal(Thing.Wild, Kind.Of(World, first.Id).Thing);
        var response = Click(first, me, other, third);
        Assert.Equal((Answer.Carry, "order.gather.BerryBush"), (response.Answer, response.Text));
        var words = new SmartClick(World).Words(English).Of(response, first.Id);
        Assert.Equal(("Pick the berries", "Berries for the store"), (words.Title, words.Result));
        Assert.Equal([first.Id, second.Id], response.Orders.Cast<Send>().Select(order => order.Errand.To));
        Assert.All(response.Orders.Cast<Send>(), order => Assert.Equal(ErrandKind.Gather, order.Errand.Kind));
        Assert.DoesNotContain(far.Id, response.Orders.Cast<Send>().Select(order => order.Errand.To));
    }

    [Fact]
    public void An_empty_bush_and_a_full_store_say_why_nobody_goes()
    {
        var me = _town.Person(38, 40);
        var bush = _town.Wild(WildType.BerryBush, 40, 40);
        Assert.Equal((Answer.No, "order.gather.BerryBush.empty"), (Click(bush, me).Answer, Click(bush, me).Text));
        var grass = _town.Wild(WildType.HighGrass, 44, 40);
        Assert.Equal((Answer.No, "order.no-store"), (Click(grass, me).Answer, Click(grass, me).Text));
        _town.Building(BuildingType.Granary, 2, 20);
        Assert.Equal((Answer.No, "order.no-store"), (Click(grass, me).Answer, Click(grass, me).Text));
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Straw, 80));
        Assert.Equal((Answer.No, "order.gather.full"), (Click(grass, me).Answer, Click(grass, me).Text));
    }

    [Fact]
    public void Who_works_at_a_site_gathers_for_it_and_the_words_say_it()
    {
        _town.Building(BuildingType.Store, 20, 20);
        var site = _town.Site(BuildingType.GatherersCamp, 46, 40);
        var me = _town.Person(38, 40);
        var grass = _town.Wild(WildType.HighGrass, 40, 40);
        Assert.Equal("order.gather.HighGrass", Click(grass, me).Text);

        // Only who works at the site brings it there.
        World.Set(me, new Job(site.Id, false));
        Assert.Equal("order.gather.HighGrass.site", Click(grass, me).Text);
        Assert.Equal(site, WildWords.PlaceFor(World, Good.Straw, World.Get<Position>(grass)!, site));
    }

    [Fact]
    public void Each_source_has_words_for_each_moment_in_each_language()
    {
        foreach (var texts in (Texts[])[English, Spanish])
        {
            foreach (var type in Enum.GetValues<WildType>())
            {
                string[] keys = [$"wild.{type}", $"wild.{type}.now", $"goes.Gather.{type}", $"does.Gather.{type}", $"hand.Gather.{type}", $"order.gather.{type}",
                    .. WildKinds.Of(type).Comes == Regrowth.Never ? [] : (string[])[$"order.gather.{type}.empty"],
                    .. WildKinds.Of(type).Good is Good.Straw or Good.Stone ? (string[])[$"order.gather.{type}.site"] : []];
                Assert.All(keys, key => Assert.True(texts.Has(key), key));
            }
        }
    }

    [Fact]
    public void An_empty_source_says_when_it_gives_more()
    {
        var (bush, grass) = (_town.Wild(WildType.BerryBush, 40, 40), _town.Wild(WildType.HighGrass, 44, 40));
        Assert.Equal("It has berries again next summer.", WildWords.State(World, English, bush.Id));
        Assert.StartsWith("Dry enough", WildWords.State(World, English, grass.Id), StringComparison.Ordinal);
        World.Set(grass, World.Get<Wild>(grass)! with { Left = 0, Picked = 0 });
        Assert.Matches("^It grows again. That takes [0-9.]+ (days|hours)[.]$", WildWords.State(World, English, grass.Id));
        _town.WaitUntil(Settlers.Day - 100);
        Assert.Equal("It is soon high enough again.", WildWords.State(World, English, grass.Id));
        Assert.Equal("", WildWords.State(World, English, 999));
    }

    [Fact]
    public void Each_food_says_what_it_is_worth()
    {
        Assert.Equal("", WildWords.Worth(English, Good.Stone));
        Assert.All(GoodKinds.Foods, good => Assert.StartsWith("One feeds", WildWords.Worth(English, good), StringComparison.Ordinal));
    }

    [Fact]
    public void A_gatherer_says_what_why_and_where_the_goods_go()
    {
        _town.WaitUntil(Season + 10);
        _town.Building(BuildingType.Store, 20, 20);
        var bush = _town.Wild(WildType.BerryBush, 40, 40);
        var me = _town.Person(30, 40);
        World.Set(me, new Errand(ErrandKind.Gather, bush.Id));
        World.Set(me, new Doing(Act.WalkTo(bush), 0, 100));
        var now = PersonNow.Of(World, English, me.Id);
        Assert.Equal(("Goes to pick berries", "Berry bush", "brings it to the store"), (now.Doing, now.Place, now.Then));
        Assert.StartsWith("Fresh food for the homes.", now.Why, StringComparison.Ordinal);
    }

    [Fact]
    public void The_led_body_can_pick_a_ripe_bush_and_reads_why_another_one_is_empty()
    {
        var bush = _town.Wild(WildType.BerryBush, 40, 41);
        var me = _town.Person(40, 40);
        var beside = World.Get<Position>(bush)!;
        World.Set(me, beside with { Z = beside.Z - 1_000 });
        var hand = new Handwork(World, English, me.Id).Look(World.Get<Position>(me)!, new Vector2(0, 1));
        Assert.Contains("again next summer", hand.Why, StringComparison.Ordinal);

        // The same bush in the summer, for a person who comes then.
        World.Destroy(me);
        _town.WaitUntil(Season + 10);
        me = _town.Person(40, 40);
        World.Set(me, beside with { Z = beside.Z - 1_000 });
        hand = new Handwork(World, English, me.Id).Look(World.Get<Position>(me)!, new Vector2(0, 1));
        Assert.Equal((Deed.Gather, bush.Id, "Pick the berries"), (hand.Choices[0].Act.Deed, hand.Choices[0].Act.Target, hand.Choices[0].Text));
    }

    [Fact]
    public void A_camp_with_nothing_near_says_it()
    {
        var camp = _town.Building(BuildingType.GatherersCamp, 40, 40);
        Assert.Equal("There is nothing to gather near it now", BuildingWords.Waits(World, English, camp));
        _town.Wild(WildType.HighGrass, 46, 40);
        Assert.Equal("You have enough of all that they gather", BuildingWords.Waits(World, English, camp));
        _town.Building(BuildingType.Store, 20, 20);
        Assert.Equal("They gather what is needed most", BuildingWords.Waits(World, English, camp));
    }
}
