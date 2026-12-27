using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Tests.Maps;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

/// <summary>What the map of a new game shows of the neighbors, and above all what it does not show.</summary>
public sealed class MapMarksTests
{
    private const double Side = 320;
    private static readonly GameChoices Latium = GameChoices.At("latium");
    private static readonly Lazy<LandPreview> Land = new(() => LandPreview.Of(Latium));

    private static NeighborChoice Secret(int luck) => new(Civilization.Rome, Luck: (ulong)luck, IsSecret: true);

    private static NeighborChoice Known(int luck) => new(Civilization.Rome, Luck: (ulong)luck);

    private static NeighborChoice On(int place) => new(Civilization.Rome, Place: place);

    private static MapMarks Of(GameChoices choices) => MapMarks.Of(Land.Value, choices, Side, _ => 60, "You", "Neighbor");

    [Fact]
    public void With_each_map_and_view_a_secret_neighbor_leaves_no_trace()
    {
        foreach (var vision in (Vision[])[new(true, true), new(true, false), new(false, true), new(false, false)])
        {
            var game = Latium with { Vision = vision };
            var alone = Of(game with { Neighbors = [Secret(1)] });
            Assert.Null(Assert.Single(alone.Cities).Neighbor);
            Assert.Empty(alone.Numbers);

            // The marks are the same for each luck, so also a player who looks closely learns nothing.
            Assert.All(Enumerable.Range(2, 30), luck => Assert.Equal(alone.Cities, Of(game with { Neighbors = [Secret(luck)] }).Cities));
            var beside = Of(game with { Neighbors = [Secret(1), Known(5), On(2)] });
            Assert.Equal([null, 1, 2], beside.Cities.Select(city => city.Neighbor));
            Assert.All(Enumerable.Range(2, 30), luck =>
            {
                var other = Of(game with { Neighbors = [Secret(luck), Known(5), On(2)] });
                Assert.Equal(beside.Cities, other.Cities);
                Assert.Equal(beside.Numbers, other.Numbers);
            });
        }
    }

    [Fact]
    public void With_fog_too_a_known_neighbor_has_its_mark_where_its_city_really_begins()
    {
        for (var luck = 1; luck <= 3; luck++)
        {
            var choices = Latium with { Neighbors = [Known(luck)], Vision = new(true, true) };
            var middle = NewGame.Create(choices, []).All<City>().Single().Component.Middle;
            var mark = Of(choices).Cities[1];
            Assert.Equal(Land.Value.Neighbors[Land.Value.SeatsOf(choices.Neighbors)[0] - 1], mark.Spot);
            Assert.Equal(middle.X / (768.0 * Terra.Sim.Terrain.Land.CellSize), (mark.Spot.East - LandDrawing.Rim) / (1 - (2 * LandDrawing.Rim)), 3);
        }
    }

    [Fact]
    public void The_numbers_stand_on_the_map_while_a_neighbor_has_one()
    {
        Assert.Empty(Of(Latium with { Neighbors = [Known(3)] }).Numbers);
        var marks = Of(Latium with { Neighbors = [Secret(3), On(3)] });
        Assert.Equal(Enumerable.Range(1, Land.Value.Neighbors.Count), marks.Numbers.Select(number => number.Place));
        Assert.Equal((3, 1), (marks.Numbers.Single(number => number.Neighbor is not null).Place, marks.Numbers[2].Neighbor));

        // The land has no such place, so nobody lives on a number.
        Assert.Empty(Of(Latium with { Neighbors = [new(Civilization.Rome, Place: 9, Luck: 2)] }).Numbers);
    }

    // Two flags that move for the choice of a third one would make the player search.
    [Fact]
    public void A_mark_and_a_number_stay_where_they_are_when_another_neighbor_moves()
    {
        var (before, after) = (Of(Latium with { Neighbors = [On(1), On(2)] }), Of(Latium with { Neighbors = [On(1), On(4)] }));
        Assert.Equal(before.Cities.Take(2), after.Cities.Take(2));
        Assert.Equal(before.Numbers[2], after.Numbers[2]);
    }

    [Fact]
    public void No_mark_covers_a_number_of_another_place()
    {
        foreach (var name in NewGame.Maps)
        {
            var land = LandPreview.Of(GameChoices.At(name));
            var marks = MapMarks.Of(land, GameChoices.At(name) with { Neighbors = [.. Enumerable.Range(1, land.Neighbors.Count).Select(On)] }, Side, _ => 60, "You", "Neighbor");
            Assert.All(marks.Numbers, number => Assert.DoesNotContain(marks.Cities.Where(city => city.Neighbor != number.Neighbor), city => city.At.Mark.Meets(number.Box) || city.At.Name.Meets(number.Box)));
        }
    }

    // On a map to explore, a mark that makes room for a river would tell where the river is.
    [Fact]
    public void A_mark_makes_no_room_for_a_land_that_the_player_does_not_know()
    {
        var room = new LandDrawing(TestLand.Coast()).Room;
        Assert.True(room.In(0, 0, 1, 1) is { Kept: > 0, Sea: > 0 });
        Assert.Equal((0, 0), room.For(new(default, 0)).In(0, 0, 1, 1));
        Assert.Equal(room.In(0, 0, 1, 1), room.For(new(default, -1)).In(0, 0, 1, 1));
        Assert.InRange(room.For(new(new(0.5, 0.5), 0.3)).In(0, 0, 1, 1).Sea + room.For(new(new(0.5, 0.5), 0.3)).In(0, 0, 1, 1).Kept, 0.001, 0.29);
    }

    // The small map lies there on each map, so it tells nothing.
    [Fact]
    public void A_mark_makes_room_for_the_small_map_also_when_the_land_is_unknown()
    {
        var box = Land.Value.Drawing.RegionPlace!.Value;
        var (left, top) = (Math.Max(0.05, box.Left + 0.05), Math.Max(0.05, box.Top + 0.05));
        Assert.Equal(1, Land.Value.Drawing.Room.For(new(new(0.9, 0.1), 0.01)).In(left, top, left + 0.05, top + 0.05).Kept);
    }
}
