using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests;

public sealed class GameChoicesTests
{
    private static readonly GameChoices Latium = GameChoices.At("latium") with { People = Civilization.Egypt, Neighbors = [Civilization.Rome] };

    [Fact, Trait("Time", "Long")]
    public void The_world_follows_each_choice()
    {
        var world = NewGame.Create(Latium, []);
        Assert.Equal(NewGame.Create(GameChoices.At("latium"), []).All<Land>()[0].Component.Start, world.All<Land>()[0].Component.Start);
        Assert.Equal(Civilization.Egypt, Culture.Of(world));
        Assert.Equal(Civilization.Rome, Culture.Of(world, world.All<City>().Single().Entity.Id));
        Assert.Empty(NewGame.Create(Latium with { Neighbors = [] }, []).All<City>());
    }

    [Fact, Trait("Time", "Long")]
    public void Each_neighbor_has_its_own_skill_and_character()
    {
        NeighborChoice[] neighbors = [new(Civilization.Rome, RivalSkill.Easy, Trait.Patient), Civilization.Egypt, new(Civilization.Rome, RivalSkill.VeryHard, Trait.Proud)];
        var world = NewGame.Create(Latium with { Neighbors = [.. neighbors] }, []);
        var usual = NewGame.Create(Latium with { Neighbors = [Civilization.Rome, Civilization.Egypt, Civilization.Rome] }, []);
        int[] cities = [.. world.All<City>().Select(item => item.Entity.Id)];
        Assert.Equal([RivalSkill.Easy, RivalSkill.Normal, RivalSkill.VeryHard], cities.Select(city => world.Get<Leadership>(new(city)).Skill));
        Assert.Equal(cities.Zip(neighbors, (city, neighbor) => Character.Of(usual, city).With(neighbor.Trait)), cities.Select(city => Character.Of(world, city)));
    }

    [Fact, Trait("Time", "Long")]
    public void The_same_choices_give_the_same_world_and_another_number_gives_another_one()
    {
        var world = NewGame.Create(Latium, []);
        Assert.Equal(world.StateHash(), NewGame.Create(Latium with { }, []).StateHash());

        // On a real place, the number is only the luck. The land stays.
        var other = NewGame.Create(Latium with { Number = 7 }, []);
        Assert.NotEqual(world.Random.State, other.Random.State);
        Assert.Equal(world.All<Land>()[0].Component.Start, other.All<Land>()[0].Component.Start);
    }

    [Theory]
    [InlineData("latium", "latium")]
    [InlineData("", "12")]
    public void A_save_keeps_the_choices_and_its_header_names_them(string place, string land)
    {
        var choices = Latium with { Place = place, Number = 12 };
        var file = SaveFile.Write(NewGame.Create(choices, []), new SaveHeader(), []);
        Assert.Equal(choices, GameChoices.Of(SaveFile.Read(file, [])));
        var header = SaveFile.ReadHeader(new MemoryStream(file)).Header;
        Assert.Equal((land, "Egypt"), (header.Land, header.Civilization));
    }
}
