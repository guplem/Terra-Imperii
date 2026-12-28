using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// Buildings that stand aslant: their ground, their door and the people around their walls.
public sealed partial class SlantTests
{
    private static readonly int[] Angles = [1, 10, 30, 45, 60, 77, 89, 117, 200, 317];

    private static Building At(BuildingType type, Position middle, int degrees) => new Building(type, 0, 0, 0).StandAt(middle, degrees);

    private static Entity Found(SmallTown town, Building building, bool isReady = true)
    {
        Assert.Equal(Refusal.None, Placement.Check(town.World, building, Ownership.FirstCity));
        return Construction.Found(town.World, building, isReady);
    }

    [Fact]
    public void At_a_right_angle_a_building_is_on_the_grid_as_before()
    {
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => !BuildingKinds.IsOpen(type)))
        {
            for (var turn = 0; turn < 4; turn++)
            {
                var straight = new Building(type, 20, 24, turn);
                Assert.Equal(straight, straight.StandAt(new(straight.Middle.X + 400, straight.Middle.Z - 700), turn * 90));
                Assert.All(straight.Cells(), cell => Assert.True(straight.Walls.Holds(cell.Center)));
            }
        }
    }

    [Fact]
    public void Each_building_has_a_door_near_the_middle_of_its_front_at_each_angle()
    {
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => !BuildingKinds.IsOpen(type)))
        {
            for (var degrees = 1; degrees < 360; degrees += 4)
            {
                for (var i = 0; i < 16 && degrees % 90 != 0; i++)
                {
                    var middle = new Position(60_000 + (i % 4 * 500), 60_000 + (i / 4 * 500));
                    var building = At(type, middle, degrees);
                    var walls = building.Walls;
                    var why = $"{type} at {degrees} degrees, {middle}";
                    Assert.Equal(middle, building.Middle);
                    Assert.Equal(degrees, building.Degrees);
                    Assert.True(walls.Holds(building.Door.Center), why);
                    Assert.False(building.Covers(building.Entrance), why);
                    var (outside, before) = walls.Into(building.Entrance.Center);
                    Assert.True(before >= walls.HalfDeep + TurnedGround.Edge, why);
                    Assert.True(Math.Abs(outside - building.DoorAside) <= 2_000, $"{why}: {outside}");
                }
            }
        }
    }

    [Fact]
    public void Two_houses_can_stand_wall_to_wall_but_never_in_each_other()
    {
        foreach (var degrees in Angles)
        {
            var one = At(BuildingType.Hut, new(60_000, 60_000), degrees);
            var wide = one.Kind.Width * Land.CellSize;
            Assert.False(one.Overlaps(one.StandAt(one.Walls.Out(wide, 0), degrees)));
            Assert.True(one.Overlaps(one.StandAt(one.Walls.Out(wide - 250, 0), degrees)));
            Assert.True(one.Overlaps(new Building(BuildingType.Hut, one.Column + 1, one.Row + 1, 0)));
            Assert.False(one.Overlaps(At(BuildingType.Hut, one.Walls.Out(0, 14_000), 45)));
        }
    }

    [Fact]
    public void A_road_goes_to_a_slanted_house_and_not_below_its_wall()
    {
        var town = new SmallTown();
        var hut = At(BuildingType.Hut, new(60_250, 60_500), 30);
        Found(town, hut);
        Refusal Road(Cell cell) => Placement.Check(town.World, new(BuildingType.Road, cell.C, cell.R, 0), Ownership.FirstCity);
        Assert.Equal(Refusal.None, Road(hut.Entrance));
        Assert.All(hut.Cells(), cell => Assert.Equal(Refusal.SomethingInTheWay, Road(cell)));
    }

    [Fact]
    public void People_build_a_slanted_hut_and_go_in_and_out()
    {
        foreach (var degrees in (int[])[10, 30, 45, 117])
        {
            var town = new SmallTown();
            var hut = At(BuildingType.Hut, new(60_250, 60_500), degrees);
            town.Order(new PlaceBuilding(hut.Type, hut.Column, hut.Row, hut.Turn, Slant: hut.Slant));
            Piles.Drop(town.World, SmallTown.At(20, 20), Good.Wood, 60);
            Piles.Drop(town.World, SmallTown.At(18, 20), Good.Straw, 60);
            var people = Enumerable.Range(0, 4).Select(i => town.Person(22 + i, 22)).ToArray();
            town.Until(() => town.World.All<Building>().Count == 1 && !town.World.Has<Site>(town.World.All<Building>()[0].Entity), 20_000);
            var home = town.World.All<Building>()[0].Entity;
            Assert.Equal(hut, town.World.Get<Building>(home));
            town.Do(people[0], Act.WalkTo(home));
            town.Do(people[0], Act.Enter(home));
            Assert.True(Reach.Inside(town.World, town.World.Get<Position>(people[0]), home));
            town.Do(people[0], Act.WalkTo(SmallTown.At(10, 10)));
            Assert.False(Reach.Inside(town.World, town.World.Get<Position>(people[0]), home));
        }
    }

    // A straight road closes the ground that the leaning house would need, and the city could not have the better house.
    [Fact]
    public void A_hut_that_leans_a_little_becomes_a_brick_house_beside_its_road()
    {
        foreach (var degrees in (int[])[7, 83, 187, 353])
        {
            var town = new SmallTown();
            var hut = At(BuildingType.Hut, new(61_000, 61_000), degrees);
            var straight = At(BuildingType.Hut, new(61_000, 61_000), (degrees + 45) / 90 * 90 % 360);
            Assert.All(hut.Cells(), cell => Assert.True(straight.Covers(cell)));
            var home = Found(town, hut);
            var (door, isAcross) = (straight.Entrance, straight.Turn % 2 == 0);
            for (var along = -6; along <= 6; along++)
            {
                var cell = isAcross ? new Cell(door.C + along, door.R) : new Cell(door.C, door.R + along);
                Construction.Found(town.World, new(BuildingType.Road, cell.C, cell.R, 0), true);
            }
            Assert.Equal(Refusal.None, Demolishing.CheckReplace(town.World, home, new(BuildingType.BrickHouse)));
        }
    }

    // The cell is closed for the search, but the true wall is farther away.
    [Fact]
    public void A_weapon_and_a_walk_reach_somebody_at_a_slanted_wall()
    {
        var town = new SmallTown();
        var hut = At(BuildingType.Hut, new(61_000, 61_000), 45);
        Found(town, hut);
        var ways = new Ways();
        var at = hut.Walls.Out(hut.Walls.HalfWide + 300, 0);
        Assert.Equal(0, ways.Cost(town.World, Cell.Of(at)));
        Assert.True(Targets.IsClear(town.World, ways, hut.Walls.Out(hut.Walls.HalfWide + 2_000, 0), at));
        Assert.False(Targets.IsClear(town.World, ways, hut.Walls.Out(-hut.Walls.HalfWide - 300, 0), at));
        var person = town.Person(20, 30);
        town.Do(person, Act.WalkTo(at));
        Assert.True(Reach.Near(town.World.Get<Position>(person), at, 3_000));
    }

    // The village and the computer city lean too, and each family gets a home at another angle.
    [Fact, Trait("Time", "Long")]
    public void Two_worlds_stay_equal_for_a_year_and_a_save_opens_again()
    {
        World[] worlds = [NewCity(), NewCity()];
        var start = Cell.Of(Placement.TheLand(worlds[0]).Start);
        var homes = 0;
        for (var day = 0; day < Calendar.DaysPerYear; day++)
        {
            for (var tries = 0; homes < 8 && tries < 200; tries++)
            {
                var hut = At(BuildingType.Hut, new Cell(start.C + (tries * 7 % 40) - 20, start.R + (tries * 11 % 36) - 18).Center, (homes * 47) + 10);
                if (Placement.Check(worlds[0], hut, Ownership.FirstCity) == Refusal.None)
                {
                    foreach (var world in worlds)
                    {
                        OrderSystem.Give(world, new PlaceBuilding(hut.Type, hut.Column, hut.Row, hut.Turn, Slant: hut.Slant));
                    }
                    homes++;
                    break;
                }
            }
            foreach (var world in worlds)
            {
                for (var tick = 0; tick < Calendar.TicksPerDay; tick++)
                {
                    world.Tick();
                }
            }
            if (day == Calendar.DaysPerYear / 2)
            {
                worlds[1] = SaveFile.Read(Saves.SaveTests.Written(worlds[1]), GameRules.Systems());
            }
            Assert.Equal(worlds[0].StateHash(), worlds[1].StateHash());
        }
        var slanted = worlds[0].All<Building>().Where(item => item.Component.Slant != null && !worlds[0].Has<Site>(item.Entity)).ToArray();
        Assert.True(slanted.Length >= 5, $"{slanted.Length} slanted buildings");
        Assert.Contains(slanted, item => worlds[0].All<Resident>().Any(resident => resident.Component.Home == item.Entity.Id));
    }

    private static World NewCity() => NewGame.Create(GameChoices.Land(3), GameRules.Systems());

    // The heart of it: many houses at many angles, some of them wall to wall, and people who visit one after another.
    [Fact]
    public void Nobody_walks_through_a_wall_or_stays_behind_in_a_quarter_of_slanted_houses()
    {
        var town = new SmallTown(80);
        var random = new Random(7);
        List<(Entity Id, Building Building)> houses = [];
        for (var tries = 0; houses.Count < 20 && tries < 4_000; tries++)
        {
            BuildingType[] types = [BuildingType.Hut, BuildingType.Bakery, BuildingType.Store, BuildingType.Well];
            var place = At(types[tries % 4], new(random.Next(80, 240) * 250 + 20_000, random.Next(80, 240) * 250 + 20_000), random.Next(360));
            if (Placement.Check(town.World, place, Ownership.FirstCity) == Refusal.None)
            {
                houses.Add((Construction.Found(town.World, place, true), place));
            }
        }
        Assert.Equal(20, houses.Count);
        var people = Enumerable.Range(0, 12).Select(i => town.Person(5 + i, 5)).ToArray();
        var goals = people.Select((_, i) => i).ToArray();
        var stage = new int[people.Length];
        var visits = 0;
        var (near, where) = (long.MaxValue, "");
        foreach (var person in people)
        {
            // Such a person has no errands of the city.
            town.World.Set(person, new Controlled());
        }
        for (var tick = 0; tick < 6_000; tick++)
        {
            for (var i = 0; i < people.Length; i++)
            {
                if (town.World.Has<Doing>(people[i]))
                {
                    continue;
                }
                var house = houses[goals[i]].Id;
                if (stage[i] % 2 == 1)
                {
                    Assert.Equal(Refusal.None, ActionRules.Start(town.World, people[i], Act.Enter(house)));
                }
                else
                {
                    if (stage[i] > 0)
                    {
                        Assert.True(Reach.Inside(town.World, town.World.Get<Position>(people[i]), house), $"{people[i]} did not come into {houses[goals[i]].Building}");
                        visits++;
                        goals[i] = (goals[i] + 7) % houses.Count;
                    }
                    Assert.Equal(Refusal.None, ActionRules.Start(town.World, people[i], Act.WalkTo(houses[goals[i]].Id)));
                }
                stage[i]++;
            }
            var before = people.Select(person => town.World.Get<Position>(person)).ToArray();
            town.Run(1);
            for (var i = 0; i < people.Length; i++)
            {
                var now = CheckStep(houses.Select(item => item.Building), before[i], town.World.Get<Position>(people[i]));
                (near, where) = now < near ? (now, $"{people[i]} at tick {tick}, {before[i]} to {town.World.Get<Position>(people[i])}, {town.World.Get<Doing>(people[i])}, {string.Join(" | ", houses.Where(h => h.Building.Walls.Far(town.World.Get<Position>(people[i])) < 1500).Select(h => (h.Building.Type, h.Building.Walls.Into(before[i]), h.Building.Walls.Into(town.World.Get<Position>(people[i])), h.Building.Walls.HalfWide, h.Building.Walls.HalfDeep)))}") : (near, where);
            }
        }
        Assert.True(visits > 200, $"{visits} visits");
        Assert.True(near > 150, $"{near} mm: {where}");
    }

    // A step goes in or out only near the middle of the front. The answer is how near an outer place comes to a wall that is not a door.
    private static long CheckStep(IEnumerable<Building> houses, Position from, Position to)
    {
        var near = long.MaxValue;
        foreach (var house in houses)
        {
            var walls = house.Walls;
            var (isIn, wasIn) = (house.Holds(to), house.Holds(from));
            var (aside, ahead) = walls.Into(to);
            if (isIn != wasIn)
            {
                var (before, front) = walls.Into(from);
                var through = before + ((aside - before) * (walls.HalfDeep - front) / Math.Max(1, Math.Abs(ahead - front)) * Math.Sign(ahead - front));
                Assert.True(Math.Max(front, ahead) >= walls.HalfDeep && Math.Abs(through - house.DoorAside) < 200, $"{from} to {to} goes through a wall of {house}: {before},{front} to {aside},{ahead}");
            }
            if (!isIn && !(ahead >= walls.HalfDeep && Math.Abs(aside - house.DoorAside) < 2_500))
            {
                near = Math.Min(near, walls.Far(to));
            }
        }
        return near;
    }

    [Fact]
    public void A_led_body_slides_along_a_slanted_wall_and_touches_it()
    {
        foreach (var degrees in Angles)
        {
            var town = new SmallTown();
            var house = At(BuildingType.Store, new(60_250, 60_500), degrees);
            Found(town, house);
            var walls = house.Walls;

            // Along the back and along one side, always a little into the wall.
            (Position From, Position To)[] ways =
            [
                (walls.Out(walls.HalfWide - 500, -walls.HalfDeep - 1_500), walls.Out(-walls.HalfWide - 9_000, -walls.HalfDeep + 2_000)),
                (walls.Out(walls.HalfWide + 1_500, walls.HalfDeep - 500), walls.Out(walls.HalfWide - 2_000, -walls.HalfDeep - 9_000)),
            ];
            foreach (var (from, to) in ways)
            {
                var me = town.Puppet(10, 10);
                town.World.Set(me, from);
                town.Order(new Perform(me.Id, Act.StrideTo(to)));
                var (far, moved) = (new List<long>(), new List<long>());
                bool IsBeside(Position at) => walls.Into(at) is var (aside, ahead) && (Math.Abs(aside) < walls.HalfWide - 100 || Math.Abs(ahead) < walls.HalfDeep - 100);
                while (IsBeside(town.World.Get<Position>(me)))
                {
                    var last = town.World.Get<Position>(me);
                    town.Run(1);
                    var now = town.World.Get<Position>(me);
                    Assert.False(house.Holds(now));
                    far.Add(walls.Far(now));
                    moved.Add(Math.Abs(now.X - last.X) + Math.Abs(now.Z - last.Z));
                }
                Assert.InRange(far[^1], Stride.Girth - 5, Stride.Girth + 5);

                // From the first touch to the end, it never leaves the wall and never waits.
                var touch = far.FindIndex(apart => apart <= Stride.Girth + 5);
                Assert.All(far.Skip(touch), apart => Assert.InRange(apart, Stride.Girth - 5, Stride.Girth + 5));
                Assert.True(far.Count - touch > 10, $"{degrees}: {far.Count} ticks, touch at {touch}");
                Assert.True(moved.Skip(touch + 1).All(step => step > 20), $"{degrees}: {string.Join(' ', moved)}");
                town.World.Remove<Doing>(me);
            }
        }
    }

    [Fact]
    public void A_led_body_goes_in_by_the_door_and_comes_out_only_there()
    {
        foreach (var degrees in Angles)
        {
            var town = new SmallTown();
            var house = At(BuildingType.Bakery, new(60_250, 60_500), degrees);
            Found(town, house);
            var walls = house.Walls;
            var me = town.Puppet(10, 10);
            void Go(Position to)
            {
                town.Order(new Perform(me.Id, Act.StrideTo(to)));
                town.Run(150);
            }
            foreach (var (aside, ahead) in ((int, int)[])[(0, -2), (2, 0), (-2, 0)])
            {
                town.World.Set(me, walls.Out(aside * walls.HalfWide, ahead * walls.HalfDeep));
                Go(house.Middle);
                Assert.False(house.Holds(town.World.Get<Position>(me)), $"{degrees}: {aside},{ahead}");
            }
            town.World.Set(me, house.Entrance.Center);
            Go(Doorway.Step(house));
            Go(Doorway.In(house, Doorway.Step(house)));
            Go(house.Middle);
            Assert.Equal(house.Middle, town.World.Get<Position>(me));
            Go(walls.Out(0, -2 * walls.HalfDeep));
            Assert.True(house.Holds(town.World.Get<Position>(me)));
            Go(Doorway.Step(house));
            Go(house.Entrance.Center);
            Assert.Equal(house.Entrance.Center, town.World.Get<Position>(me));

            // Out of the hand, beside any wall, the person finds the way again.
            foreach (var (aside, ahead) in ((int, int)[])[(0, -1), (1, 0), (-1, 0)])
            {
                town.World.Set(me, walls.Out(aside * (walls.HalfWide + 260), ahead * (walls.HalfDeep + 260)));
                town.Do(me, Act.WalkTo(SmallTown.At(12, 50)));
                Assert.True(Reach.Near(town.World.Get<Position>(me), SmallTown.At(12, 50), 1_500));
            }
        }
    }

    [Fact]
    public void A_new_house_in_the_place_of_a_slanted_one_keeps_the_angle_and_the_front()
    {
        var town = new SmallTown();
        var old = At(BuildingType.Hut, new(60_250, 60_500), 30);
        var next = Demolishing.Successor(town.World, old, new(BuildingType.BrickHouse));
        Assert.Equal(old.Degrees, next.Degrees);
        Assert.InRange(old.Walls.Into(next.Walls.Out(0, next.Walls.HalfDeep)).Ahead - old.Walls.HalfDeep, -3, 3);
    }
}
