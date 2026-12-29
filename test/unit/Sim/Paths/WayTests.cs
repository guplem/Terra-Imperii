using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Paths;

public sealed class WayTests
{
    // A river with one ford at row 50.
    private static SmallTown WithRiver() =>
        new(ground: (c, r) => c is >= 30 and <= 33 && r is < 50 or > 54 && c is >= 30 and <= 33 ? Ground.River : Ground.Grass);

    private static List<Cell> Route(SmallTown town, Cell from, Cell to)
    {
        var ways = new Ways();
        List<Cell> route = [from];
        while (route[^1] != to && route.Count < 500)
        {
            route.Add(ways.Next(town.World, route[^1], to));
        }
        return route;
    }

    [Fact]
    public void A_new_building_in_the_way_changes_the_path_and_nobody_walks_through_it()
    {
        var town = new SmallTown();
        var walker = town.Puppet(20, 30);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(44, 30)));
        town.Run(40);
        var wall = town.Building(BuildingType.Store, 30, 29);
        var other = town.Building(BuildingType.Store, 30, 32, 2);
        town.Until(
            () =>
            {
                var cell = Cell.Of(town.World.Get<Position>(walker));
                Assert.False(town.World.Get<Building>(wall).Covers(cell) || town.World.Get<Building>(other).Covers(cell));
                return !town.World.Has<Doing>(walker);
            },
            2_000);
        Assert.Equal(SmallTown.At(44, 30), town.World.Get<Position>(walker));
    }

    // The old way still leads through the wall. Without a memory, the walker turns back to it for 20 seconds.
    [Fact]
    public void A_walker_goes_around_a_new_wall_at_once_also_in_a_loaded_game()
    {
        var town = new SmallTown();
        var walker = town.Puppet(20, 30);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(44, 30)));
        town.Run(1);
        for (var r = 22; r < 40; r += 6)
        {
            town.Building(BuildingType.Store, 24, r);
        }
        town.Run(60);
        Assert.True(town.World.Has<Detour>(walker));
        var loaded = town.World.Copy(GameRules.Systems());
        var time = town.Until(() => !town.World.Has<Doing>(walker), 500);
        for (var i = 0; i < time; i++)
        {
            loaded.Tick();
        }
        Assert.InRange(time, 200, 270);
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
    }

    // The order is the first thing of the first tick. The new wall must be news for the empty cache of a loaded game too.
    [Fact]
    public void An_order_that_waits_in_a_save_gives_the_same_walk()
    {
        var town = new SmallTown();
        var walker = town.Puppet(20, 30);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(44, 30)));
        town.Run(20);
        for (var r = 22; r < 40; r += 6)
        {
            town.Order(new PlaceBuilding(BuildingType.TrainingGround, 30, r, 0));
        }
        var loaded = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 400; i++)
        {
            town.World.Tick();
            loaded.Tick();
            Assert.Equal(town.World.StateHash(), loaded.StateHash());
        }
        Assert.NotEmpty(loaded.All<Site>());
    }

    // The usual ways hear of a change later, but a place that nobody could reach has no usual way.
    // In this row, the beat of each goal comes after the walk.
    [Theory]
    [InlineData(50)] // Behind the store
    [InlineData(31)] // Where the store was
    [InlineData(29)] // Its first cell
    public void A_way_that_opens_is_open_at_once(int column)
    {
        var town = new SmallTown(ground: (c, r) => c is >= 30 and <= 33 && r is < 28 or > 34 && c is >= 30 and <= 33 ? Ground.River : Ground.Grass);
        var gate = town.Building(BuildingType.Store, 29, 28);
        var walker = town.Puppet(20, 32);
        var ways = new Ways();
        Assert.False(ways.CanReach(town.World, new(20, 32), new(column, 32)));
        town.Run(1);
        town.World.Destroy(gate);
        Assert.InRange(ways.Distance(town.World, new(20, 32), new(column, 32)), 10, 400);
        town.Do(walker, Act.WalkTo(SmallTown.At(column, 32)), (column - 20) * 10);
        Assert.Equal(new Cell(column, 32), Cell.Of(town.World.Get<Position>(walker)));
        town.Run(210);
        Assert.Empty(town.World.All<WayNews>());
    }

    // A store in one corner says nothing to the people in the other one.
    [Fact]
    public void A_new_wall_costs_nothing_for_the_walkers_who_do_not_meet_it()
    {
        var town = new SmallTown();
        for (var i = 0; i < 300; i++)
        {
            var walker = town.Puppet(4 + (i % 50), 24 + (i / 50));
            ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(4 + (i % 50), 50 + (i / 50))));
        }
        town.Run(2);
        long Memory()
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            town.Run(1);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        var calm = Memory();
        town.Building(BuildingType.Store, 30, 36);
        Assert.InRange(Memory() - calm, 0, 400_000);
    }

    // A river from north to south, with a ford far in the south. The straight line is short and the way is long.
    private static SmallTown Wide() => new(200, (c, r) => c is >= 98 and <= 101 && r is < 180 or > 186 && c is >= 98 and <= 101 ? Ground.River : Ground.Grass);

    [Fact]
    public void A_walk_across_the_map_needs_little_work_in_each_tick()
    {
        var town = Wide();
        var walker = town.Puppet(20, 20);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(180, 20)));
        town.Run(1);
        var most = 0L;
        var time = town.Until(
            () =>
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                town.World.Tick();
                most = Math.Max(most, GC.GetAllocatedBytesForCurrentThread() - before);
                return !town.World.Has<Doing>(walker);
            },
            6_000);
        Assert.Equal(new Cell(180, 20), Cell.Of(town.World.Get<Position>(walker)));
        // 360 cells or more, and each one takes about 9 ticks. Until counts each second one.
        Assert.InRange(time, 1_200, 2_100);
        Assert.InRange(most, 0, 120_000);
    }

    [Fact]
    public void A_long_walk_is_the_same_in_a_loaded_game_and_meets_a_new_wall()
    {
        var town = Wide();
        var walker = town.Puppet(20, 20);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(180, 20)));
        town.Run(300);
        for (var r = 60; r < 170; r += 3)
        {
            town.Building(BuildingType.Store, 80, r);
        }
        town.Run(5);
        var loaded = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 30; i++)
        {
            town.Run(100);
            for (var k = 0; k < 100; k++)
            {
                loaded.Tick();
            }
            Assert.Equal(town.World.StateHash(), loaded.StateHash());
        }
        town.Until(() => !town.World.Has<Doing>(walker), 3_000);
        Assert.Equal(new Cell(180, 20), Cell.Of(town.World.Get<Position>(walker)));
    }

    [Fact]
    public void The_cost_of_a_long_way_is_about_right_and_does_not_depend_on_the_questions_before()
    {
        var town = Wide();
        var ways = new Ways();
        var (from, goal) = (new Cell(20, 20), new Cell(180, 20));
        var first = ways.Distance(town.World, from, goal);
        // 160 cells down and up again, and 80 cells to each side.
        Assert.InRange(first, 3_600, 4_600);
        ways.Next(town.World, from, goal);
        Assert.Equal(first, ways.Distance(town.World, from, goal));
    }

    // The old map of the walker knows no way to the goal. To look for it on the whole land took 37 ms.
    [Fact]
    public void A_goal_that_was_closed_a_moment_ago_costs_no_search_over_the_whole_land()
    {
        // A closed yard with one gap, and a store in the gap.
        var town = new SmallTown(300, (c, r) =>
            Math.Max(Math.Abs(c - 150), Math.Abs(r - 150)) is >= 10 and <= 12 && !(c is >= 148 and <= 151 && r < 150) ? Ground.River : Ground.Grass);
        var gate = town.Building(BuildingType.Store, 148, 138);
        var walker = town.Puppet(150, 146);
        // The first walk of a game reads the whole map one time.
        town.Do(walker, Act.WalkTo(SmallTown.At(150, 145)), 40);
        town.World.Destroy(gate);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(150, 130)));
        var before = GC.GetAllocatedBytesForCurrentThread();
        town.Run(1);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 500_000); // With no limit, it is 900,000.
        town.Until(() => !town.World.Has<Doing>(walker), 1_000);
        Assert.Equal(new Cell(150, 130), Cell.Of(town.World.Get<Position>(walker)));
    }

    [Fact]
    public void A_long_walk_follows_a_road()
    {
        var town = new SmallTown(200);
        for (var c = 10; c <= 190; c++)
        {
            town.Building(BuildingType.Road, c, 30);
        }
        var walker = town.Puppet(12, 22);
        ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(188, 22)));
        var onRoad = 0;
        for (var i = 0; i < 1_500 && town.World.Has<Doing>(walker); i++)
        {
            town.Run(1);
            onRoad += Cell.Of(town.World.Get<Position>(walker)).R == 30 ? 1 : 0;
        }
        Assert.False(town.World.Has<Doing>(walker));
        Assert.True(onRoad > 700, $"{onRoad} ticks on the road");
    }

    [Fact]
    public void A_path_goes_over_the_ford_and_not_through_deep_water()
    {
        var town = WithRiver();
        var route = Route(town, new(20, 20), new(44, 20));
        Assert.Equal(new Cell(44, 20), route[^1]);
        Assert.Contains(route, cell => cell.C == 31 && cell.R is >= 50 and < 54);
        Assert.All(route, cell => Assert.NotEqual(0, new Ways().Cost(town.World, cell)));
    }

    [Fact]
    public void A_road_draws_the_path_and_makes_the_walk_faster()
    {
        var town = new SmallTown();
        var ways = new Ways();
        var before = ways.Distance(town.World, new(10, 30), new(50, 30));
        for (var c = 10; c <= 50; c++)
        {
            town.Building(BuildingType.Road, c, 32);
        }
        Assert.True(new Ways().Distance(town.World, new(10, 30), new(50, 30)) < before * 8 / 10);
        Assert.Contains(Route(town, new(10, 30), new(50, 30)), cell => cell == new Cell(30, 32));
    }

    [Fact]
    public void A_walk_up_a_slope_takes_longer_than_a_flat_one()
    {
        var town = new SmallTown(height: (c, _) => 5_000 + (Math.Max(0, c - 30) * 800));
        var walker = town.Puppet(10, 30);
        int WalkTime(int column)
        {
            ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(column, 30)));
            return town.Until(() => !town.World.Has<Doing>(walker), 2_000);
        }
        var flat = WalkTime(29);
        WalkTime(31);
        Assert.InRange(WalkTime(50), flat * 12 / 10, flat * 2);
    }

    // A cache that is too small for a crowd made a tick 50 times slower. A clock can fail by chance. Memory cannot.
    [Fact]
    public void A_crowd_with_many_goals_does_not_look_for_its_ways_again_in_each_tick()
    {
        var town = new SmallTown();
        for (var i = 0; i < 600; i++)
        {
            var walker = town.Puppet(4 + (i % 50), 10 + (i / 50));
            ActionRules.Start(town.World, walker, Act.WalkTo(SmallTown.At(4 + (i % 50), 16 + (i / 50))));
        }
        town.Run(2);
        var before = GC.GetAllocatedBytesForCurrentThread();
        town.Run(10);
        Assert.InRange((GC.GetAllocatedBytesForCurrentThread() - before) / 10, 0, 500_000);
    }

    [Fact]
    public void A_place_with_no_way_ends_the_walk_and_not_the_game()
    {
        var town = new SmallTown(ground: (c, _) => c is >= 30 and <= 33 ? Ground.River : Ground.Grass);
        var walker = town.Puppet(20, 20);
        town.World.Set(walker, new Hands(Good.Wood, 1, Good.None));
        Assert.False(new Ways().CanReach(town.World, new(20, 20), new(44, 20)));
        town.Do(walker, Act.WalkTo(SmallTown.At(44, 20)), 5);
        Assert.Equal(new Cell(20, 20), Cell.Of(town.World.Get<Position>(walker)));
    }

    [Fact]
    public void The_answer_does_not_depend_on_the_questions_before()
    {
        var town = WithRiver();
        town.Building(BuildingType.Store, 24, 36);
        var goal = new Cell(44, 44);
        var old = new Ways();
        var steps = new Dictionary<Cell, Cell>();
        for (var r = 40; r >= 4; r -= 3)
        {
            for (var c = 40; c >= 4; c -= 3)
            {
                steps[new(c, r)] = old.Next(town.World, new(c, r), goal);
            }
        }
        foreach (var (cell, next) in steps)
        {
            Assert.Equal(next, new Ways().Next(town.World, cell, goal));
        }
    }

    [Fact]
    public void A_repaired_answer_is_the_same_as_a_new_one_after_each_change_of_the_town()
    {
        var town = WithRiver();
        var old = new Ways();
        var random = new SimRandom(4);
        var goals = Enumerable.Range(0, 6).Select(i => new Cell(4 + (i * 11), 4 + (i * 17 % 56))).Where(goal => goal.C is < 28 or > 35).ToArray();
        List<Entity> built = [];
        town.Run(1);
        old.Cost(town.World, goals[0]);
        for (var round = 0; round < 30; round++)
        {
            if (round % 3 == 2)
            {
                town.World.Destroy(built[random.Next(built.Count)]);
            }
            else
            {
                var type = round % 2 == 0 ? BuildingType.Store : BuildingType.Road;
                var (c, r) = (random.Next(58), random.Next(58));
                if (Placement.Check(town.World, new(type, c, r, 0), Ownership.FirstCity) == Refusal.None)
                {
                    built.Add(town.Building(type, c, r));
                }
            }
            // It hears of the change in the same tick as the game.
            old.Cost(town.World, goals[0]);
            town.Run(90);
            var fresh = new Ways();
            foreach (var goal in goals)
            {
                for (var i = 0; i < 5; i++)
                {
                    var from = new Cell(random.Next(64), random.Next(64));
                    Assert.Equal(fresh.Distance(town.World, from, goal), old.Distance(town.World, from, goal));
                    if (fresh.CanReach(town.World, from, goal))
                    {
                        Assert.Equal(fresh.Next(town.World, from, goal), old.Next(town.World, from, goal));
                    }
                }
            }
        }
    }
}
