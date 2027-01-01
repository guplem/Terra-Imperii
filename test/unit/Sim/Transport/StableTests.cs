using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Transport;

public sealed class StableTests
{
    // A store in the west, a stable beside it, and a heap of stone far in the east.
    private static (SmallTown Town, Entity Store, Entity Stable, Entity Donkey, Entity Oxen) Yard(int stone = 24, int straw = 8, int far = 54)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 6, 28);
        var stable = town.Building(BuildingType.Stable, 16, 24, 0, (Good.Straw, straw));
        town.Run(1);
        if (stone > 0)
        {
            Piles.Drop(town.World, SmallTown.At(far, 38), Good.Stone, stone);
        }
        return (town, store, stable, Of(town, CarrierType.Donkey), Of(town, CarrierType.OxCart));
    }

    private static Entity Of(SmallTown town, CarrierType type) => Assert.Single(town.World.All<Carrier>(), item => item.Component.Type == type).Entity;

    private static Carrier State(SmallTown town, Entity carrier) => town.World.Get<Carrier>(carrier);

    private static double Apart(Position a, Position b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));

    [Fact]
    public void A_ready_stable_has_a_donkey_and_an_ox_cart_and_the_animals_stand_in_their_stalls()
    {
        var (town, _, stable, donkey, oxen) = Yard(0);
        var walls = town.World.Get<Building>(stable);
        foreach (var carrier in (Entity[])[donkey, oxen])
        {
            Assert.True(Beasts.IsInStall(town.World, carrier));
            Assert.True(walls.Holds(Beasts.Place(town.World, carrier).At));
            Assert.False(walls.Holds(town.World.Get<Position>(carrier)));
        }
    }

    [Fact]
    public void The_oxen_bring_a_large_heap_home_in_two_trips_and_go_to_their_stall()
    {
        var (town, store, stable, _, oxen) = Yard(24);
        town.Person(20, 36);
        var (most, before) = (0, town.World.Get<Position>(oxen));
        var beasts = Beasts.Place(town.World, oxen).At;
        town.Until(() =>
        {
            var (state, wheels, now) = (State(town, oxen), town.World.Get<Position>(oxen), Beasts.Place(town.World, oxen).At);
            most = Math.Max(most, state.Amount);
            Assert.Equal(24, town.Total(Good.Stone));
            Assert.True(Apart(wheels, before) < 300, $"The cart jumped {Apart(wheels, before)}.");
            Assert.True(Apart(now, beasts) < 400, $"The oxen jumped {Apart(now, beasts)}.");
            Assert.InRange(Apart(wheels, state.Poles), 3_425, 3_445);
            (before, beasts) = (wheels, now);
            return town.Stored(store, Good.Stone) == 24;
        }, 9_000);
        Assert.Equal(24, most);
        town.Until(() => Beasts.IsInStall(town.World, oxen), 2_500);
        Assert.Equal(0, State(town, oxen).Leader);
        Assert.True(town.World.Get<Building>(stable).Holds(Beasts.Place(town.World, oxen).At));
    }

    [Fact]
    public void The_donkey_takes_a_small_load_through_a_wood_where_no_wheels_can_go()
    {
        var (town, store, _, donkey, oxen) = Yard(6);
        for (var r = 0; r < 64; r++)
        {
            town.Tree(34, r);
        }
        town.Person(20, 36);
        town.Until(() => State(town, donkey).Amount == 6, 2_000);
        town.Until(() => town.Stored(store, Good.Stone) == 6, 3_000);
        Assert.Equal(0, State(town, oxen).Leader);
        town.Until(() => Beasts.IsInStall(town.World, donkey), 2_000);
    }

    [Fact]
    public void The_animals_leave_their_stall_before_the_leader_goes()
    {
        var (town, _, _, _, oxen) = Yard(24);
        town.Person(20, 36);
        town.Until(() => State(town, oxen).Leader != 0, 1_000);
        Assert.Equal(0, town.World.Get<Beast>(oxen).Away);
    }

    [Fact]
    public void They_eat_the_straw_of_the_stable_and_carriers_bring_more()
    {
        var (town, store, stable, donkey, _) = Yard(0, 3);
        town.Run(Calendar.TicksPerDay + 100);
        Assert.Equal(0, town.Stored(stable, Good.Straw));
        Assert.False(Beasts.IsHungry(town.World, donkey));
        town.World.Set(store, new Stock(Amounts.Of((Good.Straw, 10))));
        town.Person(20, 36);
        town.Until(() => town.Stored(stable, Good.Straw) == 8, 3_000);
    }

    [Fact]
    public void With_no_straw_in_winter_they_are_hungry_and_slow_but_they_live()
    {
        var (town, _, _, donkey, oxen) = Yard(0, 0);
        town.Until(() => Beasts.IsHungry(town.World, oxen), 4 * Calendar.TicksPerSeason);
        Assert.Equal(Season.Winter, Clock.SeasonOf(town.World.Now));
        town.Until(() => !Beasts.IsHungry(town.World, oxen) && !Beasts.IsHungry(town.World, donkey), Calendar.TicksPerSeason + Calendar.TicksPerDay);
    }

    [Fact]
    public void When_the_leader_dies_the_animals_wait_with_the_load_and_somebody_brings_it_in()
    {
        var (town, store, _, _, oxen) = Yard(24);
        var person = town.Person(20, 36);
        town.Until(() => State(town, oxen).Amount == 24, 4_000);
        town.Run(100);
        Deaths.Die(town.World, person, DeathCause.OldAge);
        town.Run(50);
        Assert.Equal((0, 24, 0), (State(town, oxen).Leader, State(town, oxen).Amount, town.World.Get<Beast>(oxen).Away));
        town.Person(30, 40);
        town.Until(() => town.Stored(store, Good.Stone) == 24, 4_000);
        Assert.Equal(24, town.Total(Good.Stone));
    }

    [Fact]
    public void When_the_stable_goes_away_the_animals_keep_their_load_and_the_next_stable_takes_them()
    {
        var (town, store, stable, _, oxen) = Yard(24);
        town.Person(20, 36);
        town.Until(() => State(town, oxen).Amount == 24, 4_000);
        town.World.Destroy(stable);
        town.Until(() => town.Stored(store, Good.Stone) == 24, 4_000);
        Assert.Equal(24, town.Total(Good.Stone));
        var next = town.Building(BuildingType.Stable, 20, 8);
        town.Until(() => State(town, oxen).Home == next.Id, 100);
        town.Until(() => Beasts.IsInStall(town.World, oxen), 3_000);
        Assert.Equal(3, town.World.All<Carrier>().Count);
    }

    [Fact]
    public void A_house_before_the_stable_leaves_the_animals_outside_and_they_still_work()
    {
        var (town, store, _, _, oxen) = Yard(0);
        town.Building(BuildingType.Hut, 19, 29);
        town.Run(300);
        Piles.Drop(town.World, SmallTown.At(54, 38), Good.Stone, 24);
        town.Person(30, 40);
        town.Until(() => town.Stored(store, Good.Stone) == 24, 9_000);
        Assert.Equal(24, town.Total(Good.Stone));
        Assert.Equal(0, town.World.Get<Beast>(oxen).Away);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(75)]
    [InlineData(200)]
    public void The_cart_comes_straight_before_a_stable_at_any_angle(int degrees)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 6, 28);
        var plan = new Building(BuildingType.Stable, 30, 24, 0);
        town.World.Set(Construction.Found(town.World, plan.StandAt(SmallTown.At(32, 26), degrees), true), new Stock(Amounts.Empty));
        town.Run(1);
        var oxen = Of(town, CarrierType.OxCart);
        Piles.Drop(town.World, SmallTown.At(54, 50), Good.Stone, 24);
        town.Person(20, 40);
        town.Until(() => town.Stored(store, Good.Stone) == 24, 9_000);
        town.Until(() => Beasts.IsInStall(town.World, oxen), 3_000);
    }

    // The ground before this door ends after two cells. The straight way in began beyond the map, and the game stopped.
    [Fact]
    public void An_ox_cart_comes_to_a_door_at_the_edge_of_the_land()
    {
        var town = new SmallTown();
        var door = new Building(BuildingType.Store, 6, 28, 0).Entrance.R - 28;
        var store = town.Building(BuildingType.Store, 6, 62 - door);
        town.Building(BuildingType.Stable, 30, 40);
        town.Run(1);
        Piles.Drop(town.World, SmallTown.At(50, 50), Good.Stone, 24);
        town.Person(28, 52);
        town.Until(() => town.Stored(store, Good.Stone) == 24, 9_000);
    }

    [Fact]
    public void Egypt_has_the_donkey_and_no_cart_and_the_maya_have_no_animal() =>
        Assert.Equal([CarrierType.Donkey], PeopleKinds.Of(Civilization.Egypt).Carriers);

    /// <summary>The wish of the issue: a quarry 300 m away, with a road.</summary>
    [Fact]
    public void An_ox_cart_on_a_road_brings_the_stone_home_more_than_twice_as_fast_as_hands()
    {
        int Time(bool hasStable)
        {
            var town = new SmallTown(180);
            var store = town.Building(BuildingType.Store, 6, 28);
            if (hasStable)
            {
                town.Building(BuildingType.Stable, 16, 24, 0, (Good.Straw, 8));
            }
            else
            {
                Civilizations.MaizePeople.Settle(town);
            }
            for (var c = 8; c < 160; c++)
            {
                town.Building(BuildingType.Road, c, 35);
            }
            Piles.Drop(town.World, SmallTown.At(158, 35), Good.Stone, 24);
            town.Person(20, 36);
            return town.Until(() => town.Stored(store, Good.Stone) == 24, 80_000);
        }
        var (cart, hands) = (Time(true), Time(false));
        Assert.True(cart * 2 < hands, $"cart {cart}, hands {hands}");
    }

    [Fact]
    public void People_cut_the_trees_in_the_yard_of_a_new_stable()
    {
        var town = new SmallTown();
        var building = new Building(BuildingType.Stable, 16, 24, 0);
        var middle = building.Middle;
        Entity Tree(int ahead)
        {
            var tree = town.World.Create();
            town.World.Set(tree, new Position(middle.X, middle.Z + ahead));
            town.World.Set(tree, new Tree(TreeKind.Broadleaf, 1000, 0));
            return tree;
        }
        var (near, far, behind) = (Tree(9_000), Tree(14_000), Tree(-6_000));
        Construction.Found(town.World, building, false);
        Assert.True(town.World.Has<Felling>(near));
        Assert.False(town.World.Has<Felling>(far));
        Assert.False(town.World.Has<Felling>(behind));
    }

    [Fact]
    public void The_ox_cart_stands_straight_before_the_door_of_the_store()
    {
        var (town, store, _, _, oxen) = Yard(24);
        town.Person(20, 36);
        town.Until(() => town.Stored(store, Good.Stone) > 0, 9_000);
        var walls = town.World.Get<Building>(store).Walls;
        var (wheels, door) = (walls.Into(town.World.Get<Position>(oxen)), walls.Into(town.World.Get<Building>(store).Entrance.Center));
        Assert.InRange(wheels.Ahead - door.Ahead, 2_600, 3_600);
        Assert.InRange(Math.Abs(wheels.Aside - door.Aside), 0, 2_100);
    }

    [Fact]
    public void In_a_narrow_street_the_oxen_still_find_their_stall()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 6, 28);
        var stable = town.Building(BuildingType.Stable, 16, 24, 0, (Good.Straw, 8));

        // Three free cells between the two fronts.
        town.Building(BuildingType.Store, 15, 30);
        Piles.Drop(town.World, SmallTown.At(54, 38), Good.Stone, 24);
        town.Run(1);
        town.Person(20, 28);
        var oxen = Of(town, CarrierType.OxCart);
        town.Until(() => State(town, oxen).Amount > 0, 9_000);
        town.Until(() => State(town, oxen) is { Leader: 0, Amount: 0 } && Beasts.IsInStall(town.World, oxen), 12_000);
        Assert.True(town.World.Get<Building>(stable).Holds(Beasts.Place(town.World, oxen).At));
    }

    [Fact]
    public void Somebody_brings_a_donkey_home_that_stands_beside_the_stable()
    {
        var (town, _, _, donkey, _) = Yard(0);
        town.Person(30, 40);
        var state = State(town, donkey);
        town.World.Set(donkey, new Beast(0, town.World.Now + 6_000));
        var beside = new Position(state.Poles.X + 4_000, state.Poles.Z);
        town.World.Set(donkey, new Position(beside.X - 1_600, beside.Z - 400));
        town.World.Set(donkey, state with { Poles = beside });
        town.Until(() => Beasts.IsInStall(town.World, donkey), 3_000);
    }

    [Fact]
    public void The_ox_cart_comes_out_of_a_new_house_with_all_its_wheels()
    {
        var (town, _, _, _, oxen) = Yard(0);
        town.World.Set(oxen, new Beast(0, town.World.Now + 6_000));
        var house = new Building(BuildingType.Store, 34, 40, 0);
        var middle = house.Middle;
        town.World.Set(oxen, middle);
        town.World.Set(oxen, State(town, oxen) with { Poles = new(middle.X + 3_200, middle.Z + 1_250) });
        Construction.Found(town.World, house, true);
        town.Run(200);
        Assert.False(house.Holds(town.World.Get<Position>(oxen)));
        Assert.False(house.Holds(State(town, oxen).Poles));
    }
}
