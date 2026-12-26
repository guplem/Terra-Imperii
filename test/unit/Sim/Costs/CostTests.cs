using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Costs;

public sealed class CostTests
{
    private readonly SmallTown _town = new();
    private readonly Ways _ways = new();

    private World World => _town.World;

    private CostEstimate Of(BuildingType type, int c, int r) => CostEstimates.Of(World, _ways, new(type, c, r, 0));

    [Fact]
    public void A_far_place_costs_more_work_and_a_store_near_it_makes_it_cheap()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Stone, 40), (Good.Straw, 40));
        var (near, far) = (Of(BuildingType.Hut, 12, 6), Of(BuildingType.Hut, 55, 55));
        Assert.True(far.Total > near.Total * 2, $"{near.Total} and {far.Total}");
        Assert.True(far.Carry[Good.Wood] > near.Carry[Good.Wood]);
        Assert.Equal(0, near.Carry[Good.Stone]);
        _town.Building(BuildingType.Store, 50, 46, 0, (Good.Wood, 40), (Good.Straw, 40));
        Assert.True(Of(BuildingType.Hut, 55, 55).Total < far.Total / 2);
    }

    [Fact]
    public void A_good_that_nobody_has_comes_from_its_maker()
    {
        var unknown = Of(BuildingType.Well, 30, 30).Total;
        _town.Building(BuildingType.Quarry, 30, 20);
        var made = Of(BuildingType.Well, 30, 30).Total;
        Assert.True(made < unknown);
        _town.Building(BuildingType.Store, 34, 34, 0, (Good.Stone, 40));
        Assert.True(Of(BuildingType.Well, 30, 30).Total < made);
    }

    // A village begins like this: older sites wait for all the wood, and no camp stands yet.
    [Fact]
    public void A_far_place_costs_more_also_when_nobody_has_the_good()
    {
        World.Set(_town.Building(BuildingType.Hut, 8, 8), new Household(4, true, 0, false, false));
        Assert.True(Of(BuildingType.Hut, 55, 55).Carry[Good.Wood] * 2 > Of(BuildingType.Hut, 12, 6).Carry[Good.Wood] * 3);
    }

    [Fact]
    public void Goods_that_an_older_site_waits_for_do_not_count_for_a_new_one()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 8));
        var alone = Of(BuildingType.Hut, 12, 6).Total;
        var older = _town.Site(BuildingType.Hut, 20, 6);
        Assert.True(Of(BuildingType.Hut, 12, 6).Total > alone);
        Assert.Equal(CostEstimates.Of(World, _ways, World.Get<Building>(older)).Clear, CostEstimates.Left(World, _ways, older).Clear);
        Assert.True(CostEstimates.Left(World, _ways, older).Total < Of(BuildingType.Hut, 12, 6).Total);
    }

    [Fact]
    public void A_tree_on_the_place_is_work_too()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        var open = Of(BuildingType.Hut, 40, 40);
        _town.Tree(41, 41);
        var wood = Of(BuildingType.Hut, 40, 40);
        Assert.Equal(0, open.Clear);
        Assert.True(wood.Clear > 0);
    }

    [Fact]
    public void The_menu_names_the_least_work_and_a_road_costs_for_each_cell()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Stone, 40));
        var hut = Of(BuildingType.Hut, 12, 6);
        Assert.InRange(CostEstimates.Least(BuildingKinds.Of(BuildingType.Hut, default)).Total, 1, hut.Total);
        var (one, ten) = (Of(BuildingType.Road, 20, 20), CostEstimates.Of(World, _ways, new(BuildingType.Road, 20, 20, 0), copies: 10));

        // The people go from cell to cell, so ten of them cost less than ten roads.
        Assert.InRange(ten.Total, one.Total * 4, one.Total * 9);
        Assert.InRange(CostEstimates.Down(World, _ways, new(BuildingType.Hut, 12, 6, 0), 0).Total, 1, hut.Build);
    }

    [Fact]
    public void A_question_changes_nothing()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        _town.Building(BuildingType.Quarry, 30, 20);
        var site = _town.Site(BuildingType.Store, 40, 40);
        _town.Person(10, 10);
        _town.Run(50);
        var before = World.StateHash();
        foreach (var type in Enum.GetValues<BuildingType>())
        {
            Of(type, 20, 40);
        }
        CostEstimates.Left(World, _ways, site);
        Assert.Equal(before, World.StateHash());
    }

    [Fact]
    public void A_site_counts_the_work_of_its_people_and_keeps_it_when_it_is_ready()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var site = _town.Site(BuildingType.Hut, 30, 20);
        _town.Tree(31, 21);
        Construction.MarkTrees(World, site, World.Get<Building>(site).Covers);
        _town.Person(12, 18);
        _town.Run(1);
        var planned = World.Get<SiteWork>(site).Planned;
        Assert.True(planned is { Total: > 0, Clear: > 0 });

        // Halfway, some work is done and some is to go.
        _town.Until(() => World.Get<SiteWork>(site).Done.Build > 0, 20_000);
        Assert.InRange(CostEstimates.Left(World, _ways, site).Total, 1, planned.Total);
        var ticks = _town.Until(() => !World.Has<Site>(site), 20_000);
        var (done, still) = World.Get<SiteWork>(site);
        Assert.Equal(planned, still);
        Assert.True(done.Carry[Good.Wood] > 0 && done.Clear > 0 && done.Build > 0);

        // One person did all of it, so it is no more than the time that went by.
        Assert.InRange(done.Total, ticks / 2, World.Now + 20);
    }

    [Fact]
    public void Goods_on_the_way_are_not_missing_so_the_work_to_go_never_grows()
    {
        // The store has exactly the wood of the site. So a unit that counts two times would come from far away.
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 6), (Good.Straw, 6));
        _town.Person(12, 18);
        _town.Person(14, 18);
        var before = Of(BuildingType.Hut, 30, 20).Total;
        var site = _town.Site(BuildingType.Hut, 30, 20);
        _town.Run(1);
        Assert.Equal(before, World.Get<SiteWork>(site).Planned.Total);
        var last = before;
        while (World.Has<Site>(site))
        {
            var left = CostEstimates.Left(World, _ways, site).Total;
            Assert.True(left <= last + 60, $"{last} and then {left} in tick {World.Now}");
            last = Math.Min(last, left);
            _town.Run(20);
        }
    }

    [Fact]
    public void Goods_on_the_way_to_an_older_site_do_not_make_a_new_one_dear()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 16));
        _town.Site(BuildingType.Hut, 50, 50);
        for (var i = 0; i < 3; i++)
        {
            _town.Person(12 + i, 18);
        }
        var before = Of(BuildingType.Hut, 12, 20).Total;
        for (var i = 0; i < 40; i++)
        {
            _town.Run(20);
            Assert.InRange(Of(BuildingType.Hut, 12, 20).Total, 1, before + 60);
        }
    }

    [Fact]
    public void A_long_road_does_not_take_all_its_stone_from_a_store_with_two()
    {
        CostEstimate Road() => CostEstimates.Of(World, _ways, new(BuildingType.Road, 14, 14, 0), copies: 30);
        _town.Building(BuildingType.Store, 50, 50, 0, (Good.Stone, 80));
        var far = Road().Total;
        var near = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Stone, 2));
        Assert.InRange(Road().Total, far * 8 / 10, far);
        World.Set(near, new Stock(Amounts.Of((Good.Stone, 80))));
        Assert.True(Road().Total < far / 2);
    }

    [Fact]
    public void Each_other_open_site_makes_a_building_a_little_dearer()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 400));
        List<int> costs = [Of(BuildingType.Hut, 12, 20).Total];
        for (var i = 0; i < 12; i++)
        {
            _town.Site(BuildingType.Well, 4 + (i * 4), 40);
            costs.Add(Of(BuildingType.Hut, 12, 20).Total);
        }
        Assert.InRange(costs[3], costs[0] * 106 / 100, costs[0] * 112 / 100);
        Assert.InRange(costs[12], costs[3], costs[0] * 13 / 10);
        Assert.Equal(costs[12], costs[11]);
    }

    [Fact]
    public void A_place_that_nobody_can_reach_has_no_estimate()
    {
        var town = new SmallTown(ground: (c, _) => c is 30 or 31 ? Ground.Sea : Ground.Grass);
        town.Person(10, 10);
        bool CanReach(int c) => CostEstimates.CanReach(town.World, _ways, new(BuildingType.Hut, c, 20, 0));
        Assert.Equal((true, false), (CanReach(15), CanReach(45)));
        World.Set(_town.Building(BuildingType.Hut, 8, 8), new Household(4, true, 0, false, false));
        Assert.True(CostEstimates.CanReach(World, _ways, new(BuildingType.Hut, 45, 20, 0)));
    }

    [Fact]
    public void A_ready_road_forgets_its_work()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Stone, 10));
        var road = _town.Site(BuildingType.Road, 20, 20);
        _town.Person(12, 18);
        _town.Until(() => World.Has<SiteWork>(road), 5);

        // A plan for each cell of a long road stops the game for a moment, and nobody reads it.
        Assert.Equal(CostEstimate.Nothing, World.Get<SiteWork>(road).Planned);
        _town.Until(() => !World.Has<Site>(road), 5_000);
        Assert.False(World.Has<SiteWork>(road));
    }
}
