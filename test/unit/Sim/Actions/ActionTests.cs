using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Actions;

// A body under direct control: only the small actions, with no plan.
public sealed class ActionTests
{
    // At normal speed.
    private const int Hour = 3_600 * World.TicksPerSecond;

    [Fact]
    public void A_player_can_chop_a_tree_carry_the_log_and_store_it_by_hand()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.Tool, 1));
        var store = town.Building(BuildingType.Store, 30, 30);
        var tree = town.Tree(26, 20);
        var me = town.Puppet(24, 24);
        town.Do(me, Act.WalkTo(camp));
        town.Do(me, Act.Take(camp, Good.Tool, 1));
        town.Do(me, Act.WalkTo(tree));
        town.Do(me, Act.Work(Deed.Chop, tree));
        town.Run(Falling.Ticks);
        var pile = town.World.All<Pile>().Single().Entity;
        town.Do(me, Act.WalkTo(pile));
        // A log needs both hands, so the axe goes into the belt.
        town.Do(me, Act.Take(pile, Good.Wood, 1));
        Assert.True(town.World.Get<Hands>(me).HasToolInBelt);
        town.Do(me, Act.WalkTo(store));
        town.Do(me, Act.Put(store, Good.Wood, 1));
        Assert.Equal(1, town.Stored(store, Good.Wood));
        Assert.Equal((Good.None, true, false), (town.World.Get<Hands>(me).Load, town.World.Get<Hands>(me).HasTool, town.World.Get<Hands>(me).HasToolInBelt));
        Assert.True(town.World.Get<Skills>(me).Level(Skill.Woodcutting) > 0);
    }

    [Fact]
    public void Full_hands_cannot_take_a_second_load()
    {
        var town = new SmallTown();
        var me = town.Puppet(20, 20);
        var wood = Piles.Drop(town.World, SmallTown.At(20, 20), Good.Wood, 3);
        var bread = Piles.Drop(town.World, SmallTown.At(20, 20), Good.Bread, 3);
        town.Do(me, Act.Take(wood, Good.Wood, 2));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.Take(bread, Good.Bread, 1)));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.Take(wood, Good.Wood, 1)));
        Assert.Equal(2, town.World.Get<Hands>(me).Amount);
    }

    [Fact]
    public void A_normal_person_carries_two_logs_or_stones_a_weak_one_carries_one_and_a_load_slows_the_walk()
    {
        var town = new SmallTown();
        var strong = town.Puppet(20, 20);
        var weak = town.Puppet(20, 20, strength: 20);
        var stone = Piles.Drop(town.World, SmallTown.At(20, 20), Good.Stone, 3);
        town.Do(weak, Act.Take(stone, Good.Stone, 9));
        Assert.Equal(1, town.World.Get<Hands>(weak).Amount);
        var wood = Piles.Drop(town.World, SmallTown.At(20, 20), Good.Wood, 3);
        int WalkTime(int column)
        {
            Assert.Equal(Refusal.None, ActionRules.Start(town.World, strong, Act.WalkTo(SmallTown.At(column, 20))));
            return town.Until(() => !town.World.Has<Doing>(strong), 2_000);
        }
        var free = WalkTime(40);
        WalkTime(20);
        town.Do(strong, Act.Take(wood, Good.Wood, 9));
        Assert.Equal(2, town.World.Get<Hands>(strong).Amount);
        Assert.InRange(WalkTime(40), free * 13 / 10, free * 2);
    }

    [Fact]
    public void An_action_needs_the_person_to_be_there()
    {
        var town = new SmallTown();
        var me = town.Puppet(20, 20);
        var tree = town.Tree(30, 30);
        var store = town.Building(BuildingType.Store, 40, 40, 0, (Good.Bread, 5));
        Assert.Equal(Refusal.TooFar, ActionRules.Check(town.World, me, Act.Work(Deed.Chop, tree)));
        Assert.Equal(Refusal.TooFar, ActionRules.Check(town.World, me, Act.Take(store, Good.Bread, 1)));
        Assert.Equal(Refusal.HandsEmpty, ActionRules.Check(town.World, me, Act.Drop(Good.Bread, 1)));
        Assert.Equal(Refusal.OutsideTheMap, ActionRules.Check(town.World, me, Act.WalkTo(new Position(-5, 0))));
        town.Do(me, Act.WalkTo(store));
        Assert.Equal(Refusal.NothingThere, ActionRules.Check(town.World, me, Act.Take(store, Good.Wood, 1)));
        Assert.Equal(Refusal.WrongPlace, ActionRules.Check(town.World, me, Act.Work(Deed.Dig, store)));
    }

    [Fact]
    public void A_workshop_does_not_work_without_its_goods()
    {
        var town = new SmallTown();
        var bakery = town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Flour, 1));
        var me = town.Puppet(21, 23);
        town.Do(me, Act.WalkTo(bakery));
        Assert.Equal(Refusal.WrongPlace, ActionRules.Check(town.World, me, Act.Work(Deed.Bake, bakery)));
        town.Do(me, Act.Enter(bakery));
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, me, Act.Work(Deed.Bake, bakery)));
        town.World.Set(bakery, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1))));
        town.Do(me, Act.Work(Deed.Bake, bakery));
        Assert.Equal(Amounts.Of((Good.Bread, 6)), town.World.Get<Stock>(bakery).Held);
    }

    [Fact]
    public void Practice_makes_a_worker_faster_and_bare_hands_make_the_work_slow()
    {
        var town = new SmallTown();
        int ChopTime(Entity person, int row)
        {
            var tree = town.Tree(30, row);
            town.World.Set(person, SmallTown.At(30, row));
            ActionRules.Start(town.World, person, Act.Work(Deed.Chop, tree));
            return town.Until(() => !town.World.Has<Tree>(tree), 2_000);
        }
        var me = town.Puppet(30, 30);
        var bare = ChopTime(me, 20);
        town.World.Set(me, new Hands(Good.None, 0, Good.Tool));
        var normal = ChopTime(me, 21);
        town.World.Set(me, Skills.None.After(Skill.Woodcutting, 60_000));
        var master = ChopTime(me, 22);
        Assert.True(bare > normal * 2 && normal > master * 3 / 2, $"{bare}, {normal}, {master}");
    }

    [Fact]
    public void A_body_has_its_best_years_in_the_middle_of_life()
    {
        Citizen Aged(int age) => new(Sex.Male, Body.BornFor(age, 0), 50, 50, 50);
        Assert.False(Body.IsAdult(Aged(13), 0));
        Assert.True(Body.IsAdult(Aged(14), 0));
        Assert.True(Body.MostWeight(Aged(6), 0) < Body.MostWeight(Aged(70), 0));
        Assert.True(Body.MostWeight(Aged(70), 0) < Body.MostWeight(Aged(30), 0));
        Assert.True(Body.Pace(Aged(70), Hands.Empty, 0) < Body.Pace(Aged(30), Hands.Empty, 0));
    }

    [Fact]
    public void A_child_grows_three_times_faster_than_the_calendar_and_an_adult_does_not()
    {
        var (child, adult) = (new Citizen(Sex.Male, 0, 50, 50, 50), Body.Adulthood);
        Assert.InRange(adult, 3 * Hour, 13 * Hour / 4);
        Assert.Equal((6, 13, 14), (Body.Age(child, 2 * Calendar.TicksPerYear), Body.Age(child, adult - 1), Body.Age(child, adult)));
        Assert.Equal((14, 15), (Body.Age(child, adult + Calendar.TicksPerYear - 1), Body.Age(child, adult + Calendar.TicksPerYear)));
        Assert.All((int[])[0, 7, 13, 14, 60], age => Assert.Equal(age, Body.Age(child with { Born = Body.BornFor(age, 500) }, 500)));
    }

    [Fact]
    public void Goods_dropped_inside_a_building_lie_at_its_entrance_where_carriers_reach_them()
    {
        var town = new SmallTown();
        var hut = town.Building(BuildingType.Hut, 30, 30);
        var me = town.Puppet(31, 33);
        town.World.Set(me, new Hands(Good.Bread, 3, Good.None));
        town.Do(me, Act.Enter(hut));
        town.Do(me, Act.Drop(Good.Bread, 3));
        var pile = town.World.All<Pile>().Single().Entity;
        Assert.Equal(town.World.Get<Building>(hut).Entrance, Cell.Of(town.World.Get<Position>(pile)));
    }

    [Fact]
    public void A_tree_on_ground_that_is_too_steep_is_cut_from_the_cell_beside_it_and_its_logs_roll_there()
    {
        // The cell 30,30 is a hole with steep sides, so nobody can stand in it.
        var town = new SmallTown(height: (c, r) => c == 30 && r == 30 ? 1_000 : 5_000);
        var store = town.Building(BuildingType.Store, 20, 20);
        var tree = town.Tree(30, 30);
        var person = town.Person(24, 28);
        town.Order(new Terra.Sim.Orders.Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Until(() => town.Stored(store, Good.Wood) == 4, 6_000);
    }

    [Fact]
    public void Nobody_works_with_a_load_in_the_hands()
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        var well = town.Building(BuildingType.Well, 21, 19, 1);
        var site = town.Site(BuildingType.Road, 20, 20);
        town.World.Set(site, new Stock(Amounts.Of((Good.Stone, 1))));
        var me = town.Puppet(20, 20);
        town.World.Set(me, new Hands(Good.Bread, 1, Good.None));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.Work(Deed.Chop, tree)));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.Work(Deed.Build, site)));
        town.Do(me, Act.Enter(well));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(town.World, me, Act.Work(Deed.DrawWater, well)));
    }
}
