using System.Numerics;
using Terra.Play.Direct;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// A body under direct control eats, drinks, sleeps and lights the fire with the same key as the work.
public sealed class BodyWorkTests
{
    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();

    private Hand Look(Entity me) =>
        new Handwork(_town.World, English, me.Id).Look(_town.World.Get<Position>(me)!, new Vector2(0, 1));

    private static string[] Words(Hand hand) => [.. hand.Choices.Select(choice => choice.Text)];

    private Entity Me(Needs needs, int c = 20, int r = 20)
    {
        var me = _town.Puppet(c, r);
        _town.World.Set(me, needs);
        return me;
    }

    private void Press(Entity me)
    {
        var hand = Look(me);
        Assert.True(hand.IsSure, hand.Why);
        _town.Order(new Perform(me.Id, hand.Choices[0].Act));
        _town.Run(1);
        Assert.Empty(_town.World.All<RefusedOrder>());
        _town.Until(() => !_town.World.Has<Doing>(me), 2_000);
    }

    [Fact]
    public void A_hungry_person_takes_one_meal_from_the_store_and_eats_it()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 50), (Good.Bread, 20));
        var me = Me(Needs.Fresh with { Food = 200 });
        _town.World.Set(me, _town.World.Get<Building>(store)!.Entrance.Center);
        Assert.Equal("Take 5 loaves", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal("Eat 5 loaves", Look(me).Choices[0].Text);
        Press(me);
        Assert.True(_town.World.Get<Needs>(me)!.Food > 900);
        Assert.Equal(15, _town.Stored(store, Good.Bread));
        Assert.StartsWith("Take", Look(me).Choices[0].Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(200, 0)]
    [InlineData(700, 1)]
    public void Thirst_puts_the_drink_before_the_work_of_the_well(int water, int place)
    {
        var well = _town.Building(BuildingType.Well, 30, 30);
        var me = Me(Needs.Fresh with { Water = water });
        _town.World.Set(me, _town.World.Get<Building>(well)!.Entrance.Center);
        Assert.Equal(place, Array.IndexOf(Words(Look(me)), "Drink water"));
    }

    [Fact]
    public void At_home_in_winter_a_person_lights_the_fire_and_sleeps()
    {
        while (_town.World.Now < 3 * Calendar.TicksPerSeason)
        {
            _town.World.Tick();
        }
        var home = _town.Building(BuildingType.Hut, 20, 20, 0, (Good.Wood, 1));
        var building = _town.World.Get<Building>(home)!;
        var me = Me(Needs.Fresh with { Warmth = 200, Sleep = 300 });
        _town.World.Set(me, new Resident(home.Id));
        _town.World.Set(me, building.Entrance.Center);
        Assert.Equal("Go in: Light the fire", Look(me).Choices[0].Text);
        Press(me);
        Assert.Equal(["Light the fire", "Sleep"], Words(Look(me)));
        Press(me);
        Assert.True(Hearth.IsLit(_town.World, home));
        Assert.Equal(["Sleep", "Sit at the fire"], Words(Look(me)));
        _town.World.Set(home, new Hearth(0));
        Assert.Equal("There is no wood at home. Bring a log", Look(me).Tip);
    }

    [Theory]
    [InlineData(600, "Go in: Sleep", "Take 2 loaves")]
    [InlineData(300, "Take 4 loaves", "Go in: Sleep")]
    public void The_bread_at_home_comes_first_only_for_a_hungry_person(int food, string first, string second)
    {
        var home = _town.Building(BuildingType.Hut, 20, 20, 0, (Good.Bread, 12));
        _town.World.Set(home, new Household(2, false, 10, false, false));
        var me = Me(Needs.Fresh with { Food = food, Sleep = 800 });
        _town.World.Set(me, new Resident(home.Id));
        _town.World.Set(me, _town.World.Get<Building>(home)!.Entrance.Center);
        Assert.Equal([first, second], Words(Look(me)));
    }

    [Fact]
    public void Nobody_lies_down_on_the_ground_by_accident()
    {
        Assert.Empty(Look(Me(Needs.Fresh)).Choices);
        var hand = Look(Me(Needs.Fresh with { Sleep = 100 }, 40, 40));
        Assert.Equal(["Sleep on the ground"], Words(hand));
        Assert.False(hand.IsSure);
    }

    [Fact]
    public void Only_a_need_that_hurts_gets_words()
    {
        var me = Me(new(100, 900, 900, 350, 1000, Good.Bread));
        Assert.Equal(["Food"], NeedWords.Urgent(_town.World, me.Id).Select(need => need.Name));
        Assert.All(NeedWords.Bars(_town.World, me.Id), need => Assert.True(English.Has($"hand.need.{need.Name}")));
    }

    [Fact]
    public void Warm_clothes_in_the_hands_go_on_the_body()
    {
        var me = Me(Needs.Fresh);
        _town.World.Set(me, new Hands(Good.Clothes, 1, Good.None));
        var dress = Look(me).Choices.First(choice => choice.Act.Deed == Deed.Dress);
        _town.Order(new Perform(me.Id, dress.Act));
        _town.Until(() => _town.World.Has<Garment>(me), 500);
        Assert.Equal(0, _town.Total(Good.Clothes));
    }
}
