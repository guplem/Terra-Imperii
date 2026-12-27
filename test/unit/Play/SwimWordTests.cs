using System.Numerics;
using Terra.Play.Build;
using Terra.Play.Direct;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// What the player reads about deep water and wet clothes.
public sealed class SwimWordTests
{
    private static readonly Texts English = Texts.Load("en");

    // No ford: the other bank is only for swimmers.
    private readonly SmallTown _town = new(ground: (c, _) => c is >= 30 and <= 33 ? Ground.River : Ground.Grass);

    [Fact]
    public void A_body_with_a_load_reads_why_it_stops_at_the_deep_water()
    {
        var me = _town.Puppet(28, 20);
        var hands = new Handwork(_town.World, English, me.Id);
        var bank = new Position(57_500, SmallTown.At(28, 20).Z);
        Assert.DoesNotContain("deep", hands.Look(bank, new(1, 0)).Why, StringComparison.Ordinal);
        _town.World.Set(me, new Hands(Good.Wood, 2, Good.None));
        Assert.Contains("deep", hands.Look(bank, new(1, 0)).Why, StringComparison.Ordinal);
        Assert.DoesNotContain("deep", hands.Look(bank, new(-1, 0)).Why, StringComparison.Ordinal);
    }

    [Fact]
    public void In_the_water_the_hands_are_busy()
    {
        var me = _town.Puppet(28, 20);
        _town.World.Set(me, new Hands(Good.None, 0, Good.StoneAxe));
        Assert.Empty(new Handwork(_town.World, English, me.Id).Look(SmallTown.At(31, 20), new(1, 0)).Choices);
    }

    [Fact]
    public void The_body_on_the_screen_swims_as_in_the_rules()
    {
        var me = _town.Puppet(28, 20);
        var puppet = new Puppet(_town.World, me.Id);
        for (var i = 0; i < 40 * 60; i++)
        {
            foreach (var act in puppet.Update(new(1, 0), 1 / 60f, new(_town.World.Get<Position>(me).X / 1000f, _town.World.Get<Position>(me).Z / 1000f)))
            {
                OrderSystem.Give(_town.World, new Perform(me.Id, act));
            }
            if (i % 6 == 0)
            {
                _town.Run(1);
            }
        }
        Assert.True(Cell.Of(_town.World.Get<Position>(me)).C > 34);
        Assert.InRange(Vector2.Distance(puppet.Place, new(_town.World.Get<Position>(me).X / 1000f, _town.World.Get<Position>(me).Z / 1000f)), 0, 1.7f);
    }

    [Fact]
    public void A_click_sends_a_swimmer_to_the_other_bank_but_nobody_with_a_load()
    {
        var person = _town.Person(20, 20);
        Response? Click() => new SmartClick(_town.World).At([person.Id], 0, SmallTown.At(40, 20));
        Assert.Equal(Answer.Go, Click()!.Answer);
        _town.World.Set(person, new Hands(Good.Wood, 1, Good.None));
        Assert.Equal("order.no-way", Click()!.Text);
    }

    [Fact]
    public void A_place_that_only_a_swimmer_reaches_is_a_bad_place_for_a_building()
    {
        _town.Person(20, 20);
        var ways = new Ways();
        Assert.True(Draft.At(_town.World, new Design(BuildingType.Hut), SmallTown.At(44, 20), 0).HasNoWay(_town.World, ways));
        Assert.False(Draft.At(_town.World, new Design(BuildingType.Hut), SmallTown.At(14, 20), 0).HasNoWay(_town.World, ways));
    }

    [Fact]
    public void The_panel_says_who_swims_and_who_is_wet()
    {
        var person = _town.Person(20, 20);
        Assert.Equal("", NeedWords.Wetness(_town.World, English, person.Id));
        _town.World.Set(person, new Wet(500, false));
        Assert.Contains("legs", NeedWords.Wetness(_town.World, English, person.Id), StringComparison.Ordinal);
        _town.World.Set(person, new Wet(500, true));
        Assert.Contains("swim", NeedWords.Wetness(_town.World, English, person.Id), StringComparison.Ordinal);
        _town.World.Set(person, SmallTown.At(31, 20));
        Assert.Contains("deep water", PersonWords.Doing(_town.World, English, person.Id), StringComparison.Ordinal);
    }

    [Fact]
    public void The_pointer_says_before_the_click_that_somebody_must_swim()
    {
        var person = _town.Person(20, 20);
        var click = new SmartClick(_town.World);
        Foretold Words(int column) => click.Words(English).Of(click.At([person.Id], 0, SmallTown.At(column, 20))!, 0);
        Assert.False(Words(40).IsQuiet);
        Assert.Equal("Swims there and gets wet", Words(40).Result);
        Assert.Equal("Nada hasta allí y se moja", click.Words(Texts.Load("es")).Of(click.At([person.Id], 0, SmallTown.At(40, 20))!, 0).Result);
        Assert.True(Words(24).IsQuiet);
    }
}
