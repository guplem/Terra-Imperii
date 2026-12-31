using Terra.Play.Achievements;
using Terra.Play.Cheats;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Cheats;
using Terra.Sim.Core;
using Xunit;

namespace Terra.Play.Tests.Cheats;

public sealed class CheatLineTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_cheat_of_the_list_reads_back_in_its_language(string language)
    {
        var list = CheatLine.List(Texts.Load(language));
        Assert.Equal(Enum.GetValues<CheatKind>(), list.Select(row => CheatLine.Read($" {row.Word.ToUpperInvariant()} ", true).Cheat));
        Assert.All(list, row => Assert.Equal(LineKind.Cheat, CheatLine.Read(row.Word, true).Kind));
        Assert.All(list, row => Assert.DoesNotContain("{", row.Does, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("madera", true, LineKind.Talk)]
    [InlineData("  ", true, LineKind.Nothing)]
    [InlineData("/trucos", true, LineKind.Help)]
    [InlineData("/cheats", true, LineKind.Help)]
    [InlineData("/wasd", true, LineKind.Unknown)]
    [InlineData("/wood", false, LineKind.NoCheats)]
    [InlineData("wood", false, LineKind.Talk)]
    public void Only_a_slash_in_a_game_with_cheats_gives_one(string line, bool isOn, LineKind kind) =>
        Assert.Equal(kind, CheatLine.Read(line, isOn).Kind);

    [Fact]
    public void All_players_read_who_used_which_cheat() =>
        Assert.Equal("Livia usó el truco /madera", CheatLine.Used(Texts.Load("es"), CheatKind.Wood, "Livia"));

    [Fact]
    public void A_new_player_has_the_cheats_off()
    {
        var setup = new GameSetup([Sim.Civilizations.Civilization.Rome], _ => "");
        Assert.Equal("off", setup[GameSetup.Cheats]);
    }

    // The same look serves a load, an old save and the save of a friend: all read the moment from the world.
    [Fact]
    public void The_profile_takes_nothing_from_after_the_first_cheat()
    {
        var world = new World(1, []);
        world.Set(world.Create(), new Earned(Achievement.FirstCamp, 5));
        world.Set(world.Create(), new Won(Branch.Welfare, 5));
        world.Set(world.Create(), new CheatedCity(Terra.Sim.Cities.Ownership.FirstCity, 10, false));
        world.Set(world.Create(), new Earned(Achievement.OwnBread, 20));
        world.Set(world.Create(), new Won(Branch.Crafts, 20));
        var profile = Rewards.ForProfile(world, [.. Rewards.Of(world)], 100, "Alba");
        Assert.NotNull(profile.Of(Achievement.FirstCamp));
        Assert.Null(profile.Of(Achievement.OwnBread));
        Assert.True(profile.Has(Branch.Welfare));
        Assert.False(profile.Has(Branch.Crafts));
    }
}
