using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Pastimes;

// A city can have a shrine and a temple. The temple gives more, so people go there, and nobody loses by a visit.
public sealed class BetterPlaceTests
{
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

    [Fact]
    public void A_prayer_at_the_shrine_takes_nothing_away_from_the_evening_in_the_temple()
    {
        var (town, _, _) = Town(1);
        var person = town.World.All<Needs>()[0].Entity;
        int Value() => Joys.Value(Joys.Of(town.World, person, MoodCause.Temple)!, town.World.Now);
        Joys.Remember(town.World, person, new(MoodCause.Temple, town.World.Now, 20, 25));
        town.Remembers(person, MoodCause.Temple);
        Assert.Equal(25, Value());

        // Days later, not much of the evening is left, so the shrine helps again.
        town.World.Remove<Joys>(person);
        Joys.Remember(town.World, person, new(MoodCause.Temple, town.World.Now - (Joys.Forgotten - 100), 20, 25));
        town.Remembers(person, MoodCause.Temple);
        Assert.Equal(15, Value());
    }
}
