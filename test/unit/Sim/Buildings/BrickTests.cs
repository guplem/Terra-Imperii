using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// From clay to a town with red roofs.
public sealed class BrickTests
{
    private static readonly PeopleKind Rome = PeopleKinds.Of(Civilization.Rome);

    private readonly SmallTown _town = new(80);

    private World World => _town.World;

    [Fact]
    public void A_kiln_makes_bricks_from_clay_and_fire_and_stops_when_the_city_has_enough()
    {
        var store = _town.Building(BuildingType.Store, 20, 28, 0, (Good.Clay, 80), (Good.Wood, 80));
        Assert.Equal(0, Supply.Usual(World, Ownership.FirstCity, Good.Bricks));
        _town.Building(BuildingType.Kiln, 30, 28);
        for (var i = 0; i < 4; i++)
        {
            _town.Person(24 + i, 38);
        }
        var goal = Supply.Usual(World, Ownership.FirstCity, Good.Bricks);
        Assert.Equal(2 * Rome.Of(BuildingType.Warehouse).Cost[Good.Bricks], goal);
        _town.Until(() => Pantry.Count(World, Ownership.FirstCity, Good.Bricks) >= goal, 60_000);
        Assert.Equal(SupplyLevel.Plenty, Supply.Of(World, Ownership.FirstCity, BuildingType.Kiln));
        Assert.True(_town.Stored(store, Good.Wood) < 80);
        _town.Run(10_000);
        Assert.InRange(_town.Total(Good.Bricks), goal, goal + 8);
    }

    [Fact]
    public void A_site_that_waits_for_bricks_makes_the_kiln_urgent()
    {
        _town.Building(BuildingType.Kiln, 30, 28);
        Assert.Equal(SupplyLevel.Fine, Supply.Of(World, Ownership.FirstCity, BuildingType.Kiln));
        _town.Site(BuildingType.BrickHouse, 40, 28);
        Assert.Equal(SupplyLevel.Low, Supply.Of(World, Ownership.FirstCity, BuildingType.Kiln));
    }

    // Two families have eight beds, and all of them eat there.
    [Fact]
    public void Two_families_live_in_one_house_of_brick()
    {
        var house = _town.Building(BuildingType.BrickHouse, 30, 20, 0, (Good.Bread, 16));
        _town.Building(BuildingType.Store, 20, 28, 0, (Good.Bread, 80), (Good.Wood, 60));
        _town.Building(BuildingType.DugWell, 40, 30, 0, (Good.Water, 8));
        for (var i = 0; i < 2; i++)
        {
            var parents = _town.Couple(20 + (i * 4), 30);
            _town.Child(20 + (i * 4), 31, 4, parents);
            _town.Child(21 + (i * 4), 31, 6, parents);
        }
        _town.Run(1);
        Assert.Equal(8, World.Get<Household>(house).People);
        _town.Run(2 * Calendar.TicksPerDay);
        Assert.Equal((8, 8), (World.All<Needs>().Count, World.Get<Household>(house).People));
        Assert.All(World.All<Needs>(), item => Assert.True(item.Component.Food > 0));
    }

    // Its price is brick, so nothing opens before the first kiln, and all of them open together.
    [Fact]
    public void Fired_bricks_open_the_kiln_and_all_that_is_of_brick()
    {
        BuildingType[] all = [BuildingType.Kiln, BuildingType.BrickHouse, BuildingType.Warehouse, BuildingType.EstateFarm];
        var world = World.Copy(GameRules.Systems());
        world.Tick();
        Assert.All(all, type => Assert.Equal(Piece.Bricks, KnowledgeRules.Lacks(world, type)!.Piece));
        KnowledgeRules.Teach(world, [Piece.Bricks]);
        Assert.All(all, type => Assert.Equal(Refusal.None, KnowledgeRules.Check(world, type, Ownership.FirstCity)));
    }

    // The pulley hangs over the lined well, so its gain counts one time.
    [Fact]
    public void The_pulley_is_in_the_lined_well_and_never_counts_twice()
    {
        var world = World.Copy(GameRules.Systems());
        world.Tick();
        Assert.Equal(Refusal.NotKnown, KnowledgeRules.Check(world, BuildingType.Well, Ownership.FirstCity));
        Assert.Equal(Refusal.None, KnowledgeRules.Check(world, BuildingType.DugWell, Ownership.FirstCity));
        KnowledgeRules.Teach(world, [Piece.WellPulley]);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(world, BuildingType.Well, Ownership.FirstCity));
        Assert.Equal(100, Gains.Percent(world, Ownership.FirstCity, Gain.Water));
        var (before, now) = (BuildingKinds.Shared(BuildingType.Well).Recipe!, Rome.Of(BuildingType.Well).Recipe!);
        Assert.InRange(before.Work * 100 / now.Work, 129, 131);

        // Egypt builds its own well from the start, and the pulley of a friend still helps there.
        Culture.Settle(world, Civilization.Egypt);
        Assert.Equal((Refusal.None, 130), (KnowledgeRules.Check(world, BuildingType.Well, Ownership.FirstCity), Gains.Percent(world, Ownership.FirstCity, Gain.Water)));
    }

    // Old saves have dug wells that lost the gain of the pulley. Only the kitchens use water, so nobody feels a sudden lack.
    [Fact]
    public void One_dug_well_with_no_pulley_still_gives_water_to_two_kitchens_with_every_gain()
    {
        var gains = 100 + PieceKinds.All.Where(piece => piece.Gain == Gain.Bread).Sum(piece => piece.Percent);
        var draw = BuildingKinds.Shared(BuildingType.DugWell).Recipe!;
        Assert.All((BuildingType[])[BuildingType.Oven, BuildingType.Bakery], type =>
        {
            var bake = Rome.Of(type).Recipe!;
            Assert.True(draw.Work * 2 * bake.In[Good.Water] * gains < bake.Work * 100 * draw.Amount);
        });
    }

    // A village must not store the clay of a kiln that it cannot build.
    [Fact]
    public void A_city_keeps_goods_only_for_the_buildings_of_its_open_stages()
    {
        Assert.Equal((8, 12), (Rome.MostCost(Good.Clay, 0), Rome.MostCost(Good.Clay, 1)));
        Assert.Equal((0, 16, 24), (Rome.MostCost(Good.Bricks, 0), Rome.MostCost(Good.Bricks, 1), Rome.MostCost(Good.Bricks, 2)));
    }

    [Fact]
    public void An_estate_takes_over_the_field_of_the_farmhouse_and_grows_it()
    {
        _town.Know(BuildingType.EstateFarm);
        var old = Construction.Found(World, new Building(BuildingType.Farm, 30, 30, 0), true);
        Farms.AddField(World, old, Farms.Suggest(World, World.Get<Building>(old), 80));
        var before = World.Get<Field>(old).Cells;
        Assert.Equal(80, before.Count);
        _town.Building(BuildingType.Store, 8, 60, 0, (Good.Wood, 40), (Good.Bricks, 30));
        for (var i = 0; i < 4; i++)
        {
            _town.Person(10 + i, 56);
        }
        _town.Order(new Replace(old.Id, BuildingType.EstateFarm));
        Assert.Empty(World.All<RefusedOrder>());
        _town.Until(() => !World.Has<Building>(old), 40_000);
        var farm = World.All<Building>().Single(item => item.Component.Type == BuildingType.EstateFarm).Entity;
        var after = World.Get<Field>(farm).Cells;
        Assert.Equal(120, after.Count);
        Assert.Subset(after.ToHashSet(), before.ToHashSet());
    }
}
