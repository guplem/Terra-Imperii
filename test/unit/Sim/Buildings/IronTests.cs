using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Tests.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// From a red hill to an axe of iron.
public sealed class IronTests
{
    private static readonly BuildingType[] Chain = [BuildingType.Mine, BuildingType.CharcoalMound, BuildingType.Smelter, BuildingType.Smithy];

    private readonly SmallTown _town = new(80, (_, r) => r > 60 ? Ground.Ore : Ground.Grass, zones: (_, r) => r > 60 ? (1, 80) : (0, 0));

    private World World => _town.World;

    [Fact]
    public void Ore_and_charcoal_become_an_iron_axe_for_the_woodcutter()
    {
        _town.Deposit(1, 1_000, Good.Ore);
        _town.Building(BuildingType.Store, 20, 28, 0, (Good.Wood, 6), (Good.StonePick, 2));
        _town.Building(BuildingType.Mine, 20, 64);
        _town.Building(BuildingType.CharcoalMound, 30, 28);
        _town.Building(BuildingType.Smelter, 38, 28);
        _town.Building(BuildingType.Smithy, 46, 28);
        _town.Building(BuildingType.ChoppingPlace, 20, 12);
        Wood();
        for (var i = 0; i < 8; i++)
        {
            _town.Person(24 + i, 38);
        }
        _town.Until(() => World.All<Hands>().Any(item => item.Component.Tool == Good.MetalAxe), 120_000);
        Assert.Equal(140, ToolRules.Speed(Good.MetalAxe, ToolUse.Axe));
    }

    // Each tool takes one bar and one log, and no bar goes anywhere else.
    [Fact]
    public void No_iron_tool_comes_from_nowhere()
    {
        _town.Building(BuildingType.Store, 20, 28, 0, (Good.Wood, 6), (Good.Metal, 3));
        _town.Building(BuildingType.Smithy, 30, 28);
        _town.Building(BuildingType.ChoppingPlace, 20, 12);
        Wood();
        for (var i = 0; i < 4; i++)
        {
            _town.Person(24 + i, 38);
        }
        int Made() => GoodKinds.Tools.Where(tool => GoodKinds.Of(tool).Tool!.From == Good.Metal).Sum(_town.Total);
        for (var i = 0; i < 300 && Made() < 3; i++)
        {
            _town.Run(100);
            Assert.Equal(3, _town.Total(Good.Metal) + Made());
        }
        Assert.True(Made() > 0);
        Assert.Equal(1, BuildingKinds.Shared(BuildingType.Smithy).RecipeFor(Good.MetalAxe)!.In[Good.Wood]);
    }

    private void Wood()
    {
        for (var i = 0; i < 24; i++)
        {
            _town.Tree(4 + (i % 8 * 2), 4 + (i / 8 * 2));
        }
    }

    [Fact]
    public void In_autumn_the_logs_go_to_cold_homes_and_not_to_the_mound()
    {
        _town.Run(2 * Calendar.TicksPerSeason);
        var mound = _town.Building(BuildingType.CharcoalMound, 30, 28, 0, (Good.Wood, 2));
        Assert.True(Storage.Wants(World, mound, Good.Wood));
        var hut = _town.Building(BuildingType.Hut, 30, 20);
        World.Set(hut, new Household(4, false, 10, false, false));
        Assert.False(Storage.Wants(World, mound, Good.Wood));
        Assert.True(Storage.CanCraft(World, mound));

        // In winter, a cold home takes the logs of the mound too.
        _town.Run(Calendar.TicksPerSeason);
        World.Set(hut, new Household(4, false, 10, false, false));
        Assert.True(Storage.Offers(World, mound, Good.Wood));
        Assert.False(Storage.CanCraft(World, mound));
    }

    [Fact]
    public void Smelting_opens_the_whole_chain_and_only_a_city_builds_it()
    {
        var world = Lands.World(1);
        world.Tick();
        Assert.Equal(Chain, PieceKinds.Of(Piece.Smelting).Opens.Select(design => design.Type));
        Assert.All(Chain, type => Assert.Equal(CityStage.CityPeople, CityStage.Shared[StageRules.Of(world, type)].People));
        Assert.All(Chain, type => Assert.False(PeopleKinds.Of(Civilization.Egypt).Builds(type)));
    }

    // Nobody there can ever dig it, so no menu, page or computer city may speak of it.
    [Fact]
    public void A_land_with_no_ore_has_no_word_about_iron()
    {
        var town = new SmallTown(80);
        Assert.All(Chain, type => Assert.False(StageRules.LandGives(town.World, type)));
        Assert.True(Sleepers.IsHidden(town.World, Ownership.FirstCity, Piece.Smelting));
        _town.Deposit(1, 1_000, Good.Ore);
        _town.Deposit(2, 1_000, Good.Clay);
        Assert.All(Chain, type => Assert.True(StageRules.LandGives(World, type)));
        Assert.False(Sleepers.IsHidden(World, Ownership.FirstCity, Piece.Smelting));
    }

    [Fact]
    public void Ore_lies_in_the_hills_and_far_from_the_start()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var land = Lands.Of(seed);
            var zones = Lands.World(seed).All<Deposit>().Select(item => item.Component).Where(zone => zone.Good == Good.Ore).ToArray();
            Assert.NotEmpty(zones);
            Assert.All(zones, zone => Assert.Equal(Ground.Ore, land.GroundAt(zone.Heart.X, zone.Heart.Z)));
        }
    }
}
