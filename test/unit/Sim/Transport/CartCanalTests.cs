using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Transport;

// Wheels and water: what a canal does to a cart.
public sealed partial class CartTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Wheels_cross_a_canal_only_on_a_bridge_and_without_one_the_hands_do_the_work(bool hasBridge)
    {
        var (town, store, cart, _) = Yard();
        Dig(town, 30);
        if (hasBridge)
        {
            town.Building(BuildingType.Road, 30, 44);
        }
        town.Person(12, 36);
        HashSet<int> crossed = [];
        town.Until(() =>
        {
            var wheels = Cell.Of(town.World.Get<Position>(cart));
            if (wheels.C == 30)
            {
                crossed.Add(wheels.R);
            }
            return town.Stored(store, Good.Stone) == 8;
        }, 6_000);
        Assert.Equal(hasBridge ? [44] : [], crossed);
    }

    [Fact]
    public void A_wooden_bridge_is_too_narrow_for_wheels_so_the_hands_do_the_work()
    {
        var town = new SmallTown(ground: (c, _) => c is >= 30 and < 34 ? Ground.River : Ground.Grass);
        var store = town.Building(BuildingType.Store, 20, 28, 1);
        Construction.Found(town.World, Crossings.Plan(town.World, BuildingType.Footbridge, new(26, 34), 1), true);
        town.Run(1);
        var cart = CartOf(town);
        Piles.Drop(town.World, SmallTown.At(44, 34), Good.Stone, 8);
        town.Person(24, 34);
        town.Until(() =>
        {
            Assert.InRange(Cell.Of(town.World.Get<Position>(cart)).C, 0, 27);
            return town.Stored(store, Good.Stone) == 8;
        }, 6_000);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_cart_comes_out_of_a_new_canal_to_the_side_of_its_store(int turn)
    {
        foreach (var isAlong in (bool[])[true, false])
        {
            // The canal goes over the whole land, so the store has only one side.
            var town = new SmallTown();
            var store = town.Building(BuildingType.Store, 28, 28, turn);
            town.Run(1);
            var cart = CartOf(town);
            var wheels = Cell.Of(town.World.Get<Position>(cart));
            var door = town.World.Get<Building>(store).Entrance;
            if (isAlong ? wheels.C == door.C : wheels.R == door.R)
            {
                continue;
            }
            Dig(town, isAlong ? wheels.C : wheels.R, isAlong);
            town.Run(200);
            var left = (town.World.Get<Position>(cart), State(town, cart).Poles);
            Assert.All((Cell[])[Cell.Of(left.Item1), Cell.Of(left.Poles)], cell => Assert.NotEqual(isAlong ? wheels.C : wheels.R, isAlong ? cell.C : cell.R));
            town.Run(50);
            Assert.Equal(left, (town.World.Get<Position>(cart), State(town, cart).Poles));

            // It is still the cart of the store.
            var side = isAlong ? Math.Sign(door.C - wheels.C) : Math.Sign(door.R - wheels.R);
            Piles.Drop(town.World, isAlong ? SmallTown.At(door.C + (side * 25), door.R) : SmallTown.At(door.C, door.R + (side * 25)), Good.Stone, 8);
            town.Person(door.C, door.R);
            town.Until(() => State(town, cart).Leader != 0, 600);
        }
    }

    private static void Dig(SmallTown town, int number, bool isAlong = true)
    {
        for (var i = 0; i < 64; i++)
        {
            var cell = isAlong ? new Cell(number, i) : new Cell(i, number);
            if (town.World.All<Building>().All(item => !item.Component.Covers(cell)))
            {
                town.Building(BuildingType.Canal, cell.C, cell.R);
            }
        }
    }
}
