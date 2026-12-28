using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Work;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// Many people around slanted walls. Each of these once left somebody at a wall until the thirst came.
public sealed partial class SlantTests
{
    // The cells at the wall are closed for the search. The player can lead somebody there, and never from there onto a cliff.
    [Fact]
    public void Nobody_steps_from_a_slanted_wall_onto_a_cliff()
    {
        var hut = At(BuildingType.Hut, new(61_000, 61_000), 45);
        var edge = hut.Bounds.Column + hut.Bounds.Columns;
        var town = new SmallTown(height: (c, _) => 5_000 + (Math.Max(0, c - edge) * 6_000));
        Found(town, hut);
        var ways = new Ways();
        var isTested = false;
        foreach (var cell in hut.Cells().Where(cell => cell.C == edge - 1))
        {
            var cliff = cell with { C = edge };
            Assert.Equal((0, 0), (ways.Cost(town.World, cell), ways.Cost(town.World, cliff)));
            Assert.False(ways.IsOpenToWalls(town.World, cell, cliff, false), $"{cell}");
            Assert.True(ways.IsOpenToWalls(town.World, cell, cell, false));
            isTested = true;
        }
        Assert.True(isTested);

        // Somebody at the wall is a goal for a soldier, and somebody on the cliff is none.
        var at = Cell.Of(hut.Walls.Out(-hut.Walls.HalfWide - 300, 0));
        Assert.False(ways.CanReach(town.World, new(10, 10), at));
        Assert.True(ways.CanComeTo(town.World, new(10, 10), at));
        Assert.False(ways.CanComeTo(town.World, new(10, 10), new(edge + 3, 30)));
    }

    // Each person has an own place in a cell, and some of these places are too near to a wall that leans only a little.
    [Fact, Trait("Time", "Long")]
    public void Everybody_comes_around_a_slanted_building()
    {
        for (var lean = -9; lean < 81; lean += lean < 9 ? 1 : 6)
        {
            var town = new SmallTown();
            Found(town, At(BuildingType.WoodCamp, new(61_000, 60_000), (lean + 360) % 360));
            // Only the persons with a place near the edge of their cells.
            var people = Enumerable.Range(0, 900).Select(i => town.Person(24 + (i % 2 * 12), 27 + (i % 7)))
                .Where(person => Reach.Spot(new Cell(0, 0), person) is var spot && (spot.X is < 300 or > 1_700 || spot.Z is < 300 or > 1_700)).Take(80).ToArray();
            for (var side = 0; side < 4; side++)
            {
                foreach (var (person, i) in people.Select((person, i) => (person, i)))
                {
                    town.World.Set(person, new Controlled());
                    var isWest = (i + side) % 2 == 1;
                    ActionRules.Start(town.World, person, Act.WalkTo(SmallTown.At(isWest ? 27 : 33, side < 2 ? 27 : 32)));
                }
                town.Run(1_500);
                Assert.All(people, person => Assert.False(town.World.Has<Doing>(person), $"{lean} degrees: {person} stays at {town.World.Get<Position>(person)}"));
            }
        }
    }

    // Two houses that lean to each other make the lane between them narrower than one cell.
    [Fact]
    public void People_walk_in_a_narrow_lane_and_in_no_wall()
    {
        for (var lean = -8; lean <= 8; lean++)
        {
            var town = new SmallTown();
            Building[] houses = [At(BuildingType.Hut, new(53_000, 61_000), 90 - Math.Abs(lean)), At(BuildingType.Hut, new(61_000, 61_000), (180 + lean + 360) % 360)];
            foreach (var house in houses)
            {
                Found(town, house);
            }
            for (var r = 26; r < 33; r++)
            {
                // On a road, each step is longer.
                Construction.Found(town.World, new(BuildingType.Road, 28, r, 0), true);
            }
            var people = Enumerable.Range(0, 81).Select(i => town.Person(29 + (i % 3), 28)).ToArray();
            for (var side = 0; side < 2; side++)
            {
                foreach (var person in people)
                {
                    town.World.Set(person, new Controlled());
                    ActionRules.Start(town.World, person, Act.WalkTo(side == 0 ? SmallTown.At(28, 34) : SmallTown.At(31, 28)));
                }
                for (var tick = 0; tick < 400; tick++)
                {
                    var before = people.Select(person => town.World.Get<Position>(person)).ToArray();
                    town.Run(1);
                    Assert.All(people, (person, i) => CheckStep(houses, before[i], town.World.Get<Position>(person)));
                }
                Assert.All(people, person => Assert.False(town.World.Has<Doing>(person), $"{lean} degrees: {person} stays at {town.World.Get<Position>(person)}"));
            }
        }
    }
}
