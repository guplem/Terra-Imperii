using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// More neighbors do not mean more wars. Two of them are angry and armed here, and the player meets one army at a time.
public sealed class ManyRaidTests : RaidTown
{
    private readonly int _second;

    public ManyRaidTests()
    {
        Close();
        Ground();
        _second = _town.City(55, 15, "Caere");
        _town.Building(BuildingType.Store, 53, 10, 0, (Good.Bread, 400)).For(_town, _second);
        for (var i = 0; i < 9; i++)
        {
            _town.Settler(50 + i, 20).For(_town, _second);
        }
        _town.Building(BuildingType.TrainingGround, 66, 10, 0, (Good.Spear, 4), (Good.Sword, 4)).For(_town, _second);
        Closed(_second, Ownership.FirstCity);
        Closed(_second, _city);
    }

    private void Closed(int from, int to) => World.Set(World.Create(), new Relation(from, to, RelationReasons.None, Stance.Closed, 0, LastMessage: 0));

    private bool Threatens(int city) => Raids.CanThreaten(World, city, Ownership.FirstCity);

    [Fact]
    public void While_the_soldiers_of_one_neighbor_come_no_other_one_sends_an_army()
    {
        Assert.Equal((true, true), (Threatens(_city), Threatens(_second)));
        Raids.Plan(World, _city, Ownership.FirstCity, _wrong.Id);
        Assert.False(Threatens(_second));

        // Its last words were on the way already. The player still does not get two armies.
        Raids.Plan(World, _second, Ownership.FirstCity, _wrong.Id);
        Assert.Equal(_city, Raid!.City);
    }

    [Fact]
    public void Only_one_neighbor_threatens_at_a_time()
    {
        World.Set(Ownership.All<Citizens.Citizen>(World, _city)[0].Entity, new Journey(Ownership.FirstCity, Purpose.ThreatenForHarm, _wrong.Id, Stage.Go, 0, Load.None, Load.None));
        Assert.False(Threatens(_second));
    }

    [Fact]
    public void After_a_fight_the_player_has_peace_from_all_neighbors()
    {
        Relations.Remember(World, _city, Ownership.FirstCity, RelationPart.Fear, RelationCause.War, 16, 35);
        Assert.False(Threatens(_second));
    }

    [Fact]
    public void A_city_that_died_out_in_its_raid_gives_no_peace_from_the_others()
    {
        Raids.Plan(World, _city, Ownership.FirstCity, _wrong.Id);
        foreach (var (person, _) in Ownership.All<Citizens.Citizen>(World, _city))
        {
            World.Destroy(person);
        }
        var (entity, raid) = Assert.Single(World.All<Raid>());
        Raids.End(World, entity, raid with { Stage = RaidStage.March }, false);
        Assert.True(Threatens(_second));
    }

    [Fact]
    public void No_army_goes_from_one_neighbor_to_another_one() => Assert.False(Raids.CanThreaten(World, _second, _city));
}
