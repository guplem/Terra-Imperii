using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Homes;

// What players of the first version found.
public sealed class FarPlaceReviewTests
{
    private static Notice? Find(World world, NoticeKind kind) => world.All<Notice>().Select(item => item.Component).FirstOrDefault(notice => notice.Kind == kind);

    [Fact]
    public void An_order_to_carry_over_a_long_way_is_not_lost_to_the_thirst()
    {
        var town = new SmallTown(280);
        var (near, far) = (town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 20)), town.Building(BuildingType.Store, 230, 30, 0, (Good.Stone, 10)));
        town.Building(BuildingType.Well, 236, 34);
        var person = town.Settler(228, 36);
        town.World.Set(person, town.World.Get<Needs>(person) with { Water = 650 });
        town.Order(new Send(person.Id, new(ErrandKind.Haul, near.Id, far.Id, Good.Stone, 2)));
        town.Run(2);
        Assert.True(Sent.Is(town.World, person));
        town.Until(() => town.Stored(near, Good.Stone) == 2 || !Sent.Is(town.World, person), 9_000);
        Assert.Equal(2, town.Stored(near, Good.Stone));
    }

    [Fact]
    public void A_family_that_moves_has_its_new_home_at_once()
    {
        var far = new FarPlace(140, (Good.Bread, 100));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 72))));
        var (_, couple) = far.Settle(1);
        far.Town.Run(37);
        far.Give(new MoveHome(couple.Man.Id, far.SecondHut.Id));
        Assert.Equal(2, far.World.Get<Household>(far.SecondHut).People);
        Assert.False(far.World.Has<Household>(far.FarHut));
    }

    [Fact]
    public void A_far_store_that_nobody_needs_any_more_is_no_warning()
    {
        var far = new FarPlace(140, (Good.Bread, 100));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 72))));
        var (_, couple) = far.Settle(1);
        var near = far.World.All<Building>().First(item => item.Component.Role == Role.Home).Entity;
        far.Give(new MoveHome(couple.Man.Id, near.Id));
        for (var i = 0; i < 400; i++)
        {
            far.Town.Run(5);
            Assert.Null(Find(far.World, NoticeKind.StoreRunsOut));
        }
    }

    // A river without a bridge. The store on the other bank looks near and helps nobody.
    [Fact]
    public void A_store_behind_water_feeds_nobody_and_the_warning_comes_in_time()
    {
        var town = new SmallTown(200, (c, _) => c is >= 60 and < 66 ? Ground.Sea : Ground.Grass);
        var old = town.Building(BuildingType.Store, 40, 30, 0, (Good.Bread, 200));
        var home = town.Building(BuildingType.Hut, 40, 42, 2);
        var neighbors = town.Couple(44, 38);
        town.Order(new MoveHome(neighbors.Man.Id, home.Id));
        var store = town.Building(BuildingType.Store, 74, 30, 0, (Good.Bread, 14));
        var hut = town.Building(BuildingType.Hut, 74, 42, 2);
        town.Building(BuildingType.Well, 84, 34);
        var couple = town.Couple(78, 38);
        town.Order(new MoveHome(couple.Man.Id, hut.Id));
        town.Until(() => Find(town.World, NoticeKind.StoreRunsOut)?.Place == store.Id, Calendar.TicksPerDay * 4);
        Assert.Equal(1_000, town.World.Get<Needs>(couple.Woman).Health);
        Assert.Equal(StoreState.NoWay, StoreWork.StateOf(town.World, store));
        Assert.InRange(NearStore.FoodDays(town.World, store), 100, 150);
        Assert.True(town.Stored(old, Good.Bread) > 100);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_wedding_keeps_the_home_that_the_player_chose(bool isOfTheOlderOne)
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 100));
        var (one, other) = (town.Building(BuildingType.Hut, 30, 44, 2), town.Building(BuildingType.Hut, 60, 44, 2));
        var couple = town.Couple(40, 40);
        var (chooser, partner) = isOfTheOlderOne ? (couple.Woman, couple.Man) : (couple.Man, couple.Woman);
        foreach (var (chosen, home) in new[] { (other, one), (one, other) })
        {
            town.World.Set(chooser, new Resident(chosen.Id));
            town.World.Set(chooser, new ChosenHome(chosen.Id));
            town.World.Set(partner, new Resident(home.Id));
            town.World.Remove<ChosenHome>(partner);
            town.Run(200);
            Assert.Equal((chosen.Id, chosen.Id), (town.HomeOf(chooser), town.HomeOf(partner)));
        }
    }

    [Fact]
    public void Who_lives_beside_a_far_work_and_has_other_work_keeps_nobody_away_from_it()
    {
        var far = new FarPlace(130, (Good.Bread, 200), (Good.StonePick, 4));
        var quarry = far.Town.Building(BuildingType.Quarry, far.FarColumn + 14, far.Column - 6);
        var (_, pioneers) = far.Settle(4);
        far.Give(new AssignJob(pioneers.Man.Id, far.FarStore.Id));
        far.Give(new AssignJob(pioneers.Woman.Id, far.FarStore.Id));
        far.Town.Until(() => HireSystem.Workers(far.World, quarry).Count >= 2, 6_000);
    }

    // A few metres more or less never turn the town into something else.
    [Fact]
    public void A_hut_that_stands_some_metres_farther_away_changes_nothing()
    {
        int Workers(int column)
        {
            var town = new SmallTown(260);
            town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 200), (Good.StonePick, 4));
            town.Building(BuildingType.Well, 38, 34);
            town.Building(BuildingType.Hut, 30, 44, 2);
            var hut = town.Building(BuildingType.Hut, column, 44, 2);
            var quarry = town.Building(BuildingType.Quarry, 46, 30);
            var couple = town.Couple(column + 2, 42);
            town.Order(new MoveHome(couple.Man.Id, hut.Id));
            var most = 0;
            for (var i = 0; i < 30; i++)
            {
                town.Run(100);
                most = Math.Max(most, HireSystem.Workers(town.World, quarry).Count);
            }
            return most;
        }
        int[] all = [.. Enumerable.Range(0, 5).Select(i => Workers(158 + (i * 4)))];
        Assert.True(all[0] > 0);
        Assert.All(all, count => Assert.Equal(all[0], count));
    }

    [Fact]
    public void A_store_calls_as_much_food_as_it_lacks_and_not_so_much_of_each_kind()
    {
        var far = new FarPlace(140, (Good.Bread, 75), (Good.Meat, 15), (Good.Berries, 15));
        far.Settle(1);
        var most = 0;
        for (var i = 0; i < 100; i++)
        {
            far.Town.Run(20);
            var (need, held) = (far.World.Get<StoreNeed>(far.FarStore), far.World.Get<Stock>(far.FarStore).Held);
            most = Math.Max(most, GoodKinds.Foods.Sum(food => Math.Max(0, need.Least[food] - held[food]) * Needs.FoodIn(food)));

            // The source gives some of each food, and keeps in all what its own homes need.
            var (source, stock) = (far.World.Get<StoreNeed>(far.Store), far.World.Get<Stock>(far.Store).Held);
            var given = GoodKinds.Foods.Sum(food => Math.Max(0, stock[food] - source.Least[food]) * Needs.FoodIn(food));
            Assert.True(Needs.FoodIn(stock) - given >= source.People * Needs.FoodPerDay);
            Assert.True(stock[Good.Bread] == 0 || source.Least[Good.Bread] > 0);
        }
        Assert.InRange(most, 1, (2 * 4 * Needs.FoodPerDay) + (21 * Needs.FoodIn(Good.Bread)));
    }

    [Fact]
    public void A_store_with_an_open_ask_keeps_what_people_brought()
    {
        var far = new FarPlace(140, (Good.Bread, 200), (Good.Stone, 0));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Bread, 60), (Good.Stone, 40))));
        far.Give(new AskFor(far.FarStore.Id, Good.Stone, AskForm.Bring, 30));
        far.Settle(4);
        for (var i = 0; i < 90; i++)
        {
            far.Town.Run(100);
            Assert.True(far.Town.Stored(far.FarStore, Good.Stone) >= 40);
        }
    }

    [Fact]
    public void A_store_with_no_home_near_it_keeps_its_part_as_before()
    {
        var far = new FarPlace(140, (Good.Bread, 200));
        far.World.Set(far.FarStore, new Stock(Amounts.Of((Good.Wood, 12), (Good.Stone, 12))));
        var home = far.World.All<Building>().First(item => item.Component.Role == Role.Home).Entity;
        var couple = far.Town.Couple(far.Column, far.Column);
        far.Give(new MoveHome(couple.Man.Id, home.Id));
        far.Town.Run(Calendar.TicksPerDay);
        Assert.Equal((12, 12), (far.Town.Stored(far.FarStore, Good.Wood), far.Town.Stored(far.FarStore, Good.Stone)));
        Assert.True(Supply.Part(far.World, far.FarStore, Good.Wood) > 0);
    }

    [Fact]
    public void The_player_can_take_the_choice_of_a_home_back()
    {
        var far = new FarPlace(140, (Good.Bread, 200));
        var (_, couple) = far.Settle(1);
        Assert.True(far.World.Has<ChosenHome>(couple.Man));
        far.Give(new MoveHome(couple.Woman.Id, 0));
        Assert.Empty(far.World.All<ChosenHome>());
        Assert.Empty(far.World.All<RefusedOrder>());
        Assert.Equal(far.FarHut.Id, far.Town.HomeOf(couple.Man));
    }
}
