using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// How often the neighbors come to a peaceful player who begins nothing and answers each messenger.
public sealed class ContactTests
{
    private const int Minute = 60 * World.TicksPerSecond;
    private const int Lands = 4;
    private const int Early = 30 * Minute;
    private const int Late = 120 * Minute;

    private sealed record Visit(int Land, int City, long At, Purpose Purpose, Topic Topic, int Asks)
    {
        // A wrong on the land is a cause, and so is the hunger or the cold of somebody.
        public bool HasCause => Journey.IsAboutLand(Purpose) || Purpose is Purpose.AskForFood or Purpose.AskForWood || Topic is Topic.Hungry or Topic.Cold or Topic.YourHunger or Topic.FoodToSpare;
    }

    [Theory, Trait("Time", "Long")]
    [InlineData(1)]
    [InlineData(3)]
    public void A_neighbor_comes_rarely_and_its_first_greeting_asks_for_nothing(int neighbors)
    {
        var all = Enumerable.Range(1, Lands).AsParallel().AsOrdered().Select(land => Visits(land, neighbors)).ToArray();
        var told = string.Join("\n", all.SelectMany(visits => visits).Select(visit => $"Minute {visit.At / Minute}: {visit}"));
        Assert.Contains(all, visits => visits.Count > 0);
        Assert.All(all, visits =>
        {
            Assert.All(visits.Where(visit => visit.Purpose == Purpose.Greet), visit => Assert.Equal(0, visit.Asks));
            foreach (var city in visits.Where(visit => !Journey.IsAboutLand(visit.Purpose)).GroupBy(visit => visit.City))
            {
                Assert.True(city.Count(visit => visit.At <= Early) <= 1 && city.Count() <= 3, told);
            }
            Assert.True(visits.Count(visit => !visit.HasCause && visit.At <= Early) <= 1 && visits.Count(visit => !visit.HasCause) <= 3, told);
        });
    }

    private static List<Visit> Visits(int land, int neighbors)
    {
        var world = NewGame.Create(GameChoices.Land((ulong)land) with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, GameRules.Systems());
        Neighbors.AddSquareOfTheFirst(world);
        List<Visit> came = [];
        HashSet<int> known = [];
        while (world.Now < Late)
        {
            world.Tick();
            if (world.Now % 20 != 0)
            {
                continue;
            }
            var guests = world.All<Journey>().Where(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait, Choices.Count: > 0 }).ToArray();
            known.IntersectWith(guests.Select(item => item.Entity.Id));
            foreach (var (person, journey) in guests.Where(item => known.Add(item.Entity.Id)))
            {
                came.Add(new(land, Ownership.Of(world, person), world.Now, journey.Purpose, journey.Topic, journey.Gets.Amount));
                OrderSystem.Give(world, new AnswerMessenger(person.Id, journey.Choices[0]));
            }
        }
        return came;
    }
}
