using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

/// <summary>The row "Location" on the card of each neighbor.</summary>
public sealed class NeighborHomeTests
{
    private const string Unknown = GameSetup.UnknownHome;
    private const string Known = GameSetup.KnownHome;

    private static GameSetup New(int neighbors, int? room = 5, string place = "latium")
    {
        var setup = new GameSetup([Civilization.Rome], _ => "");
        (setup[GameSetup.Neighbors], setup[GameSetup.Place]) = ($"{neighbors}", place);
        setup.See(room, []);
        return setup;
    }

    private static SetupChoice Row(GameSetup setup, int neighbor) => setup.Choices.Single(choice => choice.Key == GameSetup.HomeOf(neighbor));

    private static string[] Homes(GameSetup setup) => [.. Enumerable.Range(0, setup.NeighborCount).Select(neighbor => setup.Now(Row(setup, neighbor)))];

    private static string[] Around(GameSetup setup, int neighbor)
    {
        List<string> all = [];
        do
        {
            setup.Turn(Row(setup, neighbor), 1);
            all.Add(setup.Now(Row(setup, neighbor)));
        }
        while (all[^1] != Unknown);
        return [.. all];
    }

    [Fact]
    public void A_new_player_gets_a_secret_neighbor_and_a_real_place_has_other_luck_in_each_game()
    {
        var setup = New(1);
        var first = Assert.Single(setup.Choose(12, 3).Neighbors);
        Assert.Equal((true, 0), (first.IsSecret, first.Place));
        Assert.NotEqual(0UL, first.Luck);
        Assert.Equal(first, setup.Choose(99, 3).Neighbors[0]);
        Assert.NotEqual(first.Luck, setup.Choose(12, 4).Neighbors[0].Luck);

        // The number of a new land decides all of it.
        setup[GameSetup.Place] = GameSetup.NewLand;
        Assert.Equal(setup.Choose(12, 3).Neighbors[0], setup.Choose(12, 4).Neighbors[0]);
    }

    // Else a player looks at "known", goes back to "unknown" and has no secret any more.
    [Fact]
    public void The_known_place_does_not_tell_the_unknown_one()
    {
        var setup = New(1);
        var secret = setup.Choose(1, 2).Neighbors[0];
        setup[GameSetup.HomeOf(0)] = Known;
        var known = setup.Choose(1, 2).Neighbors[0];
        Assert.False(known.IsSecret);
        Assert.NotEqual(secret.Luck, known.Luck);
    }

    [Theory]
    [InlineData(5, 7)]
    [InlineData(2, 4)]
    [InlineData(null, 2)]
    public void The_player_goes_around_the_places_that_the_land_has(int? room, int options)
    {
        string[] all = [Known, "1", "2", "3", "4", "5"];
        Assert.Equal([.. all.Take(options - 1), Unknown], Around(New(1, room), 0));
    }

    [Fact]
    public void A_number_that_another_land_does_not_have_counts_there_as_known_and_comes_back()
    {
        var setup = New(1);
        setup[GameSetup.HomeOf(0)] = "4";
        Assert.Equal(4, setup.Choose(1, 2).Neighbors[0].Place);
        setup.See(2, []);
        Assert.Equal([Known], Homes(setup));
        setup.See(null, []);
        Assert.Equal(["4"], Homes(setup));
    }

    [Fact]
    public void Two_neighbors_change_places_and_a_number_on_the_way_changes_nobody()
    {
        var setup = New(3);
        setup.Settle(0, 1);
        setup.Settle(1, 2);
        Assert.Equal(["1", "2", Unknown], Homes(setup));

        // From 1 over 2 to 3.
        setup.Turn(Row(setup, 0), 1);
        Assert.Equal(["2", "1", Unknown], Homes(setup));
        setup.Turn(Row(setup, 0), 1);
        Assert.Equal(["3", "2", Unknown], Homes(setup));
    }

    [Fact]
    public void A_neighbor_that_makes_room_goes_only_where_the_player_sees_that_it_is_free()
    {
        var setup = New(3);
        setup.Settle(0, 3);

        // The second one is a secret. Its place must not decide where the first one goes.
        setup.Settle(1, 3);
        Assert.Equal(["1", "3", Unknown], Homes(setup));

        // The map shows the third one on place 2, so the two can change.
        setup[GameSetup.HomeOf(2)] = Known;
        setup.See(5, [1, 3, 2]);
        setup.Settle(2, 3);
        Assert.Equal(["1", "2", "3"], Homes(setup));
    }

    [Fact]
    public void Five_neighbors_on_five_places_still_change()
    {
        var setup = New(5);
        for (var neighbor = 0; neighbor < 5; neighbor++)
        {
            setup.Settle(neighbor, neighbor + 1);
        }
        setup.Settle(4, 1);
        Assert.Equal(["5", "2", "3", "4", "1"], Homes(setup));
    }

    [Fact]
    public void A_click_on_the_map_moves_the_neighbor_that_the_player_set_last_and_never_a_secret_one()
    {
        var setup = New(3);
        Assert.Null(setup.Mover);
        setup.Settle(1, 2);
        setup.Settle(2, 3);
        Assert.Equal(2, setup.Mover);
        setup.Turn(Row(setup, 2), -4);
        Assert.Equal((Unknown, 1), (Homes(setup)[2], setup.Mover));
        setup.Remove(0);
        Assert.Equal(0, setup.Mover);
    }

    // The tip of a row says that a click moves its neighbor, so the row that the player reads must count.
    [Fact]
    public void A_click_on_the_map_moves_the_neighbor_whose_row_the_player_reads()
    {
        var setup = New(3);
        setup.Settle(0, 1);
        setup.Settle(1, 2);
        Assert.True(setup.Read(Row(setup, 0)));
        Assert.Equal(0, setup.Mover);
        Assert.False(setup.Read(Row(setup, 0)));

        // Nobody may move a secret one, and another row says nothing about a move.
        Assert.False(setup.Read(Row(setup, 2)));
        Assert.False(setup.Read(setup.Of(1).First()));
        setup.MoveTo(4);
        Assert.Equal(["4", "2", Unknown], Homes(setup));
    }

    [Fact]
    public void A_click_moves_a_known_neighbor_too_and_a_click_on_its_own_place_changes_nothing()
    {
        var setup = New(2);
        setup.MoveTo(4);
        Assert.Equal([Unknown, Unknown], Homes(setup));
        setup[GameSetup.HomeOf(1)] = Known;
        setup.See(5, [null, 3]);
        Assert.Equal(1, setup.Mover);
        setup.MoveTo(3);
        Assert.Equal([Unknown, Known], Homes(setup));
        setup.MoveTo(4);
        Assert.Equal([Unknown, "4"], Homes(setup));
    }

    // The tip said only that this neighbor moves, so the other one must not go back.
    [Fact]
    public void Each_click_begins_with_the_places_that_the_player_sees()
    {
        var setup = New(2);
        setup.Settle(0, 1);
        setup.Settle(1, 2);
        setup.MoveTo(1);
        Assert.Equal(["2", "1"], Homes(setup));
        setup.MoveTo(4);
        Assert.Equal(["2", "4"], Homes(setup));
        setup.Turn(Row(setup, 1), 1);
        Assert.Equal(["2", "5"], Homes(setup));

        // From 2 over 1 and 3 to 4.
        var three = New(3);
        foreach (var (neighbor, number) in (List<(int, int)>)[(0, 1), (2, 3), (1, 2)])
        {
            three.Settle(neighbor, number);
        }
        string[] homes = [.. ((int[])[1, 3, 4]).Select(number =>
        {
            three.MoveTo(number);
            return string.Join(',', Homes(three));
        })];
        Assert.Equal(["2,1,3", "2,3,1", "2,4,1"], homes);
    }

    [Fact]
    public void An_exchange_never_gives_a_number_that_this_land_does_not_have()
    {
        var setup = New(2);
        setup.Settle(0, 5);
        setup.Settle(1, 1);

        // Place 5 is not here, so chance gave the first one place 2.
        setup.See(2, [2, 1]);
        setup.Settle(0, 1);
        Assert.Equal(["1", "2"], Homes(setup));
    }

    [Fact]
    public void Another_land_ends_the_way_of_the_arrows()
    {
        var setup = New(2);
        setup.Settle(1, 2);
        setup.See(5, [4, 2], GameChoices.Land(1));
        setup[GameSetup.HomeOf(0)] = Known;
        setup.Turn(Row(setup, 0), 1);
        setup.See(5, [1, 2], GameChoices.Land(2));

        // The first one lives on place 1 here. Place 4 was its home on the other land.
        setup.Turn(Row(setup, 0), 1);
        Assert.Equal(["2", "1"], Homes(setup));
    }

    // The tip names only the one that moves, so a neighbor whose first wish becomes free must stay.
    [Fact, Trait("Time", "Long")]
    public void A_known_neighbor_stays_when_another_one_leaves_a_better_place()
    {
        var land = LandPreview.Of(GameChoices.At("latium"));
        for (ulong luck = 1; luck <= 40; luck++)
        {
            var setup = New(2);
            void See() => setup.See(5, land.SeenOf(setup.Choose(1, luck).Neighbors), setup.Choose(1, luck));
            setup.Settle(1, 1);
            See();
            setup[GameSetup.HomeOf(0)] = Known;
            See();
            var before = setup.Seen[0];
            foreach (var number in Enumerable.Range(2, 4).Where(number => number != before))
            {
                setup.Settle(1, number);
                See();
                Assert.Equal([before, number], setup.Seen);
            }

            // The other one takes its place, and then goes away again. Chance gave the first one another place, and it stays there.
            setup.Settle(1, before!.Value);
            See();
            var after = setup.Seen[0];
            Assert.NotEqual(before, after);
            setup.Settle(1, Enumerable.Range(1, 5).First(number => number != before && number != after));
            See();
            Assert.Equal(after, setup.Seen[0]);

            // Another land has other places.
            setup[GameSetup.Place] = "naples";
            Assert.Equal(0, setup.Choose(1, luck).Neighbors[0].Place);
        }
    }

    // Else two cards say the same place on the next land.
    [Fact]
    public void An_exchange_never_gives_the_number_of_a_neighbor_with_no_room_here()
    {
        foreach (var click in (int[])[1, 2])
        {
            foreach (var mover in (int[])[0, 1])
            {
                foreach (var first in (string[])["5", Known])
                {
                    var setup = New(4);
                    foreach (var (neighbor, number) in ((int[])[5, 4, 2, 1]).Index())
                    {
                        setup.Settle(neighbor, number);
                    }
                    setup[GameSetup.HomeOf(0)] = first;
                    setup.See(2, [2, 1]);
                    setup.Settle(mover, click);
                    setup.See(2, mover == 0 ? [click, 3 - click] : [3 - click, click]);
                    setup.Settle(1 - mover, click);
                    setup.See(5, []);
                    var numbers = Homes(setup).Where(home => home != Known).ToArray();
                    Assert.Equal(numbers.Distinct(), numbers);
                }
            }
        }
    }

    [Fact]
    public void A_neighbor_with_no_room_on_this_land_does_not_move()
    {
        var setup = New(3);
        setup.Settle(0, 2);
        setup.Settle(2, 1);
        setup.See(2, [2, 1]);
        Assert.Equal(0, setup.Mover);
        Assert.False(setup.Read(Row(setup, 2)));
        setup[GameSetup.HomeOf(0)] = Unknown;
        Assert.Null(setup.Mover);
    }

    [Fact]
    public void The_others_keep_their_place_and_their_luck_when_a_neighbor_goes()
    {
        var setup = New(4);
        setup[GameSetup.HomeOf(1)] = Known;
        setup.Settle(2, 3);
        var before = setup.Choose(1, 2).Neighbors;
        setup.Remove(0);
        Assert.Equal(before.Skip(1), setup.Choose(1, 2).Neighbors);
        setup.Add();
        Assert.Equal(4, setup.Choose(1, 2).Neighbors.Select(neighbor => neighbor.Luck).Distinct().Count());
    }

    [Fact]
    public void The_next_game_remembers_known_but_no_number()
    {
        var setup = New(2);
        setup[GameSetup.HomeOf(0)] = Known;
        setup.Settle(1, 2);
        var memory = setup.Memory.ToDictionary(item => item.Key, item => item.Option);
        Assert.Equal((Known, ""), (memory[GameSetup.HomeOf(0)], memory[GameSetup.HomeOf(1)]));
    }

    [Fact]
    public void A_number_on_the_map_says_what_a_click_does()
    {
        var (setup, english, spanish) = (New(3), Texts.Load("en"), Texts.Load("es"));
        setup.Settle(0, 1);
        setup.Settle(1, 2);
        setup.See(5, [1, 2, null]);
        Assert.Equal("Neighbor 2 lives here", setup.SayOfPlace(2, english));
        Assert.Equal("Neighbor 2 and neighbor 1 swap places", setup.SayOfPlace(1, english));
        Assert.Equal("Neighbor 2 moves here", setup.SayOfPlace(4, english));
        Assert.Equal("El vecino 2 se muda aquí", setup.SayOfPlace(4, spanish));

        // Chance gives a known one another place, and that is not the old one of the other.
        setup[GameSetup.HomeOf(0)] = Known;
        Assert.Equal("Neighbor 2 moves here, and neighbor 1 goes to another place", setup.SayOfPlace(1, english));
        Assert.Equal("El vecino 2 se muda aquí y el vecino 1 se va a otro lugar", setup.SayOfPlace(1, spanish));
        setup.Remove(0);
        setup.Remove(1);
        setup.See(5, [2]);
        Assert.Equal("The neighbor moves here", setup.SayOfPlace(4, english));
    }
}
