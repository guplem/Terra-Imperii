using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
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

namespace Terra.Sim.Tests.Cities;

public sealed class OwnershipTests
{
    private static readonly Needs Starving = Needs.Fresh with { Food = 100 };

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_site_gets_goods_only_from_its_own_city(bool isOurs)
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 20));
        if (!isOurs)
        {
            store.For(town, city);
        }
        var site = town.Site(BuildingType.Hut, 20, 30);
        town.Person(25, 38);
        town.Run(1_500);
        Assert.Equal(isOurs, town.Stored(store, Good.Wood) < 20);
        Assert.Equal(isOurs, town.Stored(site, Good.Wood) > 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_hungry_person_eats_only_the_bread_of_the_own_city(bool isOurs)
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        var person = town.Settler(25, 38, needs: Starving);
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 20));
        Piles.Drop(town.World, SmallTown.At(24, 40), Good.Bread, 5, isOurs ? 0 : city);
        if (!isOurs)
        {
            store.For(town, city);
        }
        town.Run(600);
        Assert.Equal(isOurs, town.NeedsOf(person).Food > Starving.Food);
        Assert.Equal(isOurs, town.Total(Good.Bread) < 25);
    }

    [Fact]
    public void Each_city_fills_only_its_own_homes_and_jobs()
    {
        var town = new SmallTown(ground: (_, r) => r > 50 ? Ground.Stone : Ground.Grass);
        var city = town.City(40, 30);
        town.Building(BuildingType.Store, 10, 30, 0, (Good.StoneAxe, 5), (Good.StonePick, 5), (Good.StoneFieldTools, 5), (Good.Bread, 40));
        town.Building(BuildingType.Store, 50, 30, 0, (Good.StoneAxe, 5), (Good.StonePick, 5), (Good.StoneFieldTools, 5), (Good.Bread, 40)).For(town, city);
        var hut = town.Building(BuildingType.Hut, 30, 30);
        var quarry = town.Building(BuildingType.Quarry, 30, 54);
        var ours = town.Settler(40, 40);
        town.Settler(41, 40);
        town.Settler(42, 40);
        var theirs = town.Settler(31, 40).For(town, city);
        town.Run(700);
        Assert.Equal((hut.Id, 0), (town.HomeOf(ours), town.HomeOf(theirs)));
        Assert.Contains(town.World.All<Job>(), item => item.Component.Workplace == quarry.Id);
        Assert.False(town.World.Has<Job>(theirs));
    }

    public static TheoryData<Act, BuildingType> Foreign() => new()
    {
        { Act.Take(new(3), Good.Wood, 1), BuildingType.Store },
        { Act.Put(new(3), Good.Stone, 1), BuildingType.Store },
        { new Act(Deed.Demolish, 3), BuildingType.Store },
        { new Act(Deed.Sleep, 3), BuildingType.Hut },
    };

    [Theory]
    [MemberData(nameof(Foreign))]
    public void The_hand_of_the_player_cannot_touch_the_things_of_a_neighbor(Act act, BuildingType type)
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        Assert.Equal(2, city);
        var building = town.Building(type, 30, 30, 0, (Good.Wood, 5)).For(town, city);
        Assert.Equal(3, building.Id);
        var person = town.Puppet(town.World.Get<Building>(building).Entrance.C, town.World.Get<Building>(building).Entrance.R);
        town.World.Set(person, Needs.Fresh with { Sleep = 100 });
        if (act.Deed == Deed.Put)
        {
            town.World.Set(person, new Hands(Good.Stone, 1, Good.None, 0));
        }
        Assert.Equal(Refusal.NotOurs, ActionRules.Start(town.World, person, act));
        town.World.Remove<Owner>(building);
        Assert.NotEqual(Refusal.NotOurs, ActionRules.Start(town.World, person, act));
    }

    [Fact]
    public void An_order_changes_only_the_own_city()
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        var store = town.Building(BuildingType.Store, 30, 30).For(town, city);
        var camp = town.Building(BuildingType.WoodCamp, 40, 30).For(town, city);
        var site = town.Site(BuildingType.Hut, 20, 30).For(town, city);
        var person = town.Person(25, 38).For(town, city);
        Order[] orders =
        [
            new Demolish(store.Id), new Replace(store.Id, BuildingType.Hut), new CancelSite(site.Id), new TakeControl(person.Id),
            new AssignJob(person.Id, camp.Id), new Send(person.Id, new(ErrandKind.Build, site.Id)), new Perform(person.Id, Act.Wait(5)),
        ];
        foreach (var order in orders)
        {
            town.Order(order);
        }
        town.Run(1);
        Assert.Equal(Enumerable.Repeat(Refusal.NotOurs, orders.Length), town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
        OrderSystem.Give(town.World, new Demolish(store.Id), 0, city);
        town.Run(1);
        Assert.True(town.World.Has<Demolition>(store));
    }

    [Fact]
    public void What_somebody_builds_or_drops_belongs_to_the_own_city()
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 30, 30, 0), 0, city);
        var person = town.Puppet(20, 20).For(town, city);
        town.World.Set(person, new Hands(Good.Wood, 2, Good.None, 0));
        town.Do(person, Act.Drop(Good.Wood, 2));
        Assert.Equal(city, Ownership.Of(town.World, Assert.Single(town.World.All<Site>()).Entity));
        Assert.Equal(city, Ownership.Of(town.World, Assert.Single(town.World.All<Pile>()).Entity));
    }

    // One city is rich and the other one is poor, with the same homes and couples.
    [Theory]
    [InlineData(false, 3, 0)]
    [InlineData(true, 3, 0)]
    [InlineData(true, 80, 0)]
    [InlineData(true, 3, 40)]
    public void New_families_come_only_to_the_rich_city(bool areWeRich, int bread, int wood)
    {
        var town = new SmallTown();
        var city = town.City(50, 30);
        var stores = new[] { town.Building(BuildingType.Store, 8, 30), town.Building(BuildingType.Store, 50, 30).For(town, city) };
        foreach (var (c, owner) in ((int, int)[])[(8, 0), (50, city)])
        {
            town.Building(BuildingType.Well, c + 6, 31).For(town, owner);
            town.Building(BuildingType.Hut, c, 40, 2).For(town, owner);
            town.Building(BuildingType.Hut, c + 5, 40, 2).For(town, owner);
            var (woman, man) = town.Couple(c, 37);
            woman.For(town, owner);
            man.For(town, owner);
        }
        var rich = areWeRich ? 0 : 1;
        int New(int of) => CityLog.Of(town.World, of).Arrived + (bread < 10 ? CityLog.Of(town.World, of).Born : 0);
        for (var i = 0; i < 25 && New(areWeRich ? 0 : city) < 4; i++)
        {
            town.World.Set(stores[rich], new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 40))));
            town.World.Set(stores[1 - rich], new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, wood))));
            town.Run(600);
        }
        Assert.True(New(areWeRich ? 0 : city) > 0);
        Assert.Equal(0, New(areWeRich ? city : 0));
    }

    [Fact]
    public void People_marry_only_in_their_own_city()
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        town.Settler(20, 20);
        var man = town.Settler(21, 20, sex: Sex.Male).For(town, city);
        town.Run(2_000);
        Assert.False(town.World.TryGet<Family>(man, out var family) && family.Partner != 0);
    }

    [Fact]
    public void The_player_reads_nothing_about_the_hunger_of_a_neighbor()
    {
        var town = new SmallTown();
        var city = town.City(40, 30);
        town.Settler(20, 20);
        town.Settler(40, 20, needs: Needs.Fresh with { Food = 0 }).For(town, city);
        town.Run(300);
        Assert.DoesNotContain(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.LittleFood && item.Component.Count > 0);
    }
}
