using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Swimming;

// People with empty hands swim over deep water when the way around is long.
public sealed class SwimTests
{
    private const int Ford = 150;

    // A river from north to south, 5 cells wide, with one ford far in the south.
    private static SmallTown WithRiver(bool hasFord = true) =>
        new(180, (c, r) => c is >= 30 and <= 33 && !(hasFord && r is >= Ford and <= Ford + 4) ? Ground.River : Ground.Grass);

    private static Cell CellOf(SmallTown town, Entity person) => Cell.Of(town.World.Get<Position>(person));

    private static bool IsIn(SmallTown town, Entity person) => SwimRules.IsInDeepWater(town.World, town.World.Get<Position>(person));

    // The player sends the person over the river. The answer says if the person swam.
    private static bool Crosses(SmallTown town, Entity person, int row, int most = 6_000)
    {
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(44, row))));
        var swam = false;
        town.Until(
            () =>
            {
                swam |= IsIn(town, person);
                return CellOf(town, person) == new Cell(44, row);
            },
            most);
        return swam;
    }

    [Fact]
    public void A_person_with_empty_hands_swims_when_the_ford_is_far()
    {
        var town = WithRiver();
        Assert.True(Crosses(town, town.Person(20, 30), 30));
    }

    [Fact]
    public void The_same_person_takes_the_ford_when_it_is_near()
    {
        var town = WithRiver();
        Assert.False(Crosses(town, town.Person(20, Ford - 20), Ford - 20));
    }

    [Theory]
    [InlineData(Good.Wood, Good.None)]
    [InlineData(Good.None, Good.Shield)]
    public void A_load_or_a_shield_goes_over_the_ford(Good load, Good tool)
    {
        var town = WithRiver();
        var person = town.Person(20, 60);
        town.World.Set(person, new Hands(load, load == Good.None ? 0 : 2, tool));
        Assert.False(Crosses(town, person, 60));
    }

    [Fact]
    public void A_tool_or_a_weapon_goes_on_the_belt()
    {
        var town = WithRiver();
        var person = town.Person(20, 30);
        town.World.Set(person, new Hands(Good.Sword, 1, Good.StoneAxe));
        Assert.True(Crosses(town, person, 30));
    }

    [Fact]
    public void A_small_child_does_not_swim()
    {
        var town = WithRiver();
        Assert.False(Crosses(town, town.Person(20, 60, age: 6), 60, 12_000));
    }

    [Fact]
    public void In_winter_the_way_around_must_be_much_longer()
    {
        // The way around is about 700 metres.
        var town = new SmallTown(200, (c, r) => c is >= 30 and <= 33 && r is < 178 or > 182 ? Ground.River : Ground.Grass);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + 100);
        Assert.False(Crosses(town, town.Settler(20, 90), 90));
    }

    [Fact]
    public void A_swim_is_much_slower_than_a_walk_and_never_jumps()
    {
        var town = WithRiver();
        var (person, walker) = (town.Person(20, 30), town.Person(8, 40));
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(44, 30))));
        town.Order(new Perform(walker.Id, Act.WalkTo(SmallTown.At(8, 100))));
        town.Until(() => IsIn(town, person), 1_000);
        town.Run(5);
        var (from, start) = (town.World.Get<Position>(person), town.World.Get<Position>(walker));
        town.Run(10);
        var (to, end) = (town.World.Get<Position>(person), town.World.Get<Position>(walker));
        Assert.InRange(to.X - from.X, 1, (end.Z - start.Z) / 2);
    }

    [Fact]
    public void An_old_and_a_hurt_person_swim_slower()
    {
        int Ticks(int age, int health)
        {
            var town = WithRiver();
            var person = town.Settler(28, 30, age, Needs.Fresh with { Health = health });
            town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(36, 30))));
            return town.Until(() => CellOf(town, person).C == 36, 2_000);
        }
        var healthy = Ticks(25, Needs.Full);
        Assert.True(Ticks(70, Needs.Full) > healthy);
        Assert.True(Ticks(25, 300) > healthy);
    }

    [Fact]
    public void A_person_who_must_turn_in_the_water_goes_on_from_there()
    {
        var town = WithRiver();
        var person = town.Person(20, 30);
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(44, 30))));
        town.Until(() => CellOf(town, person).C == 31, 1_000);
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(20, 36))));
        var last = town.World.Get<Position>(person);
        town.Until(
            () =>
            {
                var at = town.World.Get<Position>(person);
                Assert.True(Reach.Near(at, last, 500));
                last = at;
                return Cell.Of(at) == new Cell(20, 36);
            },
            1_000);
    }

    [Fact]
    public void Nobody_stays_in_the_water_with_nothing_to_do()
    {
        var town = WithRiver();
        var person = town.Puppet(29, 30);
        town.Order(new Perform(person.Id, Act.StrideTo(SmallTown.At(31, 30))));
        town.Until(() => CellOf(town, person).C == 31, 400);
        town.Order(new ReleaseControl(person.Id));
        town.Until(() => !IsIn(town, person), 400);
    }

    [Fact]
    public void Work_in_deep_water_is_not_possible()
    {
        var town = WithRiver();
        var person = town.Puppet(29, 30);
        town.Do(person, Act.StrideTo(SmallTown.At(31, 30)));
        Assert.Equal(Refusal.InDeepWater, ActionRules.Check(town.World, person, new(Deed.Sleep)));
        Assert.Equal(Refusal.None, ActionRules.Check(town.World, person, Act.Wait(5)));
    }

    [Fact]
    public void A_body_under_direct_control_swims_and_stops_at_the_water_with_a_load()
    {
        var town = WithRiver();
        var person = town.Puppet(27, 30);
        town.Do(person, Act.StrideTo(SmallTown.At(36, 30)));
        Assert.Equal(36, CellOf(town, person).C);

        var carrier = town.Puppet(27, 34);
        town.World.Set(carrier, new Hands(Good.Wood, 1, Good.None));
        town.Do(carrier, Act.StrideTo(SmallTown.At(36, 34)));
        Assert.True(CellOf(town, carrier).C < 30);
        Assert.False(IsIn(town, carrier));
    }

    [Fact]
    public void Nobody_swims_far_out_into_the_sea()
    {
        var town = new SmallTown(120, (c, _) => c >= 30 ? Ground.Sea : Ground.Grass);
        var person = town.Puppet(27, 30);
        town.Do(person, Act.StrideTo(SmallTown.At(100, 30)), 4_000);
        Assert.InRange(CellOf(town, person).C, 34, 46);
    }

    [Fact]
    public void An_errand_over_the_water_always_has_a_way_back_for_the_load()
    {
        var town = WithRiver();
        var store = town.Building(BuildingType.Store, 18, 30);
        var pile = Piles.Drop(town.World, SmallTown.At(44, 40), Good.Stone, 1);
        var person = town.Person(24, 36);
        town.Order(new Send(person.Id, new Errand(ErrandKind.Haul, store.Id, pile.Id, Good.Stone, 1)));
        var swam = false;
        town.Until(
            () =>
            {
                var isIn = IsIn(town, person);
                swam |= isIn;
                Assert.False(isIn && town.World.Get<Hands>(person).Load != Good.None);
                return town.Stored(store, Good.Stone) == 1;
            },
            12_000);
        Assert.True(swam);
    }

    [Fact]
    public void Nobody_begins_an_errand_whose_load_has_no_way_back()
    {
        var town = WithRiver(hasFord: false);
        town.Building(BuildingType.Store, 18, 30);
        Piles.Drop(town.World, SmallTown.At(44, 30), Good.Stone, 1);
        var person = town.Person(24, 36);
        town.Run(1_500);
        Assert.True(CellOf(town, person).C < 30);
    }

    [Fact]
    public void Somebody_on_the_other_bank_with_no_way_on_foot_puts_the_load_down_and_swims_home()
    {
        var town = WithRiver(hasFord: false);
        var home = town.Building(BuildingType.Hut, 18, 30);
        var person = town.Settler(44, 30);
        town.World.Set(person, new Resident(home.Id));
        town.World.Set(person, new Hands(Good.Wood, 1, Good.None));
        town.Until(() => CellOf(town, person).C < 30, 3_000);
    }

    [Fact]
    public void A_loaded_game_goes_on_in_the_same_way_in_the_middle_of_a_swim()
    {
        var town = WithRiver();
        var person = town.Person(20, 30);
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(44, 30))));
        town.Until(() => IsIn(town, person), 1_000);
        var loaded = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 400; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
    }

    [Theory]
    [InlineData(1_000, true)]
    [InlineData(600, false)]
    public void In_winter_only_a_warm_person_chooses_the_water(int warmth, bool swims)
    {
        // The way around is about 700 metres.
        var town = new SmallTown(200, (c, r) => c is >= 30 and <= 33 && r is < 178 or > 182 ? Ground.River : Ground.Grass);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + 100);
        var person = town.Settler(24, 6, needs: Needs.Fresh with { Warmth = warmth });
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(40, 6))));
        var swam = false;
        for (var i = 0; i < 400; i++)
        {
            town.Run(1);
            swam |= IsIn(town, person);
        }
        Assert.Equal(swims, swam);
    }
}
