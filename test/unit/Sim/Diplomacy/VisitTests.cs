using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Maps;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// What the visitors say in a whole year, on the real land where a player heard the same words two times.
public sealed class VisitTests
{
    private const int Seeds = 10;
    private const int Look = 100;

    [Fact, Trait("Time", "Long")]
    public void Two_visits_in_a_row_never_say_the_same_words()
    {
        var years = Enumerable.Range(1, Seeds).AsParallel().AsOrdered().Select(Year).ToArray();
        // A year with cut trees on their land has fewer visits.
        Assert.True(years.Count(said => said.Count > 1) > Seeds / 2);
        Assert.All(years, said => Assert.All(said.Zip(said.Skip(1)), pair => Assert.True(pair.First != pair.Second, string.Join(", ", said))));
    }

    private static List<string> Year(int seed)
    {
        var world = NewGame.Create(GameChoices.At("latium") with { Number = (ulong)seed, Neighbors = [Civilization.Rome] }, GameRules.Systems());
        var city = world.All<City>().Single().Entity.Id;

        // They want no trade, no help and no deal, so they come only to talk.
        Relations.Change(world, city, Ownership.FirstCity, relation => relation with { NextOffer = Calendar.TicksPerYear, NextAsk = Calendar.TicksPerYear });
        world.Set(world.Create(), new LastProposal(city, Ownership.FirstCity, world.Now));
        Neighbors.AddSquareOfTheFirst(world);
        List<string> said = [];
        HashSet<int> known = [];
        for (var i = 0; i < Calendar.TicksPerYear; i++)
        {
            world.Tick();
            if (i % Look != 0)
            {
                continue;
            }
            var guests = world.All<Journey>().Where(item => item.Component is { Host: Ownership.FirstCity, Choices.Count: > 0 }).ToArray();
            known.RemoveWhere(id => guests.All(item => item.Entity.Id != id));
            said.AddRange(guests.Where(item => known.Add(item.Entity.Id) && item.Component.Purpose == Purpose.Visit).Select(item => item.Component.Key));

            foreach (var (person, journey) in guests.Where(item => item.Component is { Stage: Stage.Wait, Answer: Choice.None }))
            {
                OrderSystem.Give(world, new AnswerMessenger(person.Id, journey.Choices[0]));
            }
        }
        return said;
    }
}
