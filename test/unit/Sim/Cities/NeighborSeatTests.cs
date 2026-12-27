using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Cities;

public sealed class NeighborSeatTests
{
    private const Civilization Rome = Civilization.Rome;
    private static readonly Position Home = At(0);

    // The fifth place is too far away for a trade.
    private static readonly Position[] Five = [At(100), At(110), At(120), At(130), At(900)];

    private static Position At(int cells) => new Cell(cells, 0).Center;

    private static NeighborChoice Lucky(int luck, bool isSecret = true) => new(Rome, Luck: (ulong)luck, IsSecret: isSecret);

    private static IReadOnlyList<int> Seats(params NeighborChoice[] neighbors) => NeighborSeats.Of([.. neighbors], Home, Five);

    [Fact]
    public void Without_luck_each_neighbor_takes_the_first_free_place_as_in_an_old_game() =>
        Assert.Equal([1, 3, 2], Seats(Rome, new(Rome, Place: 3), Rome));

    [Fact]
    public void Luck_uses_each_near_place_and_a_far_one_only_when_no_other_is_free()
    {
        Assert.Equal([1, 2, 3, 4], Enumerable.Range(1, 60).Select(luck => Seats(Lucky(luck))[0]).Distinct().Order());
        Assert.All(Enumerable.Range(1, 20), luck => Assert.Equal(5, Seats([.. Enumerable.Range(0, 5).Select(at => Lucky((luck * 10) + at))])[4]));
    }

    // Else the third neighbor of Alexandria would always live on the same place, and no secret would be left.
    [Fact]
    public void Chance_also_chooses_among_the_far_places()
    {
        Position[] places = [At(100), At(300), At(400), At(500)];
        Assert.Equal([2, 3, 4], Enumerable.Range(1, 40).Select(luck => NeighborSeats.Of([new(Rome, Place: 1), Lucky(luck)], Home, places)[1]).Distinct().Order());
    }

    [Fact]
    public void Two_neighbors_never_have_one_place()
    {
        for (var luck = 1; luck <= 40; luck++)
        {
            var seats = Seats(new(Rome, Place: 2), Lucky(luck), new(Rome, Place: 2), Lucky(luck, false), Lucky(luck + 1));
            Assert.Equal(5, seats.Distinct().Count());
            Assert.Equal(2, seats[0]);
        }
    }

    // Else a player could find a secret place with a look at the others.
    [Fact]
    public void A_secret_neighbor_never_moves_one_that_the_player_sees()
    {
        for (var luck = 1; luck <= 40; luck++)
        {
            var alone = Seats(Lucky(7, false), new(Rome, Place: 2));
            var after = Seats(Lucky(7, false), new(Rome, Place: 2), Lucky(luck), Lucky(luck + 40));
            Assert.Equal(alone, after.Take(2));
            Assert.Equal(alone, Seats(Lucky(luck), Lucky(7, false), new(Rome, Place: 2)).Skip(1));
        }
    }

    [Fact]
    public void A_place_that_the_land_does_not_have_is_left_to_chance_and_a_land_with_no_room_leaves_out_the_last_ones()
    {
        Assert.InRange(NeighborSeats.Of([new NeighborChoice(Rome, Place: 4, Luck: 3)], Home, Five[..2]).Single(), 1, 2);
        Assert.Equal(2, NeighborSeats.Of([Lucky(1), Lucky(2), new(Rome, Place: 1)], Home, Five[..2]).Count);
        Assert.Empty(NeighborSeats.Of([Lucky(1)], Home, []));
    }

    [Fact]
    public void In_ten_games_on_a_real_place_the_neighbor_does_not_always_live_in_the_same_place()
    {
        var latium = GameChoices.At("latium");
        Position[] all = [.. Middles(latium with { Neighbors = [Rome, Rome, Rome, Rome, Rome] })];
        Position[] ten = [.. Enumerable.Range(1, 10).AsParallel().Select(luck => Middles(latium with { Neighbors = [Lucky(luck)] }).Single())];
        Assert.InRange(ten.Distinct().Count(), 3, 5);
        Assert.All(ten, place => Assert.Contains(place, all));
        Assert.Equal([all[2], all[0]], Middles(latium with { Neighbors = [new(Rome, Place: 3), Rome] }));
    }

    private static IEnumerable<Position> Middles(GameChoices choices) => NewGame.Create(choices, []).All<City>().Select(item => item.Component.Middle);
}
