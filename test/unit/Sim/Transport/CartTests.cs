using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Tests.Living;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Transport;

public sealed partial class CartTests
{
    // A store in the west, and a pile of stone far in the east.
    private static (SmallTown Town, Entity Store, Entity Cart, Entity Pile) Yard(int stone = 8, int far = 50, Func<int, int, Ground>? ground = null)
    {
        var town = new SmallTown(ground: ground);
        var store = town.Building(BuildingType.Store, 6, 28);
        town.Run(1);
        var pile = Piles.Drop(town.World, SmallTown.At(far, 34), Good.Stone, stone);
        return (town, store, CartOf(town), pile);
    }

    private static Entity CartOf(SmallTown town) => Assert.Single(town.World.All<Carrier>()).Entity;

    private static Carrier State(SmallTown town, Entity cart) => town.World.Get<Carrier>(cart);

    private static Errand Bring(Entity store, Entity pile, Entity cart, int stone = 8) =>
        new(ErrandKind.Haul, store.Id, pile.Id, Good.Stone, stone, cart.Id);

    [Fact]
    public void A_ready_store_has_one_cart_beside_its_wall_and_its_door_stays_free()
    {
        var (town, store, cart, _) = Yard();
        town.Run(100);
        var building = town.World.Get<Building>(store);
        var wheels = Cell.Of(town.World.Get<Position>(CartOf(town)));
        Assert.False(building.Covers(wheels));
        Assert.True(Math.Max(Math.Abs(wheels.C - building.Entrance.C), Math.Abs(wheels.R - building.Entrance.R)) > 1);
        Assert.Equal(store.Id, State(town, cart).Home);
    }

    [Fact]
    public void A_people_with_no_carrier_has_no_cart_and_carries_all_by_hand()
    {
        var town = new SmallTown();
        MaizePeople.Settle(town);
        var store = town.Building(BuildingType.Store, 6, 28);
        Piles.Drop(town.World, SmallTown.At(30, 34), Good.Stone, 8);
        town.Person(12, 36);
        town.Until(() => town.Stored(store, Good.Stone) == 8, 6_000);
        Assert.Empty(town.World.All<Carrier>());
    }

    [Fact]
    public void A_person_of_the_store_takes_the_cart_for_a_large_load_that_is_far_away_and_brings_it_home()
    {
        var (town, store, cart, _) = Yard();
        var person = town.Person(12, 36);
        town.Until(() => State(town, cart).Leader == person.Id, 600);
        var heaviest = 0;
        town.Until(() =>
        {
            heaviest = Math.Max(heaviest, State(town, cart).Amount);
            Assert.Equal(8, town.Total(Good.Stone));
            return town.Stored(store, Good.Stone) == 8;
        }, 3_000);
        Assert.Equal(8, heaviest);
        town.Until(() => State(town, cart).Leader == 0, 600);
        town.Run(600);
        var building = town.World.Get<Building>(store);
        Assert.True(Reach.Near(town.World.Get<Position>(cart), building.Middle, 10_000));
        Assert.Equal(0, State(town, cart).Leader);
        Assert.Equal(Hands.Empty, town.World.Get<Hands>(person));
    }

    [Theory]
    [InlineData(false, 70)]
    [InlineData(true, 60)]
    public void One_person_with_a_cart_needs_less_time_and_much_less_on_a_road(bool hasRoad, int most)
    {
        int Time(bool hasCart)
        {
            var town = new SmallTown();
            if (!hasCart)
            {
                MaizePeople.Settle(town);
            }
            var store = town.Building(BuildingType.Store, 6, 28);
            for (var c = 6; hasRoad && c < 56; c++)
            {
                town.Building(BuildingType.Road, c, 35);
            }
            Piles.Drop(town.World, SmallTown.At(55, 35), Good.Wood, 8);
            town.Person(12, 36);
            return town.Until(() => town.Stored(store, Good.Wood) == 8, 9_000);
        }
        var (withCart, withHands) = (Time(true), Time(false));
        Assert.True(withCart * 100 < withHands * most, $"cart {withCart}, hands {withHands}");
    }

    [Theory]
    [InlineData(2, 50)]
    [InlineData(8, 14)]
    public void For_a_small_load_or_a_short_way_the_hands_are_enough(int stone, int far)
    {
        var (town, store, cart, _) = Yard(stone, far);
        town.Person(far, 36);
        town.Until(() =>
        {
            Assert.Equal(0, State(town, cart).Leader);
            return town.Stored(store, Good.Stone) == stone;
        }, 4_000);
    }

    [Fact]
    public void When_the_leader_dies_the_cart_stays_with_its_load_and_somebody_else_brings_it_in()
    {
        var (town, store, cart, _) = Yard();
        var person = town.Person(12, 36);
        town.Until(() => State(town, cart).Amount == 8, 2_000);
        town.Run(100);
        Deaths.Die(town.World, person, DeathCause.OldAge);
        town.Run(1);
        var left = town.World.Get<Position>(cart);
        town.Run(50);
        Assert.Equal((0, 8, left), (State(town, cart).Leader, State(town, cart).Amount, town.World.Get<Position>(cart)));
        var next = town.Person(20, 40);
        town.Until(() => State(town, cart).Leader == next.Id, 1_000);
        town.Until(() => town.Stored(store, Good.Stone) == 8, 2_000);
    }

    [Fact]
    public void An_order_to_go_where_no_wheels_can_go_leaves_the_cart_and_starts_at_once()
    {
        var (town, _, cart, _) = Yard();
        var person = town.Person(12, 36);
        town.Until(() => State(town, cart).Amount == 8, 2_000);
        town.Run(60);
        var tree = SmallTown.At(20, 10);
        town.Tree(20, 10);
        town.Order(new Perform(person.Id, Act.WalkTo(tree)));
        town.Run(2);
        Assert.Equal((0, 8), (State(town, cart).Leader, State(town, cart).Amount));
        Assert.Equal(Deed.Walk, town.World.Get<Doing>(person).Act.Deed);
        town.Until(() => Cell.Of(town.World.Get<Position>(person)) == Cell.Of(tree), 1_500);
    }

    [Fact]
    public void A_tired_leader_does_not_die_for_the_cart_and_nothing_gets_lost()
    {
        var (town, store, cart, _) = Yard();
        var home = town.Building(BuildingType.Hut, 40, 10, 0, (Good.Bread, 20), (Good.Wood, 10));
        town.Building(BuildingType.Well, 34, 14);
        var person = town.Settler(12, 36);
        town.World.Set(person, new Resident(home.Id));
        town.World.Set(person, new Job(store.Id, true, true));
        town.Until(() => State(town, cart).Amount == 8, 2_000);
        town.World.Set(person, town.World.Get<Needs>(person) with { Sleep = 20 });
        town.Until(() => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep, 2_000);
        Assert.Equal(0, State(town, cart).Leader);
        town.Until(() => town.Stored(store, Good.Stone) == 8, 2 * Calendar.TicksPerDay);
        Assert.Equal(8, town.Total(Good.Stone));
    }

    [Fact]
    public void A_full_store_takes_what_it_can_and_the_rest_waits_on_the_cart()
    {
        var (town, store, cart, _) = Yard();
        town.Carrier(store, 12, 36);
        town.Until(() => State(town, cart).Amount == 8, 2_000);
        var limit = Storage.Limit(town.World, store, Good.Stone);
        town.World.Set(store, new Stock(Amounts.Of((Good.Stone, limit - 3))));
        town.Run(3_000);
        Assert.Equal(limit, town.Stored(store, Good.Stone));
        Assert.Equal(limit + 5, town.Total(Good.Stone));
        town.World.Set(store, new Stock(Amounts.Empty));
        town.Until(() => town.Stored(store, Good.Stone) == 5, 3_000);
    }

    [Fact]
    public void Another_order_leaves_the_cart_on_the_road()
    {
        var (town, _, cart, _) = Yard();
        var person = town.Person(12, 36);
        town.Until(() => State(town, cart).Amount == 8, 2_000);
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(40, 10))));
        town.Run(2);
        Assert.Equal((0, 8), (State(town, cart).Leader, State(town, cart).Amount));
        town.Run(20);
        Assert.False(town.World.Get<Position>(person) == State(town, cart).Poles);
    }

    [Fact]
    public void When_the_way_of_the_wheels_is_cut_people_bring_the_load_in_by_hand()
    {
        var (town, store, cart, _) = Yard();
        var person = town.Person(12, 36);
        town.Until(() => State(town, cart).Amount == 8 && town.World.Get<Position>(cart).X < 80_000, 3_000);
        // A row of trees from the north to the south. Feet walk through, and wheels do not.
        for (var r = 0; r < 64; r++)
        {
            town.Tree(24, r);
        }
        town.Until(() => town.Stored(store, Good.Stone) == 8, 9_000);
        Assert.Equal(8, town.Total(Good.Stone));
        Assert.Equal(0, State(town, cart).Amount);
        Assert.NotEqual(cart.Id, person.Id);
    }

    [Fact]
    public void A_cart_never_goes_through_water_trees_or_walls_and_its_wheels_follow_the_poles()
    {
        // A ford in the river, and a road over it would be a bridge: wheels need the long way in the south.
        var (town, store, cart, _) = Yard(ground: (c, r) => c is 30 or 31 && r < 50 ? Ground.River : Ground.Grass);
        for (var r = 26; r < 48; r++)
        {
            town.Tree(20 + (r % 3), r);
        }
        town.Building(BuildingType.Hut, 40, 50);
        var closed = town.World.All<Tree>().Select(item => Cell.Of(town.World.Get<Position>(item.Entity))).ToHashSet();
        town.Person(12, 36);
        var before = town.World.Get<Position>(cart);
        town.Until(() =>
        {
            var (wheels, state) = (town.World.Get<Position>(cart), State(town, cart));
            var cell = Cell.Of(wheels);
            Assert.DoesNotContain(cell, closed);
            Assert.DoesNotContain(Cell.Of(state.Poles), closed);
            Assert.False(cell.C is 30 or 31 && cell.R < 50, $"In the river at {cell}.");
            Assert.False(town.World.All<Building>().Any(item => item.Component.Covers(cell)), $"In a wall at {cell}.");
            Assert.InRange(Apart(wheels, state.Poles), 1_390, 1_410);
            Assert.True(Apart(wheels, before) < 400, "The cart jumped.");
            before = wheels;
            return town.Stored(store, Good.Stone) == 8 && state.Leader == 0;
        }, 6_000);
    }

    [Fact]
    public void A_new_house_pushes_an_empty_cart_out_of_its_place()
    {
        var (town, _, cart, pile) = Yard();
        town.World.Destroy(pile);
        var state = State(town, cart);
        var at = Cell.Of(state.Poles);
        town.Building(BuildingType.Hut, at.C - 1, at.R - 1);
        town.Run(120);
        var hut = town.World.All<Building>()[^1].Component;
        Assert.False(hut.Covers(Cell.Of(State(town, cart).Poles)) || hut.Covers(Cell.Of(town.World.Get<Position>(cart))));
        Assert.InRange(Apart(town.World.Get<Position>(cart), State(town, cart).Poles), 1_390, 1_410);
    }

    [Fact]
    public void The_cart_of_a_store_that_goes_away_belongs_to_the_next_store()
    {
        var (town, store, cart, _) = Yard();
        town.World.Destroy(store);
        town.Run(50);
        Assert.Equal(0, State(town, cart).Leader);
        var next = town.Building(BuildingType.Store, 30, 10);
        town.Run(20);
        Assert.Equal(next.Id, State(town, CartOf(town)).Home);
        town.Building(BuildingType.Store, 44, 10);
        town.Run(20);
        Assert.Equal(2, town.World.All<Carrier>().Count);
    }

    [Fact]
    public void The_player_takes_the_poles_loads_pulls_unloads_and_lets_go()
    {
        var (town, store, cart, pile) = Yard(4, 16);
        var me = town.Puppet(8, 40);
        var poles = State(town, cart).Poles;
        Assert.Equal(Refusal.TooFar, ActionRules.Check(town.World, me, Act.TakePoles(cart)));
        town.Do(me, Act.WalkTo(poles));
        town.Do(me, Act.TakePoles(cart));
        Assert.Equal(me.Id, State(town, cart).Leader);

        // Both hands are on the poles.
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, new Act(Deed.Build, store.Id)));
        town.Do(me, Act.WalkTo(pile));
        town.Do(me, Act.Take(pile, Good.Stone, 1_000));
        Assert.Equal((2, 0), (State(town, cart).Amount, town.World.Get<Hands>(me).Amount));
        town.Do(me, Act.Take(pile, Good.Stone, 1_000));
        Assert.Equal(4, State(town, cart).Amount);
        town.Do(me, Act.StrideTo(new Position(30_000, 72_000)));
        town.Do(me, Act.WalkTo(store));
        town.Do(me, Act.Put(store, Good.Stone, 1_000));
        town.Do(me, Act.Put(store, Good.Stone, 1_000));
        Assert.Equal(4, town.Stored(store, Good.Stone));
        town.Do(me, Act.LetGo());
        Assert.Equal(0, State(town, cart).Leader);
        Assert.Equal(Refusal.HandsEmpty, ActionRules.Check(town.World, me, Act.LetGo()));
    }

    [Fact]
    public void A_person_puts_goods_on_a_cart_by_hand_and_takes_them_off()
    {
        var (town, _, cart, _) = Yard();
        var me = town.Puppet(8, 40);
        town.World.Set(me, new Hands(Good.Wood, 2, Good.None));
        town.Do(me, Act.WalkTo(State(town, cart).Poles));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.TakePoles(cart)));
        town.Do(me, Act.Put(cart, Good.Wood, 2));
        Assert.Equal((Good.Wood, 2), (State(town, cart).Load, State(town, cart).Amount));
        town.World.Set(me, new Hands(Good.Stone, 1, Good.None));
        Assert.Equal(Refusal.NoRoom, ActionRules.Check(town.World, me, Act.Put(cart, Good.Stone, 1)));
        town.World.Set(me, Hands.Empty);
        town.Do(me, Act.Take(cart, Good.Wood, 1));
        Assert.Equal((1, 1), (State(town, cart).Amount, town.World.Get<Hands>(me).Amount));
    }

    [Fact]
    public void The_player_sends_a_person_with_the_cart()
    {
        var (town, store, cart, pile) = Yard(8, 24);
        var person = town.Person(12, 36, age: 25);
        town.World.Set(person, new Stay(town.World.Now + 5_000));
        town.Order(new Send(person.Id, Bring(store, pile, cart)));
        town.Until(() => State(town, cart).Amount == 8, 1_000);
        town.Until(() => town.Stored(store, Good.Stone) == 8, 1_000);
    }

    [Fact]
    public void Two_people_never_plan_with_the_same_cart_and_a_child_takes_none()
    {
        var (town, store, cart, _) = Yard(16);
        town.Person(12, 36, age: 9);
        town.Run(200);
        Assert.Equal(0, State(town, cart).Leader);
        town.Person(12, 36);
        town.Person(13, 36);
        town.Until(() =>
        {
            Assert.True(town.World.All<Errand>().Count(item => item.Component.By == cart.Id) <= 1);
            return town.Stored(store, Good.Stone) == 16;
        }, 4_000);
    }

    [Fact]
    public void A_loaded_game_goes_on_in_the_same_way_with_a_cart_on_the_road()
    {
        var (town, _, cart, _) = Yard(24);
        town.Person(12, 36);
        town.Person(14, 40);
        for (var i = 0; i < 40; i++)
        {
            town.Tree(20 + (i % 20), 10 + (i / 20 * 40));
        }
        town.Building(BuildingType.WoodCamp, 24, 14, 0, (Good.StoneAxe, 3));
        town.Until(() => State(town, cart).Amount > 2, 2_000);
        var copy = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 1_500; i++)
        {
            if (i == 200)
            {
                foreach (var world in (World[])[town.World, copy])
                {
                    Construction.Found(world, new(BuildingType.Hut, 26, 32, 0), true);
                }
            }
            town.World.Tick();
            copy.Tick();
            Assert.True(i % 50 != 0 || town.World.StateHash() == copy.StateHash(), $"Different after {i} ticks.");
        }
    }

    [Fact]
    public void Each_people_has_the_building_where_its_carriers_rest() =>
        Assert.All(Enum.GetValues<Civilization>().Select(PeopleKinds.Of), people =>
            Assert.All(people.Carriers, type => Assert.NotEmpty(people.All(CarrierKinds.Of(type).Rest))));

    private static double Apart(Position a, Position b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));
}
