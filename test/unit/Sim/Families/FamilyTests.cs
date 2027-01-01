using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Families;

public sealed class FamilyTests
{
    [Fact]
    public void Two_single_adults_marry_and_live_together_but_brother_and_sister_do_not()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(20, 28, age: 44);
        var sister = town.Child(22, 28, 18, parents);
        var brother = town.Child(24, 28, 20, parents);
        town.World.Set(brother, town.World.Get<Citizen>(brother) with { Sex = Sex.Male });
        town.Run(1_100);
        Assert.Equal(0, Family.Of(town.World, sister).Partner);
        var groom = town.Settler(26, 28, 22, sex: Sex.Male);
        town.Run(700);
        Assert.Equal(groom.Id, Family.Of(town.World, sister).Partner);
        Assert.Equal(sister.Id, Family.Of(town.World, groom).Partner);
    }

    [Fact]
    public void Old_people_die_and_young_ones_do_not()
    {
        var town = new SmallTown();
        for (var i = 0; i < 12; i++)
        {
            town.Settler(10 + i, 20, age: i < 6 ? 90 : 40);
        }
        for (var i = 0; i < 8 * Day && town.People() > 6; i++)
        {
            foreach (var (person, _) in i % 500 == 0 ? town.World.All<Needs>() : [])
            {
                town.World.Set(person, Needs.Fresh);
            }
            town.World.Tick();
        }
        Assert.Equal(6, CityLog.Of(town.World).DiedOfAge);
        Assert.All(town.World.All<Citizen>(), item => Assert.True(Body.Age(item.Component, town.World.Now) < 50));
    }

    [Fact]
    public void The_goods_of_a_dead_person_lie_outside_the_building_where_a_carrier_can_take_them()
    {
        var town = new SmallTown();
        var hut = town.Building(BuildingType.Hut, 20, 20);
        var person = town.Settler(21, 21);
        town.World.Set(person, new Hands(Good.Bread, 4, Good.StoneAxe));
        Deaths.Die(town.World, person, DeathCause.OldAge);
        Assert.False(town.World.Has<Citizen>(person));
        Assert.Equal((4, 1), (town.Total(Good.Bread), town.Total(Good.StoneAxe)));
        var door = town.World.Get<Building>(hut).Entrance;
        Assert.All(town.World.All<Pile>(), pile => Assert.Equal(door, Cell.Of(town.World.Get<Position>(pile.Entity))));
    }

    [Theory]
    [InlineData(80, 20, true, true)]
    [InlineData(10, 20, true, false)] // Too little food
    [InlineData(80, 4, true, false)] // Too little wood for the homes
    [InlineData(80, 20, false, false)] // No free home
    public void A_new_family_comes_only_to_a_city_with_food_fuel_and_a_free_home(int bread, int wood, bool hasRoom, bool comes)
    {
        var (town, store) = Hamlet(hasRoom ? 2 : 1, 2, (Good.Bread, bread), (Good.Wood, wood));
        if (!hasRoom)
        {
            town.Settler(20, 35, 30);
        }
        for (var i = 0; i < 12 && CityLog.Of(town.World).Arrived == 0; i++)
        {
            town.Run(600);
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, wood))));
        }
        Assert.Equal(comes, CityLog.Of(town.World).Arrived >= 2);
        Assert.Equal(CityLog.Of(town.World).Arrived, Statistics.Of(town.World).Total[Statistic.PeopleArrived]);
        if (comes)
        {
            var guest = town.World.All<Needs>()[^1].Entity;
            Assert.NotEqual(0, town.HomeOf(guest));
            Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.FamilyCame);
        }
    }

    [Theory]
    [InlineData(3, 0, true)]
    [InlineData(-3, 0, false)]
    [InlineData(3, 3, false)] // Nobody travels in winter
    public void New_people_come_to_a_happy_city_and_not_in_winter(int mood, int day, bool comes)
    {
        var (town, store) = Hamlet(2, 0);
        town.WaitUntil(day * Calendar.TicksPerSeason);
        town.Couple(28, 35);
        town.Couple(30, 35);
        for (var i = 0; i < (day == 0 ? 120 : 18) && CityLog.Of(town.World).Arrived == 0; i++)
        {
            foreach (var (person, _) in town.World.All<Mood>())
            {
                town.World.Set(person, new Mood(mood, MoodReasons.None));
            }
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 20))));
            // The arrivals look at the mood before it changes again.
            town.Run(i % 2 == 0 ? 599 : 1);
        }
        Assert.Equal(comes, CityLog.Of(town.World).Arrived > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_leaves_with_a_body_that_the_player_controls(bool isLedOneUnhappy)
    {
        var town = new SmallTown();
        town.WaitUntil(MigrationSystem.Patience);
        var (woman, man) = town.Couple(30, 36);
        town.World.Set(woman, new Controlled());
        for (var i = 0; i < 20; i++)
        {
            // The families decide in the middle of each 300 ticks, before the moods change again.
            town.WaitUntil(((town.World.Now / 300) * 300) + 449);
            town.World.Set(isLedOneUnhappy ? woman : man, new Mood(-50, MoodReasons.None, 0));
            town.World.Set(isLedOneUnhappy ? man : woman, new Mood(20, MoodReasons.None));
            town.Run(1);
            town.World.Set(woman, Needs.Fresh);
            town.World.Set(man, Needs.Fresh);
            Assert.False(town.World.Has<Leaving>(man));
        }
    }

    [Fact]
    public void Nobody_gives_an_order_to_a_person_who_goes_away()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20);
        var tree = town.Tree(30, 30);
        var person = town.Settler(24, 28);
        town.World.Set(person, new Leaving(SmallTown.At(0, 28), 0));
        town.Run(1);
        Order[] orders = [new TakeControl(person.Id), new AssignJob(person.Id, camp.Id), new Send(person.Id, new(ErrandKind.Chop, tree.Id)), new Perform(person.Id, Act.Wait(50))];
        foreach (var order in orders)
        {
            town.Order(order);
        }
        town.Run(1);
        Assert.Equal(orders.Select(order => (order, Refusal.LeavesTheCity)), town.World.All<RefusedOrder>().Select(item => (item.Component.Order, item.Component.Reason)));
        Assert.False(town.World.Has<Controlled>(person) || town.World.Has<Job>(person));
    }

    // 45 and 33 are 12 years apart, and that is the limit.
    [Theory]
    [InlineData(33, true)]
    [InlineData(32, false)]
    public void A_widow_marries_again_but_not_a_much_younger_man(int age, bool marries)
    {
        var town = new SmallTown();
        var (widow, dead) = town.Couple(20, 28, age: 45);
        Deaths.Die(town.World, dead, DeathCause.OldAge);
        var man = town.Settler(24, 28, age, sex: Sex.Male);
        town.Run(501);
        Assert.Equal(marries ? man.Id : dead.Id, Family.Of(town.World, widow).Partner);
    }

    [Fact]
    public void Very_unhappy_people_leave_on_foot_after_a_long_time_and_take_nothing_away()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.StoneAxe, 3), (Good.StonePick, 3), (Good.StoneFieldTools, 3), (Good.Bread, 80));
        town.Building(BuildingType.Well, 38, 30);
        var (woman, man) = town.Couple(30, 36);
        foreach (var person in new[] { woman, man })
        {
            town.World.Set(person, new Mood(-50, MoodReasons.None, 0));
        }
        // Without a home, with porridge and after a death, nobody feels fine.
        for (var i = 0; !town.World.Has<Leaving>(woman); i++)
        {
            Assert.True(i < 3 * Day);
            foreach (var person in i % 100 == 0 ? new[] { woman, man } : [])
            {
                town.World.Set(person, new Grief(town.World.Now));
                town.World.Set(person, town.NeedsOf(person) with { LastMeal = Good.Grain, Food = 900 });
            }
            town.World.Tick();
        }
        Assert.InRange(town.World.Now, MigrationSystem.Patience, 3 * Day);
        Assert.True(town.World.Has<Leaving>(man));
        town.Run(20);
        Assert.Empty(town.World.All<Job>());
        town.Until(() => town.People() == 0, Day - 100);
        Assert.Equal(2, CityLog.Of(town.World).Left);
        Assert.Equal(3, town.Total(Good.StoneAxe));
        Assert.Equal(80, town.Total(Good.Bread));
        Assert.Equal(80, town.Stored(store, Good.Bread));
    }
}
