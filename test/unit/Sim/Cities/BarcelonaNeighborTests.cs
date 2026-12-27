using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Cities;

public sealed class BarcelonaNeighborTests
{
    // In the time of Rome, Baetulo was on the coast, and Egara behind the mountains.
    [Fact]
    public void Around_barcelona_neighbors_live_on_the_coast_and_behind_the_mountains()
    {
        var world = NewGame.Create(GameChoices.At("barcelona") with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []);
        var land = world.All<Land>()[0].Component;
        var places = world.All<City>().Select(item => item.Component.Middle).ToList();
        Assert.Equal(GameChoices.MostNeighbors, places.Count);

        bool IsByTheSea(Position at) => Enumerable.Range(0, 32).Any(i => land.GroundAt(at.X + (int)(100_000 * Math.Cos(i * Math.PI / 16)), at.Z + (int)(100_000 * Math.Sin(i * Math.PI / 16))) == Ground.Sea);
        int HighestOnTheWay(Position at) => Enumerable.Range(0, 100).Max(i => land.HeightAt(at.X + ((land.Start.X - at.X) / 100 * i), at.Z + ((land.Start.Z - at.Z) / 100 * i)));
        // The usual game has one neighbor, and it lives by the sea.
        Assert.True(IsByTheSea(places[0]));
        Assert.True(places.Any(at => !IsByTheSea(at) && HighestOnTheWay(at) > 14_000), string.Join(' ', places.Select(at => (at, HighestOnTheWay(at)))));
    }
}
