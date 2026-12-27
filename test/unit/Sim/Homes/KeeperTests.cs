using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Homes;

public sealed class KeeperTests
{
    private static readonly (Good, int)[] Shelves = [(Good.Bread, 60), (Good.Berries, 20), (Good.Wood, 20)];

    [Fact]
    public void The_keeper_goes_to_the_store_once_and_comes_home_with_several_goods()
    {
        var (town, store) = Hamlet(1, 2, Shelves);
        town.Run(1);
        var home = Home(town);
        var most = 0;
        var trips = 0;
        var wasFull = false;
        town.Until(() =>
        {
            var baskets = town.World.All<Basket>();
            Assert.All(baskets, item => Assert.Equal(Keeper(town, home), item.Entity.Id));
            most = Math.Max(most, baskets.Sum(item => Kinds(item.Component.Held)));
            trips += baskets.Count > 0 && !wasFull ? 1 : 0;
            wasFull = baskets.Count > 0;
            return town.Stored(home, Good.Bread) >= 12 && town.Stored(home, Good.Berries) > 0;
        }, 1_500);
        Assert.Equal((2, 1), (most, trips));
        Assert.Equal((60, 20), (town.Total(Good.Bread), town.Total(Good.Berries)));
        Assert.True(town.Stored(store, Good.Bread) < 60);
    }

    [Fact]
    public void The_keeper_stops_at_a_second_place_near_the_way_home()
    {
        var (town, _) = Hamlet(1, 1, (Good.Berries, 20));
        var bakery = town.Building(BuildingType.Bakery, 38, 24, 0, (Good.Bread, 30));
        town.Until(() => town.World.All<Basket>().Any(item => Kinds(item.Component.Held) == 2), 2_000);
        town.Until(() => town.Stored(Home(town), Good.Bread) > 0 && town.Stored(Home(town), Good.Berries) > 0, 1_000);
        Assert.Equal((30, 20), (town.Total(Good.Bread), town.Total(Good.Berries)));
        Assert.True(town.Stored(bakery, Good.Bread) < 30);
    }

    [Fact]
    public void A_family_chooses_somebody_without_a_job_and_then_an_old_person()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var worker = town.Settler(20, 30, 50);
        var parents = town.Couple(22, 30, 50);
        var child = town.Child(24, 30, 20, parents);
        // A place with no open job, so nobody else goes to work.
        var workplace = town.Building(BuildingType.Well, 40, 40).Id;
        town.World.Set(worker, new Job(workplace, true));
        town.World.Set(parents.Woman, new Job(workplace, true));
        town.Run(1);
        var home = Home(town);
        Assert.Equal(parents.Man.Id, Keeper(town, home));

        // Another adult is there at once when the keeper cannot.
        town.World.Set(parents.Man, new Controlled());
        town.Run(100);
        Assert.Equal(child.Id, Keeper(town, home));
    }

    [Fact]
    public void The_keeper_of_the_player_stays_and_comes_back()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(22, 30, 50);
        var child = town.Child(24, 30, 20, parents);
        town.Run(1);
        var home = Home(town);
        town.Order(new ChooseKeeper(home.Id, child.Id));
        town.Run(101);
        Assert.Equal(child.Id, Keeper(town, home));
        town.World.Set(child, new Controlled());
        town.Run(100);
        Assert.NotEqual(child.Id, Keeper(town, home));
        town.World.Remove<Controlled>(child);
        town.Run(100);
        Assert.Equal(child.Id, Keeper(town, home));
        town.World.Destroy(child);
        town.Run(100);
        Assert.Contains(Keeper(town, home), new[] { parents.Woman.Id, parents.Man.Id });
    }

    [Fact]
    public void Only_an_adult_of_the_home_can_keep_it()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(22, 30);
        var child = town.Child(24, 30, 6, parents);
        town.Run(1);
        var guest = town.Person(30, 30);
        town.Order(new ChooseKeeper(Home(town).Id, child.Id));
        town.Run(1);
        Assert.Equal(Refusal.TooYoung, town.World.All<RefusedOrder>().Single().Component.Reason);
        Assert.Equal(Refusal.WrongPlace, Keepers.Appoint(town.World, Home(town), guest));
    }

    [Fact]
    public void Other_work_puts_the_basket_on_the_ground_and_nothing_is_lost()
    {
        var (town, _) = Hamlet(1, 1, Shelves);
        town.Until(() => town.World.All<Basket>().Any(item => item.Component.Held.Total > 3), 1_500);
        var keeper = town.World.All<Basket>()[0].Entity;
        town.Order(new Send(keeper.Id, new(ErrandKind.Build, town.Site(BuildingType.Hut, 45, 45).Id)));
        town.Run(30);
        Assert.False(town.World.Has<Basket>(keeper));
        Assert.Equal((60, 20, 20), (town.Total(Good.Bread), town.Total(Good.Berries), town.Total(Good.Wood)));
    }

    [Fact]
    public void A_drink_on_the_way_keeps_the_basket_and_the_way_home()
    {
        var (town, _) = Hamlet(1, 1, Shelves);
        town.Until(() => town.World.All<Basket>().Any(item => item.Component.Held.Total > 3), 1_500);
        var keeper = town.World.All<Basket>()[0].Entity;
        town.World.Set(keeper, town.NeedsOf(keeper) with { Water = 100 });
        ActionRules.Start(town.World, keeper, Act.Wait(1));
        town.Until(() => town.World.TryGet<Doing>(keeper, out var doing) && doing.Act.Deed == Deed.Drink, 600);
        Assert.True(town.World.Has<Basket>(keeper));
        town.Until(() => town.Stored(Home(town), Good.Bread) > 0, 600);
    }

    [Fact]
    public void A_heavy_basket_makes_the_way_slower()
    {
        var (town, _) = Hamlet(1, 1);
        var person = town.Person(30, 34);
        var free = Terra.Sim.Transport.Carriers.Pace(town.World, person, 10);
        town.World.Set(person, new Basket(Amounts.Of((Good.Wood, 2))));
        Assert.True(Terra.Sim.Transport.Carriers.Pace(town.World, person, 10) < free * 3 / 4);
    }

    [Fact]
    public void Nobody_dies_in_winter_when_the_keeper_goes_away()
    {
        var (town, _) = Hamlet(2, 3, (Good.Bread, 200), (Good.Wood, 40));
        town.WaitUntil((3 * Day) + 50);
        foreach (var (home, keeper) in town.World.All<Keeper>().ToArray())
        {
            town.World.Destroy(new(keeper.Person));
        }
        town.WaitUntil((4 * Day) - 10);
        var log = Terra.Sim.Families.CityLog.Of(town.World);
        Assert.Equal((0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.DiedOfCold));
        Assert.All(town.World.All<Household>(), item => Assert.NotEqual(0, Keeper(town, item.Entity)));
        Assert.All(town.World.All<Terra.Sim.Living.Needs>(), item => Assert.True(item.Component.Warmth > 400, $"{item}"));
    }

    [Fact]
    public void An_open_job_goes_to_somebody_who_keeps_no_home_and_the_loom_to_an_old_person()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(22, 30, 30);
        var young = town.Child(30, 30, 20, parents);
        var old = town.Settler(34, 30, 50);
        town.Run(1);
        var keeper = new Entity(Keeper(town, Home(town)));
        Assert.True(LightWork.Reluctance(town.World, keeper, Role.Wood) > LightWork.Reluctance(town.World, young, Role.Wood));
        Assert.Equal(0, LightWork.Reluctance(town.World, young, Role.Weaver));
        Assert.True(LightWork.Reluctance(town.World, old, Role.Wood) > 0 && LightWork.Reluctance(town.World, old, Role.Weaver) < (keeper == old ? 1 : 0));
    }

    [Fact]
    public void Without_free_wood_the_keeper_still_brings_food_in_the_cold_season()
    {
        var (town, _) = Hamlet(1, 1, (Good.Bread, 60));
        town.WaitUntil(2 * Day);

        // The other adult does nothing. Else a carrier can fill the home before the keeper gets up.
        var keeper = Keeper(town, Home(town));
        foreach (var (person, _) in town.World.All<Terra.Sim.Living.Needs>().Where(item => item.Entity.Id != keeper).ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.World.Set(Home(town), new Stock(Amounts.Empty));
        town.Until(() => town.World.All<Basket>().Any(item => item.Component.Held[Good.Bread] > 0), Day / 3);
        town.Until(() => town.Stored(Home(town), Good.Bread) > 0, Day / 6);
    }

    [Fact]
    public void A_home_whose_only_adult_is_led_by_the_player_is_not_left_to_its_keeper()
    {
        var (town, _) = Hamlet(1, 1, Shelves);
        town.Run(1);
        var home = Home(town);
        town.Order(new ChooseKeeper(home.Id, Keeper(town, home)));
        town.Run(1);
        foreach (var (person, _) in town.World.All<Resident>().ToArray())
        {
            town.World.Set(person, new Controlled());
        }
        town.Run(200);
        Assert.Equal(0, Keeper(town, home));
        Assert.All(GoodKinds.All, good => Assert.False(Keepers.Brings(town.World, home, good)));
    }

    [Fact]
    public void A_new_soldier_puts_the_basket_down_before_the_duty()
    {
        var (town, _) = Hamlet(1, 1, Shelves);
        town.Until(() => town.World.All<Basket>().Any(item => item.Component.Held.Total > 3), 1_500);
        var keeper = town.World.All<Basket>()[0].Entity;
        town.Order(new StartDuty(keeper.Id, Terra.Sim.Combat.DutyKind.Defend, 0, new CellList([Cell.Of(SmallTown.At(20, 20))])));
        town.Run(3);
        Assert.False(town.World.Has<Basket>(keeper));
        Assert.Equal((60, 20), (town.Total(Good.Bread), town.Total(Good.Berries)));
    }

    [Fact]
    public void A_person_who_leaves_the_city_leaves_the_food_of_the_family_there()
    {
        var (town, _) = Hamlet(1, 1, Shelves);
        town.Until(() => town.World.All<Basket>().Any(item => item.Component.Held.Total > 3), 1_500);
        var keeper = town.World.All<Basket>()[0].Entity;
        town.World.Set(keeper, new Terra.Sim.Families.Leaving(SmallTown.At(1, 1), town.World.Now));
        ActionRules.Start(town.World, keeper, Act.Wait(1));
        town.Run(3);
        Assert.False(town.World.Has<Basket>(keeper));
        Assert.Equal((60, 20), (town.Total(Good.Bread), town.Total(Good.Berries)));
    }

    private static Entity Home(SmallTown town) => town.World.All<Household>().Single().Entity;

    private static int Keeper(SmallTown town, Entity home) => town.World.TryGet<Keeper>(home, out var keeper) ? keeper.Person : 0;

    private static int Kinds(Amounts goods) => GoodKinds.All.Count(good => goods[good] > 0);
}
