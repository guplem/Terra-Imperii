using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Pastimes;

// A city can have a shrine and a temple. The temple gives more, so people go there, and nobody loses by a visit.
public sealed class BetterPlaceTests
{
    private const int Day = Calendar.TicksPerDay;

    // The homes are beside the shrine, and the temple is farther away.
    private static (SmallTown Town, Entity Shrine, Entity Temple) Town(int people)
    {
        var town = new SmallTown(100);
        var (shrine, temple) = (town.Building(BuildingType.Shrine, 30, 40), town.Building(BuildingType.Temple, 60, 40));
        for (var i = 0; i < people; i++)
        {
            if (i % 5 == 0)
            {
                town.Building(BuildingType.Hut, 16 + (i / 5 * 5), 54, 2);
            }
            town.Settler(18 + (i % 5) + (i / 5 * 5), 51);
        }
        return (town, shrine, temple);
    }

    private static int Guests(SmallTown town, Entity place) => town.World.All<Visit>().Count(item => item.Component.At == place.Id);

    [Fact]
    public void People_walk_past_the_shrine_to_the_temple()
    {
        var (town, shrine, temple) = Town(5);
        var (small, large) = (0, 0);
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            (small, large) = (small + Guests(town, shrine), large + Guests(town, temple));
        }
        Assert.True(large > 300, $"{large}");
        Assert.Equal(0, small);
    }

    [Fact]
    public void A_full_temple_sends_the_next_people_to_the_shrine()
    {
        var (town, shrine, temple) = Town(40);
        var most = 0;
        for (var i = 0; i < 6_000; i++)
        {
            town.Run(1);
            var guests = Guests(town, temple);
            Assert.InRange(guests, 0, 16);
            most = Math.Max(most, guests == 16 ? Guests(town, shrine) : 0);
        }
        Assert.InRange(most, 1, 9);
    }

    // The better place is farther away in a straight line, but not too far. The river ends far in the south.
    [Fact]
    public void Nobody_walks_around_a_river_to_a_temple_that_gives_less_after_that_walk()
    {
        var town = new SmallTown(135, (c, r) => c is >= 44 and < 47 && r < 111 ? Ground.River : Ground.Grass);
        var (shrine, temple) = (town.Building(BuildingType.Shrine, 30, 40), town.Building(BuildingType.Temple, 50, 50));
        town.Building(BuildingType.Hut, 34, 54, 2);
        for (var i = 0; i < 5; i++)
        {
            town.Settler(32 + i, 51);
        }
        var (small, large) = (0, 0);
        for (var i = 0; i < 6_000; i++)
        {
            town.Run(1);
            (small, large) = (small + Guests(town, shrine), large + Guests(town, temple));
        }
        var walk = PastimeRules.Metres(town.World, new Ways(), town.World.All<Needs>()[0].Entity, temple);
        Assert.InRange(walk, 200, Joys.Farthest);
        Assert.True(small > 300, $"{small}");
        Assert.Equal(0, large);
    }

    // The second visit comes two days after the first one. A day in halves counts from the second visit.
    [Theory]
    [InlineData(MoodCause.Temple, 25, 20, 15, 20, new[] { 25, 25, 15, 15 })]
    [InlineData(MoodCause.Market, 10, 20, 10, 260, new[] { 10, 10, 4, 4 })]
    [InlineData(MoodCause.Market, 10, 260, 10, 20, new[] { 10, 10, 10, 10 })]
    public void Two_visits_give_what_the_better_one_still_gives(MoodCause cause, int first, int walk, int second, int nextWalk, int[] values)
    {
        var world = new World(1, []);
        var (both, last) = (world.Create(), world.Create());
        Joys.Remember(world, both, new(cause, 0, walk, first));
        Wait(2 * Day);
        foreach (var person in (Entity[])[both, last])
        {
            Joys.Remember(world, person, new(cause, world.Now, nextWalk, second));
        }
        foreach (var (at, value) in ((int[])[0, 3, 5, 7]).Zip(values))
        {
            Wait((2 * Day) + (at * Day / 2) - world.Now);
            Assert.Equal(value, Worth(both));
            Assert.True(Worth(both) >= Worth(last), $"after {at} halves of a day");
        }
        Assert.Equal(2 * Day, Joys.Of(world, both, cause)!.At);

        int Worth(Entity person) => Joys.Value(Joys.Best(world, person, cause)!, world.Now);
        void Wait(long ticks)
        {
            for (var i = 0; i < ticks; i++)
            {
                world.Tick();
            }
        }
    }

    // Who was at the shrine today does something else, also when the temple of last week still gives more.
    [Fact]
    public void An_old_evening_in_the_temple_sends_nobody_to_the_shrine_again_and_again()
    {
        Assert.InRange(Prayers(true), 1, Prayers(false));

        static int Prayers(bool hadTemple)
        {
            var (town, shrine, temple) = Town(5);
            town.World.Destroy(temple);
            foreach (var (person, _) in hadTemple ? town.World.All<Needs>() : [])
            {
                Joys.Remember(town.World, person, new(MoodCause.Temple, town.World.Now - Day, 20, 25));
            }
            var (visits, before) = (0, new HashSet<int>());
            for (var i = 0; i < 2 * Day; i++)
            {
                town.Run(1);
                var now = town.World.All<Visit>().Where(item => item.Component.At == shrine.Id).Select(item => item.Entity.Id).ToHashSet();
                visits += now.Count(id => !before.Contains(id));
                before = now;
            }
            return visits;
        }
    }
}
