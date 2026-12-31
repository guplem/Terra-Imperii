using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Keys;

/// <summary>Before, each building had its own key. Now a key belongs to a cell of the menu, and a player keeps what they chose.</summary>
public sealed class OldKeysTests
{
    private static KeyChoice Read(params (string Name, string Key)[] file) => KeyChoice.Read(name => file.FirstOrDefault(row => row.Name == name).Key ?? "");

    private static KeyAction Of(BuildingType type) => KeyActions.Of(type)!;

    [Fact]
    public void A_cell_takes_the_key_that_the_player_gave_to_its_building()
    {
        var choice = Read(("Farm", "J"));
        Assert.Equal(("J", "J", "W"), (choice[Of(BuildingType.Farm)], choice[Of(BuildingType.FieldChest)], choice[Of(BuildingType.GatherersCamp)]));
        Assert.Empty(choice.Lost);
        Assert.Equal("P", Read(("NextPage", "P"))[KeyActions.NextMenuType]);
    }

    [Fact]
    public void The_new_key_of_the_achievements_takes_no_key_from_the_player()
    {
        var first = KeyActions.Achievements.Key;
        Assert.Equal(first, Read(("Hut", "N"))[KeyActions.Achievements]);
        var choice = Read(("Neighbors", first));
        Assert.Equal((first, KeyActions.Neighbors.Key), (choice[KeyActions.Neighbors], choice[KeyActions.Achievements]));
        Assert.Empty(choice.Lost);
    }

    // The page of the neighbors had the key Q, and all buildings on Q went to N. The other cells on Q go there too.
    [Fact]
    public void A_swap_of_before_stays_whole()
    {
        var choice = Read(("Neighbors", "Q"), ("Hut", "N"), ("TimberHouse", "N"));
        Assert.Equal(("Q", "N", "N"), (choice[KeyActions.Neighbors], choice[Of(BuildingType.Hut)], choice[Of(BuildingType.FieldChest)]));
        Assert.DoesNotContain("building.Hut", choice.Lost);
        Assert.Contains("building.FieldChest", choice.Lost);
    }

    [Fact]
    public void The_new_key_of_the_stages_takes_no_key_from_the_player()
    {
        var choice = Read(("Neighbors", KeyActions.NextStage.Key), ("TakeControl", "N"), ("ChangeEffort", "N"));
        Assert.Equal((KeyActions.NextStage.Key, "N"), (choice[KeyActions.Neighbors], choice[KeyActions.NextStage]));
        Assert.Empty(choice.Lost);
    }

    // The new key gives way, and no other key moves. T is free in the menu of before, so many players can have it.
    [Fact]
    public void The_new_key_of_the_stages_moves_no_key_that_the_player_left()
    {
        var choice = Read(("Hut", KeyActions.NextStage.Key));
        Assert.Equal(KeyActions.NextStage.Key, choice[Of(BuildingType.Hut)]);
        Assert.DoesNotContain(KeyActions.All, action => action != Of(BuildingType.Hut) && action != KeyActions.NextStage && choice[action] != action.Key);
        Assert.DoesNotContain(KeyActions.All, action => action.Meets(KeyActions.NextStage) && choice[action] == choice[KeyActions.NextStage]);
        Assert.Empty(choice.Lost);
    }

    // The keys of the player stand in the way of each other here, so the cells swap. The key of the stages is new, and it moves nobody.
    [Theory]
    [InlineData("Hut=T Well=S Quarry=E", "ClayPit Granary")]
    [InlineData("Hut=T Quarry=Q TimberHouse=S", "TimberHouse ChoppingPlace WoodCamp")]
    [InlineData("Quarry=Q TimberHouse=S", "ChoppingPlace WoodCamp Granary")]
    public void A_swap_of_the_cells_moves_only_its_own_and_names_them(string file, string moved)
    {
        (string Name, string Key)[] rows = [.. file.Split(' ').Select(row => (row.Split('=')[0], row.Split('=')[1]))];
        var choice = Read(rows);
        Assert.Equal(moved.Split(' ').Select(name => $"building.{name}").Order(), choice.Lost.Order());
        Assert.Equal(rows[0].Key, choice[Of(Enum.Parse<BuildingType>(rows[0].Name))]);
        Assert.Equal("Q", choice[Of(BuildingType.Farm)]);
        Assert.DoesNotContain(KeyActions.All, action => KeyActions.All.Any(other => action.Meets(other) && choice[action] == choice[other]));
    }

    // The two stand in one cell now, so only one of the keys can stay.
    [Fact]
    public void A_key_that_cannot_stay_has_a_name_for_the_player()
    {
        var choice = Read(("Hut", "J"), ("TimberHouse", "G"));
        Assert.Equal("J", choice[Of(BuildingType.TimberHouse)]);
        Assert.Equal(["building.TimberHouse"], choice.Lost);

        // The file is new now, so the game says it only once.
        Dictionary<string, string> file = new() { ["Hut"] = "J", ["TimberHouse"] = "G" };
        choice.Write((name, key) => file[name] = key);
        var again = KeyChoice.Read(name => file.GetValueOrDefault(name, ""));
        Assert.Empty(again.Lost);
        Assert.Equal("J", again[Of(BuildingType.Hut)]);
    }
}
