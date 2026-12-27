using System.Numerics;
using Terra.Play.Build;
using Terra.Play.Direct;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What the player reads about the wild animals, and what a click and the action key do.</summary>
public sealed class HuntPlayTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Building Camp = new(BuildingType.HuntersCamp, 30, 30, 0);

    private readonly SmallTown _town = new(200);

    private World World => _town.World;

    private Entity Herd(HerdType type, int c, int r, int grown = 6, int young = 0) => WildHerds.Add(World, type, SmallTown.At(c, r), grown, young);

    private Response Click(IReadOnlyList<int> people, Entity herd) => new SmartClick(World).At(people, herd.Id, World.Get<Position>(herd))!;

    [Fact]
    public void Before_the_click_a_plan_says_how_many_animals_live_near()
    {
        string Say() => LandWord.Of(World, English, Camp, new())!.Text;
        Assert.Equal("We saw no wild animals near this place", Say());
        var rabbits = Herd(HerdType.Rabbits, 60, 40, 7, 1);
        Assert.Equal("Wild animals near: 8 rabbits", Say());
        Assert.False(LandWord.Of(World, English, Camp, new())!.IsGood);
        Herd(HerdType.Deer, 40, 80);
        Herd(HerdType.Deer, 60, 60);
        Herd(HerdType.Deer, 190, 190);
        Assert.Equal("Wild animals near: 12 deer and 8 rabbits", Say());
        Assert.True(LandWord.Of(World, English, Camp, new())!.IsGood);
        var pigs = Herd(HerdType.WildPigs, 40, 60, 3, 1);
        Assert.Equal("Wild animals near: 12 deer, 8 rabbits and 4 wild pigs", Say());
        Assert.Equal("24 wild animals near", LandWord.Of(World, English, Camp, new())!.Brief);
        World.Destroy(pigs);
        World.Destroy(rabbits);
        foreach (var (herd, _) in World.All<WildHerd>().ToArray())
        {
            World.Destroy(herd);
        }
        Herd(HerdType.Deer, 60, 60, 2, 1);
        Assert.Equal("Too few animals near to hunt: 3 deer", Say());
    }

    [Fact]
    public void The_ground_shows_where_a_camp_finds_large_animals_and_where_only_rabbits()
    {
        Assert.Equal(LandWish.Game, GiftPicture.Of(World, BuildingType.HuntersCamp));
        Herd(HerdType.Rabbits, 20, 20);
        Herd(HerdType.Deer, 180, 180);
        Herd(HerdType.Deer, 20, 180, 2);
        var picture = GiftPicture.Make(World, LandWish.Game);
        int At(int c, int r) => picture.Shades[(r / 4 * picture.Width) + (c / 4)];
        Assert.InRange(At(20, 20), GiftPicture.Fair, GiftPicture.Good - 1);
        Assert.InRange(At(180, 180), GiftPicture.Good, 255);
        Assert.InRange(At(20, 180), 0, GiftPicture.Fair - 1);
    }

    [Fact]
    public void One_click_sends_a_hunter_for_each_animal_that_is_free_and_a_spear_for_each()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.WoodSpear, 1), (Good.StoneSpear, 1));
        int[] people = [.. Enumerable.Range(0, 4).Select(i => _town.Person(30 + i, 30).Id)];
        var deer = Herd(HerdType.Deer, 60, 60);
        var answer = Click(people, deer);
        Assert.Equal((Answer.Carry, "order.hunt.Deer"), (answer.Answer, answer.Text));

        // The best spear goes first, and nobody hunts a deer with empty hands.
        Assert.Equal([Good.StoneSpear, Good.WoodSpear], answer.Orders.Cast<Send>().Select(order => order.Errand.Good));
        Assert.All(answer.Orders.Cast<Send>(), order => Assert.Equal((ErrandKind.Hunt, deer.Id, store.Id), (order.Errand.Kind, order.Errand.To, order.Errand.From)));
        Assert.Equal(4, Click(people, Herd(HerdType.Rabbits, 60, 80)).Orders.Count);
    }

    [Fact]
    public void Who_cannot_carry_the_animal_stays_and_another_person_gets_the_spear()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 1));
        var (weak, strong) = (_town.Person(30, 30, 75, 25).Id, _town.Person(32, 30).Id);
        var pigs = Herd(HerdType.WildPigs, 60, 60);
        Assert.Equal("order.hunt.weak", Click([weak], pigs).Text);
        Assert.Equal(strong, Assert.IsType<Send>(Assert.Single(Click([weak, strong], pigs).Orders)).Person);
    }

    [Fact]
    public void An_order_can_use_the_spears_of_a_camp()
    {
        _town.Building(BuildingType.Store, 20, 20);
        var camp = _town.Building(BuildingType.HuntersCamp, 34, 34, 0, (Good.StoneSpear, 1));
        Assert.Equal(camp.Id, Assert.IsType<Send>(Assert.Single(Click([_town.Person(30, 30).Id], Herd(HerdType.Deer, 60, 60)).Orders)).Errand.From);
    }

    [Fact]
    public void A_click_that_sends_nobody_says_why()
    {
        int[] people = [_town.Person(30, 30).Id];
        var deer = Herd(HerdType.Deer, 60, 60);
        Assert.Equal("order.no-store", Click(people, deer).Text);
        _town.Building(BuildingType.Store, 20, 20);
        Assert.Equal("refusal.NeedsSpear", Click(people, deer).Text);
        Assert.Equal("order.hunt.few.Deer", Click(people, Herd(HerdType.Deer, 60, 90, 2, 1)).Text);
    }

    [Fact]
    public void The_panel_of_a_herd_says_what_the_hunters_leave()
    {
        Assert.Equal(Thing.Herd, Kind.Of(World, Herd(HerdType.Deer, 60, 60).Id).Thing);
        string Say(int grown, int young = 0) => HuntWords.State(World, English, Herd(HerdType.Deer, 60, 60, grown, young).Id);
        Assert.Equal("6 deer, 2 of them young. Hunters always leave a pair and the young. To hunt, select people and right-click the animals.", Say(4, 2));
        Assert.StartsWith("6 deer, one of them young. Hunters", Say(5, 1), StringComparison.Ordinal);
        Assert.StartsWith("6 deer. Hunters", Say(6), StringComparison.Ordinal);
        Assert.Equal("1 deer. Too few to hunt. More are born in spring.", Say(1));
        Assert.Equal("", HuntWords.State(World, English, 9_999));
    }

    [Fact]
    public void The_action_key_throws_at_the_animal_in_front_of_the_body()
    {
        var herd = World.Get<WildHerd>(Herd(HerdType.Deer, 80, 80));
        var spot = Herds.Spot(herd, Herds.Nearest(herd, new(0, herd.From.Z), World.Now), World.Now);
        var me = _town.Puppet(20, 20);
        Hand Look(int metres, Good tool, float east = 1)
        {
            World.Set(me, new Position(spot.X - (metres * 1000), spot.Z));
            World.Set(me, Hands.Empty with { Tool = tool });
            return new Handwork(World, English, me.Id).Look(World.Get<Position>(me)!, new Vector2(east, 0));
        }
        Assert.Contains("closer", Look(30, Good.StoneSpear).Why, StringComparison.Ordinal);
        Assert.DoesNotContain(Look(12, Good.StoneSpear, -1).Choices, choice => choice.Act.Deed == Deed.Throw);
        Assert.False(Look(12, Good.None).IsSure);
        var hand = Look(12, Good.StoneSpear);
        Assert.True(hand.IsSure, hand.Why);
        Assert.Equal("Hunt the deer. About 7 of 10 throws hit", hand.Choices[0].Text);
        _town.Do(me, hand.Choices[0].Act);
        Assert.Single(World.All<FlyingSpear>());

        // The player reads how the throw ended, and where the own spear lies. Another one in a store is no help now.
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.WoodSpear, 1));
        _town.Run(20);
        var after = new Handwork(World, English, me.Id).Look(World.Get<Position>(me)!, new Vector2(1, 0));
        Assert.Matches(World.All<Prey>().Count > 0 ? "You hit it. The animal and your spear lie 1. m away" : "You missed. Your spear lies .. m away", after.Why);
        Assert.Equal("", after.Tip);
    }

    [Fact]
    public void The_action_key_says_why_somebody_cannot_hunt_and_how_a_stone_ended()
    {
        Hand Look(Entity entity, Good tool, out Entity me)
        {
            var herd = World.Get<WildHerd>(entity);
            var spot = Herds.Spot(herd, Herds.Nearest(herd, new(0, herd.From.Z), World.Now, onlyGrown: true), World.Now);
            me = _town.Puppet(20, 20);
            World.Set(me, new Position(spot.X - 7_000, spot.Z));
            World.Set(me, Hands.Empty with { Tool = tool });
            return new Handwork(World, English, me.Id).Look(World.Get<Position>(me)!, new Vector2(1, 0));
        }
        Assert.Equal("Put the tool down first, to hunt", Look(Herd(HerdType.Deer, 80, 80), Good.StoneAxe, out _).Why);
        Assert.Equal("Hunters leave the young and the last pair", Look(Herd(HerdType.Deer, 140, 80, 2, 1), Good.StoneSpear, out _).Why);
        var throwing = Look(Herd(HerdType.Rabbits, 80, 140), Good.None, out var hunter);
        Assert.Equal("Throw a stone at the rabbit. About 3 of 10 throws hit", throwing.Choices[0].Text);
        _town.Do(hunter, throwing.Choices[0].Act);
        _town.Run(8);
        var after = new Handwork(World, English, hunter.Id).Look(World.Get<Position>(hunter)!, new Vector2(1, 0)).Why;
        Assert.Equal(World.All<Prey>().Count > 0 ? "You hit it. Fetch the animal" : "You missed", after);
    }

    // The tip about a tool names its place, so each such place has words.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_place_with_tools_has_words(string language)
    {
        var texts = Texts.Load(language);
        Assert.All(PeopleKinds.Of(Civilization.Rome).Buildings.Where(type => BuildingKinds.Of(type, Civilization.Rome).Tool != ToolUse.None), type => Assert.NotEqual($"in.{type}", texts[$"in.{type}"]));
    }
}
