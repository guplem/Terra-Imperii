using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Xunit;

namespace Terra.Sim.Tests.Actions;

/// <summary>A body that the player leads stops at the solid parts of a building, and at nothing else.</summary>
public sealed class SolidWalkTests
{
    private const int Step = 230;

    private static readonly (int Aside, int Ahead)[] Sides = [(0, -1), (0, 1), (1, 0), (-1, 0)];

    public static TheoryData<BuildingType, Civilization> All
    {
        get
        {
            var data = new TheoryData<BuildingType, Civilization>();
            foreach (var builders in Enum.GetValues<Civilization>())
            {
                foreach (var type in PeopleKinds.Of(builders).Buildings.Where(type => !BuildingKinds.IsOpen(type)))
                {
                    data.Add(type, builders);
                }
            }
            return data;
        }
    }

    private static (SmallTown Town, Entity Building, Entity Me) Stand(BuildingType type, Civilization builders = Civilization.Rome, int turn = 0, Slant? slant = null)
    {
        var town = new SmallTown();
        var building = Construction.Found(town.World, new(type, 25, 25, turn) { Builders = builders, Slant = slant }, true);
        return (town, building, town.Puppet(5, 5));
    }

    // Straight on for so many steps. The first place is where the body stands still.
    private static Position Walk(SmallTown town, Ways ways, Entity me, Position from, (int X, int Z) way, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            var next = Stride.Slide(town.World, ways, me, from, new(from.X + (way.X * Step), from.Z + (way.Z * Step)));
            if (next == from)
            {
                break;
            }
            from = next;
        }
        return from;
    }

    // Each half metre of each side. A way with nothing solid before it leads through the whole building.
    [Theory]
    [MemberData(nameof(All))]
    public void From_each_side_only_a_solid_part_stops_the_body(BuildingType type, Civilization builders)
    {
        var (town, entity, me) = Stand(type, builders);
        var building = town.World.Get<Building>(entity);
        var (ways, walls, boxes) = (new Ways(), building.Walls, Solids.Of(building));
        Assert.NotEmpty(boxes);
        foreach (var (aside, ahead) in Sides)
        {
            var half = aside == 0 ? walls.HalfWide : walls.HalfDeep;
            var depth = (aside == 0 ? walls.HalfDeep : walls.HalfWide) + 1_000;
            for (var along = -half + 100; along < half; along += 500)
            {
                var (x, z) = aside == 0 ? (along, -ahead * depth) : (-aside * depth, along);
                var from = walls.Out(x, z);
                var end = Walk(town, ways, me, from, (aside, ahead), (2 * depth / Step) + 1);
                var (endX, endZ) = walls.Into(end);
                var isFree = !boxes.Any(box => aside == 0
                    ? box.Left - Solids.Air < x && box.Right + Solids.Air > x
                    : box.Back - Solids.Air < z && box.Front + Solids.Air > z);
                var gone = ((endX - x) * aside) + ((endZ - z) * ahead);
                Assert.True(!isFree || (gone >= (2 * depth) - 500 && (endX == x || endZ == z)), $"nothing solid, but {from} ends at {end}");
                Assert.All(boxes, box => Assert.True(box.Far((endX, endZ)) >= Solids.Air - 4, $"{from} ends in {box}"));

                // Who does not come to the other side stands at something solid.
                Assert.True(gone >= (2 * depth) - 500 || boxes.Any(box => box.Far((endX + (aside * 100), endZ + (ahead * 100))) < Solids.Air), $"{from} stops at nothing: {end}");
            }
        }
    }

    // Each worker place lies in a solid part, over which the worker can go out, or on ground that is one with the outside.
    [Theory]
    [MemberData(nameof(All))]
    public void Each_worker_place_has_a_way_out(BuildingType type, Civilization builders)
    {
        const int grid = 100;
        var building = new Building(type, 25, 25, 0) { Builders = builders };
        var (walls, boxes) = (building.Walls, Solids.Of(building));
        var (wide, deep) = ((walls.HalfWide / grid) + 5, (walls.HalfDeep / grid) + 5);
        var isFree = new HashSet<(int, int)>();
        var open = new Queue<(int X, int Z)>([(-wide, -deep)]);
        while (open.TryDequeue(out var at))
        {
            if (Math.Abs(at.X) <= wide && Math.Abs(at.Z) <= deep && !isFree.Contains(at)
                && !boxes.Any(box => box.Far(((at.X * grid) + 50, (at.Z * grid) + 50)) < Solids.Air) && isFree.Add(at))
            {
                foreach (var next in ((int, int)[])[(at.X + 1, at.Z), (at.X - 1, at.Z), (at.X, at.Z + 1), (at.X, at.Z - 1)])
                {
                    open.Enqueue(next);
                }
            }
        }
        for (var id = 1; id <= 200; id++)
        {
            var (x, z) = walls.Into(Reach.Spot(building, new(id)));
            var isOut = boxes.Any(box => box.Far((x, z)) == 0) || Enumerable.Range(-3, 7).Any(i => Enumerable.Range(-3, 7).Any(j =>
                isFree.Contains(((int)Math.Floor(x / 100.0) + i, (int)Math.Floor(z / 100.0) + j))));
            Assert.True(isOut, $"{id}: {x},{z}");
        }
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, null)]
    [InlineData(2, null)]
    [InlineData(3, null)]
    [InlineData(0, 30)]
    public void A_shelter_is_open_at_the_front_and_the_left_and_its_screens_stop_the_body(int turn, int? degrees)
    {
        var (town, entity, me) = Stand(BuildingType.Shelter, turn: turn, slant: degrees is { } angle ? new(angle, 0, 0) : null);
        var building = town.World.Get<Building>(entity);
        var walls = building.Walls;
        foreach (var (start, goal, isIn) in (((int X, int Z), (int X, int Z), bool)[])[((-3_000, 6_000), (-3_000, 0), true), ((-7_000, 0), (0, 0), true), ((0, -6_000), (0, 0), false), ((7_000, -1_000), (0, -1_000), false)])
        {
            town.World.Set(me, walls.Out(start.X, start.Z));
            var to = walls.Out(goal.X, goal.Z);
            town.Order(new Perform(me.Id, Act.StrideTo(to)));
            town.Run(100);
            Assert.Equal(isIn, town.World.Get<Position>(me) == to);
        }
    }

    // The middle of a home is behind its walls, and the way through the door is open.
    [Theory]
    [InlineData(BuildingType.Hut)]
    [InlineData(BuildingType.TimberHouse)]
    [InlineData(BuildingType.BrickHouse)]
    public void A_home_has_only_its_door(BuildingType type)
    {
        var (town, entity, me) = Stand(type);
        var building = town.World.Get<Building>(entity);
        var (ways, walls) = (new Ways(), building.Walls);
        bool IsIn(Position at) => walls.Into(at) is var (aside, ahead) && Math.Abs(aside) < 1_500 && ahead is > -1_500 and < 300;
        foreach (var (aside, ahead) in Sides)
        {
            for (var along = -walls.HalfWide; along <= walls.HalfWide; along += 250)
            {
                if (ahead == -1 && Math.Abs(along - building.DoorAside) < 1_200)
                {
                    continue;
                }
                var from = aside == 0 ? walls.Out(along, -ahead * (walls.HalfDeep + 1_000)) : walls.Out(-aside * (walls.HalfWide + 1_000), along);
                Assert.False(IsIn(Walk(town, ways, me, from, (aside, ahead), 60)), $"{from} is in");
            }
        }
        var end = Walk(town, ways, me, walls.Out(building.DoorAside, walls.HalfDeep + 1_000), (0, -1), 60);
        Assert.True(walls.Into(end).Ahead < 0, $"{end}");
    }

    // The left end of the shelter, and the narrow ground behind a house and beside it.
    [Theory]
    [InlineData(BuildingType.Shelter, -4_500, 0, null)]
    [InlineData(BuildingType.TimberHouse, 0, -3_700, null)]
    [InlineData(BuildingType.BrickHouse, -4_700, 0, null)]
    [InlineData(BuildingType.BrickHouse, 0, -3_800, 30)]
    public void Who_is_let_go_in_a_building_comes_out_and_goes_through_nothing(BuildingType type, int aside, int ahead, int? degrees)
    {
        var (town, entity, me) = Stand(type, slant: degrees is { } angle ? new(angle, 0, 0) : null);
        var building = town.World.Get<Building>(entity);
        var boxes = Solids.Of(building);
        town.World.Set(me, building.Walls.Out(aside, ahead));
        Assert.True(Solids.HasRoom(building, town.World.Get<Position>(me)));
        Assert.True(building.Holds(town.World.Get<Position>(me)));
        town.Order(new ReleaseControl(me.Id));
        town.Run(1);
        var isWalking = false;
        for (var tick = 0; tick < 400 && town.World.Get<Position>(me) != SmallTown.At(40, 20); tick++)
        {
            if (!isWalking && !town.World.Has<Doing>(me))
            {
                town.Order(new Perform(me.Id, Act.WalkTo(SmallTown.At(40, 20))));
                isWalking = true;
            }
            town.Run(1);
            var at = building.Walls.Into(town.World.Get<Position>(me));
            Assert.DoesNotContain(boxes, box => box.Far(at) == 0);
        }
        Assert.InRange(Aim(town.World.Get<Position>(me), SmallTown.At(40, 20)), 0, 1_500);
    }

    private static long Aim(Position a, Position b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Z - b.Z));

    [Fact]
    public void A_site_is_open_before_its_work_begins()
    {
        var town = new SmallTown();
        var building = town.World.Get<Building>(town.Site(BuildingType.BrickHouse, 25, 25));
        var me = town.Puppet(5, 5);
        var from = building.Walls.Out(0, -5_000);
        Assert.Equal(from.Z + (40 * Step), Walk(town, new(), me, from, (0, 1), 40).Z);
    }

    // The body takes the poles over the open side. Then it comes out, and no wheel goes in.
    [Theory]
    [InlineData(null)]
    [InlineData(30)]
    public void Who_takes_the_poles_from_inside_comes_out(int? degrees)
    {
        var (town, entity, me) = Stand(BuildingType.Shelter, slant: degrees is { } angle ? new(angle, 0, 0) : null);
        var walls = town.World.Get<Building>(entity).Walls;
        var ways = new Ways().For(Travel.Wheels);
        var from = walls.Out(-4_700, 0);
        var (out1, deeper) = (walls.Out(-6_500, 0), walls.Out(-4_300, 0));
        for (var i = 1; i <= 20; i++)
        {
            from = Stride.Slide(town.World, ways, me, from, Hitch.Toward(from, out1, 100));
        }
        Assert.False(walls.Holds(from));
        Assert.False(walls.Holds(Stride.Slide(town.World, ways, me, from, deeper)));
    }
}
