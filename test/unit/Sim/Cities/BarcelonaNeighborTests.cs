using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Cities;

public sealed class BarcelonaNeighborTests
{
    // In the time of Rome, people lived on the coast, as in Baetulo, and also behind Collserola, in the Vallès.
    [Fact]
    public void Around_barcelona_neighbors_live_on_the_coast_and_behind_the_mountains()
    {
        var world = NewGame.Create(GameChoices.At("barcelona") with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []);
        var land = world.All<Land>()[0].Component;
        var places = world.All<City>().Select(item => item.Component.Middle).ToList();
        Assert.Equal(GameChoices.MostNeighbors, places.Count);

        var sea = (from row in Enumerable.Range(0, land.Rows)
                   from column in Enumerable.Range(0, land.Columns)
                   where land.GroundAt(column * Land.CellSize, row * Land.CellSize) == Ground.Sea
                   select (X: column * Land.CellSize / 1000d, Z: row * Land.CellSize / 1000d)).ToList();
        double ToTheSea(Position at) => sea.Min(corner => Math.Sqrt(Math.Pow(corner.X - (at.X / 1000d), 2) + Math.Pow(corner.Z - (at.Z / 1000d), 2)));

        // Tibidabo, the top of Collserola, is on this row, and the Vallès is north of it.
        const int tibidabo = 938_000;
        int HighestOnTheWay(Position at) => Enumerable.Range(0, 100).Max(i => land.HeightAt(at.X + ((land.Start.X - at.X) / 100 * i), at.Z + ((land.Start.Z - at.Z) / 100 * i)));

        // The usual game has one neighbor, and it lives by the sea.
        Assert.InRange(ToTheSea(places[0]), 0, 100);
        Assert.True(places.Any(at => ToTheSea(at) > 200 && at.Z < tibidabo - 200_000 && HighestOnTheWay(at) > 14_000), string.Join(' ', places.Select(at => (at, ToTheSea(at), HighestOnTheWay(at)))));
    }
}
