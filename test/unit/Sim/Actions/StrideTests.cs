using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Actions;

// The steps of a body that the player leads by hand.
public sealed class StrideTests
{
    private static Position Place(SmallTown town, Entity person) => town.World.Get<Position>(person)!;

    private static void Go(SmallTown town, Entity person, Position to, int ticks = 300)
    {
        town.Order(new Perform(person.Id, Act.StrideTo(to)));
        town.Run(ticks);
    }

    [Fact]
    public void It_goes_straight_to_the_exact_place()
    {
        var town = new SmallTown();
        var me = town.Puppet(20, 20);
        var from = Place(town, me);
        var to = new Position(from.X + 1_237, from.Z + 611);
        town.Order(new Perform(me.Id, Act.StrideTo(to)));
        town.Run(1);
        var first = Place(town, me);
        Assert.InRange(first.X - from.X, 1, 400);
        Assert.InRange(first.Z - from.Z, 1, 200);
        town.Run(20);
        Assert.Equal(to, Place(town, me));
        Assert.False(town.World.Has<Doing>(me));
    }

    [Fact]
    public void A_far_place_does_not_make_the_body_faster()
    {
        var town = new SmallTown();
        var me = town.Puppet(20, 20);
        Go(town, me, SmallTown.At(50, 20), 50);

        // A normal adult goes about 230 mm in a tick.
        Assert.InRange(Place(town, me).X - SmallTown.At(20, 20).X, 11_000, 12_000);
    }

    [Fact]
    public void It_does_not_go_into_deep_water_with_a_load()
    {
        var town = new SmallTown(ground: (c, _) => c >= 30 ? Ground.River : Ground.Grass);
        var me = town.Puppet(25, 20);
        town.World.Set(me, new Hands(Good.Wood, 1, Good.None));
        Go(town, me, SmallTown.At(40, 20));
        Assert.InRange(Place(town, me).X, 26 * Land.CellSize, 30 * Land.CellSize);
        Assert.False(town.World.Has<Doing>(me));
    }

    [Theory]
    [InlineData(BuildingType.Hut)]
    [InlineData(BuildingType.Bakery)]
    public void A_wall_stops_it_and_the_door_lets_it_in_and_out(BuildingType type)
    {
        for (var turn = 0; turn < 4; turn++)
        {
            var town = new SmallTown();
            var building = town.World.Get<Building>(town.Building(type, 30, 30, turn))!;
            var inside = building.Middle;

            // From each side in the middle of the wall that has no door.
            Position[] walls = [new(inside.X, 55_000), new(inside.X, 85_000), new(50_000, inside.Z), new(85_000, inside.Z)];
            var outside = building.Entrance.Center;
            foreach (var start in walls)
            {
                var me = town.Puppet(10, 10);
                town.World.Set(me, start);
                Go(town, me, inside);
                var isAtDoor = Math.Abs(start.X - outside.X) < 2_000 || Math.Abs(start.Z - outside.Z) < 2_000;
                Assert.True(isAtDoor || !building.Covers(Cell.Of(Place(town, me))), $"{type} {turn} {start}");
            }

            var guest = town.Puppet(10, 10);
            town.World.Set(guest, outside);
            Go(town, guest, building.Door.Center);
            Assert.Equal(building.Door.Center, Place(town, guest));
            Go(town, guest, inside);
            Assert.True(building.Covers(Cell.Of(Place(town, guest))));

            // Out through the back wall is not possible.
            Go(town, guest, new(inside.X + ((inside.X - outside.X) * 4), inside.Z + ((inside.Z - outside.Z) * 4)));
            Assert.True(building.Covers(Cell.Of(Place(town, guest))));
            Go(town, guest, building.Door.Center);
            Go(town, guest, outside);
            Assert.Equal(outside, Place(town, guest));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void The_rock_of_a_quarry_stops_it_and_lets_it_out(int turn)
    {
        var town = new SmallTown();
        var quarry = town.World.Get<Building>(town.Building(BuildingType.BlockQuarry, 30, 30, turn))!;
        var (door, middle) = (quarry.Door.Center, quarry.Middle);
        var (awayX, awayZ) = turn switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
        var me = town.Puppet(10, 10);
        town.World.Set(me, door);
        Go(town, me, new(door.X + (awayX * 20_000) + (awayZ * 1_500), door.Z + (awayZ * 20_000) + (awayX * 1_500)));

        // It slides along the rock, and the last step ends exactly before it.
        var depth = quarry.Kind.Depth * Land.CellSize;
        var place = Place(town, me);
        Assert.Equal((depth / 2) - quarry.Kind.Rock, ((place.X - middle.X) * awayX) + ((place.Z - middle.Z) * awayZ));
        Assert.InRange(Math.Abs(((place.X - door.X) * awayZ) + ((place.Z - door.Z) * awayX)), 1_300, 1_500);

        // A worker who stands in the rock can come out.
        town.World.Set(me, new Position(middle.X + (awayX * 3_000), middle.Z + (awayZ * 3_000)));
        Go(town, me, door);
        Assert.Equal(door, Place(town, me));
    }

    [Fact]
    public void A_quarry_has_no_rock_before_the_work_starts()
    {
        var town = new SmallTown();
        var site = town.Site(BuildingType.BlockQuarry, 30, 30);
        var quarry = town.World.Get<Building>(site)!;
        var (door, middle) = (quarry.Door.Center, quarry.Middle);
        var rock = middle.Z - (quarry.Kind.Depth * Land.CellSize / 2) + quarry.Kind.Rock;
        var me = town.Puppet(10, 10);
        town.World.Set(me, door);
        Go(town, me, new(door.X, rock - 2_000));
        Assert.Equal(rock - 2_000, Place(town, me).Z);

        // The first blows show the rock.
        town.World.Set(site, new WorkDone(quarry.Kind.Work / 2));
        town.World.Set(me, door);
        Go(town, me, new(door.X, rock - 2_000));
        Assert.Equal(rock, Place(town, me).Z);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Nobody_walks_into_the_rock_of_a_quarry_from_outside(int turn)
    {
        var town = new SmallTown();
        var quarry = town.World.Get<Building>(town.Building(BuildingType.BlockQuarry, 30, 30, turn))!;
        var middle = quarry.Middle;
        var (awayX, awayZ) = turn switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
        var inRock = (quarry.Kind.Depth * Land.CellSize / 2) - (quarry.Kind.Rock / 2);
        var me = town.Puppet(10, 10);
        foreach (var (back, side) in ((int, int)[])[(inRock, 12_000), (inRock, -12_000), (12_000, 0)])
        {
            town.World.Set(me, new Position(middle.X + (awayX * back) + (awayZ * side), middle.Z + (awayZ * back) + (awayX * side)));
            Go(town, me, new(middle.X + (awayX * inRock), middle.Z + (awayZ * inRock)));
            var place = Place(town, me);
            Assert.False(quarry.Covers(Cell.Of(place)), $"back {back}, side {side}");
        }
    }

    [Fact]
    public void It_slides_along_a_wall()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30, 2);
        var me = town.Puppet(32, 38);
        Go(town, me, new(80_000, 70_000));
        Assert.InRange(Place(town, me).X, 70_000, 80_000);
    }

    [Fact]
    public void It_goes_around_a_trunk_and_not_through_it()
    {
        var town = new SmallTown();
        var trunk = town.World.Get<Position>(town.Tree(24, 20))!;
        var me = town.Puppet(20, 20);
        var goal = new Position(trunk.X + 4_000, trunk.Z + 60);
        town.Order(new Perform(me.Id, Act.StrideTo(goal)));
        for (var i = 0; i < 120; i++)
        {
            town.Run(1);
            Assert.False(Reach.Near(Place(town, me), trunk, 600));
        }
        Assert.Equal(goal, Place(town, me));

        // A person who works at the trunk can always leave it.
        town.World.Set(me, new Position(trunk.X + 10, trunk.Z));
        Go(town, me, SmallTown.At(28, 20));
        Assert.Equal(SmallTown.At(28, 20), Place(town, me));
    }

    [Fact]
    public void A_trunk_exactly_on_the_way_does_not_stop_it()
    {
        var town = new SmallTown();
        town.Tree(24, 20);
        var me = town.Puppet(20, 20);
        Go(town, me, SmallTown.At(28, 20), 120);
        Assert.Equal(SmallTown.At(28, 20), Place(town, me));
    }

    [Fact]
    public void It_stops_before_a_trunk_when_its_goal_is_there()
    {
        var town = new SmallTown();
        var trunk = town.World.Get<Position>(town.Tree(24, 20))!;
        var me = town.Puppet(20, 20);
        Go(town, me, trunk with { Z = trunk.Z + 100 }, 120);
        Assert.False(town.World.Has<Doing>(me));
        Assert.True(Reach.Near(Place(town, me), trunk, 700));
    }

    [Fact]
    public void It_never_leaves_the_map()
    {
        var town = new SmallTown();
        var me = town.Puppet(1, 1);
        Go(town, me, new(0, 0));
        Assert.InRange(Place(town, me).X, 0, 1_000);
        town.Order(new Perform(me.Id, Act.StrideTo(new(-5, 3_000))));
        town.Run(1);
        Assert.Equal(Refusal.OutsideTheMap, town.World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact]
    public void A_step_stops_the_work_of_the_hands()
    {
        var town = new SmallTown();
        var tree = town.Tree(20, 20);
        var me = town.Puppet(20, 20);
        town.Order(new Perform(me.Id, Act.Work(Deed.Chop, tree)));
        town.Run(20);
        Assert.True(town.World.Has<WorkDone>(tree));
        Go(town, me, SmallTown.At(24, 20), 60);
        Assert.True(town.World.Has<Tree>(tree));
        Assert.Equal(SmallTown.At(24, 20), Place(town, me));
    }

    [Fact]
    public void The_player_can_take_a_promised_log_and_nothing_is_lost_or_doubled()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20);
        var log = Piles.Drop(town.World, SmallTown.At(40, 40), Good.Wood, 1);
        var other = town.Carrier(store, 34, 40);
        var me = town.Puppet(40, 40);
        town.Until(() => town.World.TryGet<Errand>(other, out var errand) && errand.From == log.Id, 100);
        town.Order(new Perform(me.Id, Act.Take(log, Good.Wood, 1)));
        for (var i = 0; i < 400; i++)
        {
            town.Run(1);
            Assert.Equal(1, town.Total(Good.Wood));
        }
        Assert.Equal(1, town.World.Get<Citizens.Hands>(me)!.Holds(Good.Wood));
        Assert.False(town.World.TryGet<Errand>(other, out var old) && old.From == log.Id);

        // After control ends, the log goes to the store.
        town.Order(new ReleaseControl(me.Id));
        town.Until(() => town.Stored(store, Good.Wood) == 1, 1_000);
    }

    [Fact]
    public void Two_people_at_one_tree_get_the_logs_of_one_tree()
    {
        var town = new SmallTown();
        var tree = town.Tree(30, 30);
        var other = town.Person(30, 29);
        var me = town.Puppet(30, 30);
        town.Order(new Send(other.Id, new(ErrandKind.Chop, tree.Id)));
        town.Order(new Perform(me.Id, Act.Work(Deed.Chop, tree)));
        var logs = Timber.Logs(town.World.Get<Tree>(tree)!);
        town.Until(() => !town.World.Has<Tree>(tree), 3_000);
        town.Run(Terra.Sim.Forests.Falling.Ticks + 10);
        Assert.Equal(logs, town.Total(Good.Wood));
    }

    [Fact]
    public void The_person_keeps_the_job_and_goes_on_with_it_afterwards()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20);
        town.Building(BuildingType.Quarry, 40, 20);
        for (var i = 0; i < 8; i++)
        {
            town.Tree(20 + i, 30);
        }

        // The balance of the jobs would move the last of three cutters to the empty quarry.
        Entity[] cutters = [town.Person(18, 27), town.Person(19, 27), town.Puppet(20, 27)];
        foreach (var cutter in cutters)
        {
            town.World.Set(cutter, new Job(camp.Id, false));
        }
        town.Run(30);
        Assert.Equal(camp.Id, town.World.Get<Job>(cutters[2])!.Workplace);
        town.Order(new ReleaseControl(cutters[2].Id));
        town.World.Set(cutters[2], new Job(camp.Id, true));
        town.Until(() => town.World.TryGet<Errand>(cutters[2], out var errand) && errand.Kind == ErrandKind.Chop, 200);
    }

    [Fact]
    public void The_end_of_control_ends_the_action_of_the_player()
    {
        var town = new SmallTown();
        Act[] acts = [Act.StrideTo(SmallTown.At(60, 20)), Act.Wait(6_000)];
        foreach (var act in acts)
        {
            var me = town.Puppet(20, 20);
            town.Order(new Perform(me.Id, act));
            town.Run(5);
            Assert.Equal(act, town.World.Get<Doing>(me)!.Act);
            town.Order(new ReleaseControl(me.Id));
            town.Run(1);
            Assert.False(town.World.TryGet<Doing>(me, out var doing) && doing.Act == act);
        }
    }

    [Fact]
    public void After_control_a_half_cut_tree_gets_one_cutter_and_gives_its_logs_once()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20);
        var tree = town.Tree(24, 28);
        town.Tree(28, 28);
        var logs = Timber.Logs(town.World.Get<Tree>(tree)!) * 2;
        var me = town.Puppet(24, 28);
        var other = town.Person(20, 26);
        town.World.Set(me, new Job(camp.Id, true));
        town.Order(new Perform(me.Id, Act.Work(Deed.Chop, tree)));
        town.Run(50);
        town.Order(new ReleaseControl(me.Id));
        town.World.Set(other, new Job(camp.Id, true));
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            var claims = town.World.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Chop).Select(item => item.Component.To).ToArray();
            Assert.Equal(claims.Distinct().Count(), claims.Length);
            var cutters = town.World.All<Doing>().Where(item => item.Component.Act.Deed == Deed.Chop).ToArray();
            Assert.All(cutters, item => Assert.True(town.World.Has<Errand>(item.Entity)));
        }
        Assert.Empty(town.World.All<Tree>());
        Assert.Equal(logs, town.Total(Good.Wood));
    }

    [Fact]
    public void A_child_is_not_a_body_for_the_player()
    {
        var town = new SmallTown();
        var child = town.Person(20, 20, age: 8);
        town.Order(new TakeControl(child.Id));
        town.Run(1);
        Assert.Equal(Refusal.TooYoung, town.World.All<RefusedOrder>().Single().Component.Reason);
        Assert.False(town.World.Has<Controlled>(child));
    }

    [Fact]
    public void The_same_steps_give_the_same_world()
    {
        static ulong Play()
        {
            var town = new SmallTown();
            town.Building(BuildingType.Store, 20, 20);
            var me = town.Puppet(22, 30);
            for (var i = 0; i < 100; i++)
            {
                town.Order(new Perform(me.Id, Act.StrideTo(new(44_000 + (i * 173 % 900), 60_000 - (i * 190)))));
                town.Run(1);
            }
            return town.World.StateHash();
        }
        Assert.Equal(Play(), Play());
    }
}
