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

    private static MapMarks Of(GameChoices choices, LandPreview? land = null, double side = Side) => MapMarks.Of(land ?? Land.Value, choices, side, 60);

    [Fact, Trait("Time", "Long")]
    public void With_each_map_and_view_a_secret_neighbor_leaves_no_trace()
    {
        foreach (var vision in (Vision[])[new(true, true), new(true, false), new(false, true), new(false, false)])
        {
            var game = Latium with { Vision = vision };
            var nobody = Of(game with { Neighbors = [] });

            // The marks are the same for each luck, so also a player who looks closely learns nothing.
            Assert.All(Enumerable.Range(1, 30), luck =>
            {
                var alone = Of(game with { Neighbors = [Secret(luck), Secret(luck + 30)] });
                Assert.Equal(nobody.Mine, alone.Mine);
                Assert.Empty(alone.Numbers);
            });
            var beside = Of(game with { Neighbors = [Secret(1), Known(5), On(2)] });
            Assert.Equal([1, 2], beside.Numbers.Where(number => number.Neighbor is not null).Select(number => number.Neighbor!.Value).Order());
            Assert.All(Enumerable.Range(2, 30), luck => Assert.Equal(beside.Numbers, Of(game with { Neighbors = [Secret(luck), Known(5), On(2)] }).Numbers));
        }
    }

    // A mark that makes room for the places would tell where they are.
    [Fact]
    public void With_only_secret_neighbors_the_map_is_the_same_as_on_a_land_with_no_places()
    {
        GameChoices[] games = [.. NewGame.Maps.Select(GameChoices.At), .. Enumerable.Range(1, 4).Select(number => GameChoices.Land((ulong)number) with { Scale = number % 2 == 0 ? LandScale.Large : LandScale.Small })];
        Assert.All(games.AsParallel().Select(game => (Game: game, Land: LandPreview.Of(game))).ToArray(), item =>
        {
            foreach (var (side, isToExplore) in (List<(double, bool)>)[(Side, false), (Side, true), (440, false), (440, true), (600, false), (600, true)])
            {
                var choices = item.Game with { Neighbors = [Secret(1), Secret(2)], Vision = new(!isToExplore, true) };
                var (here, empty) = (Of(choices, item.Land, side), Of(choices, item.Land with { Neighbors = [] }, side));
                Assert.Equal((empty.Home, empty.Mine), (here.Home, here.Mine));
                Assert.Empty(here.Numbers);
            }
        });
    }

    [Fact]
    public void With_fog_too_a_known_neighbor_has_its_flag_on_the_place_where_its_city_really_begins()
    {
        for (var luck = 1; luck <= 3; luck++)
        {
            var choices = Latium with { Neighbors = [Known(luck)], Vision = new(true, true) };
            var middle = NewGame.Create(choices, []).All<City>().Single().Component.Middle;
            var number = Of(choices).Numbers.Single(each => each.Neighbor == 0);
            Assert.Equal(Land.Value.Neighbors[number.Place - 1], number.Spot);
            Assert.Equal(middle.X / (768.0 * Terra.Sim.Terrain.Land.CellSize), (number.Spot.East - LandDrawing.Rim) / (1 - (2 * LandDrawing.Rim)), 3);
        }
    }

    // So a player with a known neighbor finds out that there is a choice.
    [Fact]
    public void The_numbers_stand_on_the_map_while_it_shows_a_neighbor()
    {
        foreach (var choice in (NeighborChoice[])[On(3), Known(4), new(Civilization.Rome, Place: 9, Luck: 2)])
        {
            var marks = Of(Latium with { Neighbors = [Secret(3), choice] });
            Assert.Equal(Enumerable.Range(1, Land.Value.Neighbors.Count), marks.Numbers.Select(number => number.Place));
            Assert.Equal(1, Assert.Single(marks.Numbers, number => number.Neighbor is not null).Neighbor);
        }
        Assert.Equal(1, Of(Latium with { Neighbors = [Secret(3), On(3)] }).Numbers[2].Neighbor);
    }

    // The room is the same for each choice, so one look at each land is enough for each number of neighbors.
    [Fact]
    public void A_mark_and_a_number_stay_where_they_are_whoever_lives_there()
    {
        var before = Of(Latium with { Neighbors = [On(1)] });
        var after = Of(Latium with { Neighbors = [On(2), Known(1), On(4), Secret(2), On(1)] });
        Assert.Equal(before.Mine, after.Mine);
        Assert.Equal(before.Numbers.Select(number => number.Box), after.Numbers.Select(number => number.Box));
    }

    // From the least size of the map on the page to the largest one, because a number can fit in one size and not in the next.
    [Theory, Trait("Time", "Long")]
    [InlineData(false)]
    [InlineData(true)]
    public void No_number_covers_a_true_place_the_player_a_sign_or_another_number(bool isToExplore) => Assert.All(NewGame.Maps.AsParallel().Select(name => (Name: name, Land: LandPreview.Of(GameChoices.At(name)))).ToArray(), item =>
    {
        var (name, land) = item;
        for (var side = 320.0; side <= 600; side += 4)
        {
            var (home, mine, numbers) = Of(GameChoices.At(name) with { Neighbors = [On(1)], Vision = new(!isToExplore, true) }, land, side);
            Box Real(Box box) => new(box.Left * side, box.Top * side, box.Right * side, box.Bottom * side);
            Box Dot(Spot spot) => new((spot.East * side) - 4, (spot.South * side) - 4, (spot.East * side) + 4, (spot.South * side) + 4);
            double Away(PlaceNumber number, Spot spot) => Math.Sqrt(Math.Pow(number.X - (spot.East * side), 2) + Math.Pow(number.Y - (spot.South * side), 2));
            Box[] signs = [Real(land.Drawing.RegionPlace!.Value), .. isToExplore ? [] : land.Drawing.Signs.Select(Real)];
            foreach (var number in numbers)
            {
                var others = numbers.Where(other => other != number).ToArray();
                var full = signs.Append(mine.Mark).Append(mine.Name).Append(Dot(home)).Concat(others.Select(other => other.Box)).Concat(others.Select(other => Dot(other.Spot)));
                Assert.False(full.Any(number.Box.Meets), $"{name} {side} {number}");
                Assert.True(number.Box.IsInside(0, side));

                // The next true place is its own, and the line to it is short.
                Assert.True(Away(number, number.Spot) < 44.1 && others.All(other => Away(number, number.Spot) <= Away(number, other.Spot)), $"{name} {side} {number}");

                // Place 2 of Carthage stands between two heaps of clay, the stones and the player. It covers up to a third of its room.
                var most = isToExplore ? 0 : (name, number.Place) is ("carthage", 2) ? 0.32 : 0.11;
                Assert.True(land.Drawing.Room.For(isToExplore ? new(default, 0) : new(default, -1)).OnMaterial(number.Box, side) <= most, $"{name} {side} {number}");
            }
            Assert.DoesNotContain(signs, sign => sign.Meets(mine.Mark) || sign.Meets(mine.Name));
        }
    });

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
