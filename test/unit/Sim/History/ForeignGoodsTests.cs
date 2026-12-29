using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Xunit;

namespace Terra.Sim.Tests.History;

// Goods that go to another city or come from it are not made and not used here.
public sealed class ForeignGoodsTests
{
    private static int Ours(SmallTown town, Good good) =>
        Ownership.All<Stock>(town.World, 0).Sum(item => item.Component.Held[good])
        + Ownership.All<Pile>(town.World, 0).Where(item => item.Component.Good == good).Sum(item => item.Component.Amount)
        + Ownership.All<Citizens.Hands>(town.World, 0).Sum(item => item.Component.Holds(good));

    [Fact]
    public void Each_load_of_a_trade_is_in_the_count()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.World.Set(town.World.Create(), new Agreement(city, 0, new(Good.Bread, 6), new(Good.Stone, 2), 3, 0, 90 * Calendar.TicksPerDay));
        for (var i = 0; i < 9_000; i++)
        {
            town.Run(1);
            var log = GoodsLog.Of(town.World);
            foreach (var (good, start) in ((Good, int)[])[(Good.Wood, 0), (Good.Stone, 60), (Good.Bread, 60)])
            {
                Assert.Equal(Ours(town, good), start + log.Made[good] + log.Got[good] - log.Used[good] - log.Given[good]);
            }
        }
        var end = GoodsLog.Of(town.World);
        Assert.True(end.Got[Good.Bread] >= 6 && end.Given[Good.Stone] >= 2, $"{end}");
    }

    [Fact]
    public void A_present_leaves_the_city_and_a_visitor_can_put_one_on_the_ground()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.Order(DealTown.Present(city, Good.Bread));
        town.Until(() => GoodsLog.Of(town.World).Given[Good.Bread] == 12, 6_000);

        var visitor = town.Person(30, 50).For(town, city);
        town.World.Set(visitor, new Citizens.Hands(Good.Wood, 1, Good.None));
        town.World.Set(visitor, new Journey(0, Purpose.BringGift, 0, Stage.Deliver, town.World.Now, new(Good.Wood, 1), Load.None));
        Assert.Equal(Refusal.None, ActionRules.Start(town.World, visitor, Act.Put(default, Good.Wood, 1)));
        town.Until(() => GoodsLog.Of(town.World).Got[Good.Wood] == 1, 100);
    }

    [Fact]
    public void Half_of_the_material_of_an_old_building_comes_back()
    {
        var town = new SmallTown();
        var hut = town.Building(BuildingType.Hut, 20, 20);
        town.Person(20, 26);
        town.Order(new Demolish(hut.Id));
        town.Until(() => !town.World.Has<Building>(hut), 6_000);
        Assert.Equal((3, 3), (GoodsLog.Of(town.World).Made[Good.Wood], Ours(town, Good.Wood)));
    }
}
