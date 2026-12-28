using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Where the tools come from, how long they last, and what they bring.
public sealed class ToolMakingTests
{
    private readonly SmallTown _town = new();

    private Good InHand(Entity person) => _town.World.Get<Hands>(person).Tool;

    private Entity Worker(Entity workplace, int c, int r)
    {
        var person = _town.Person(c, r);
        _town.Order(new AssignJob(person.Id, workplace.Id));
        return person;
    }

    private (Entity Camp, Entity Cutter) Camp(params (Good, int)[] goods)
    {
        var camp = _town.Building(BuildingType.WoodCamp, 20, 20, 0, goods);
        _town.Tree(26, 26);
        _town.Tree(27, 28);
        _town.Tree(29, 26);
        return (camp, Worker(camp, 22, 25));
    }

    [Theory]
    [InlineData(Deed.Chop, Good.None, 40)]
    [InlineData(Deed.Chop, Good.StoneAxe, 100)]
    [InlineData(Deed.Chop, Good.StonePick, 40)]
    [InlineData(Deed.Sow, Good.WoodFieldTools, 70)]
    [InlineData(Deed.Harvest, Good.StoneFieldTools, 100)]
    [InlineData(Deed.Gather, Good.None, 100)]
    public void The_right_tool_and_the_better_one_work_faster(Deed deed, Good tool, int percent)
    {
        var person = _town.Person(30, 30);
        _town.World.Set(person, new Hands(Good.None, 0, tool));
        Assert.Equal(percent, ActionRules.Work(_town.World, person, new(deed, _town.Tree(31, 30).Id)));
    }

    [Fact]
    public void A_cutter_with_no_axe_in_the_city_makes_one_from_a_stone_of_the_store()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 3), (Good.Wood, 3));
        var (camp, cutter) = Camp();
        _town.Until(() => InHand(cutter) == Good.StoneAxe, 3_000);
        Assert.Equal((2, camp.Id), (_town.Stored(store, Good.Stone), _town.World.Get<Hands>(cutter).ToolHome));
        _town.Until(() => _town.World.TryGet<Doing>(cutter, out var doing) && doing.Act.Deed == Deed.Chop, 600);
    }

    [Fact]
    public void With_no_store_the_stone_comes_from_the_ground()
    {
        _town.Wild(WildType.LooseStones, 32, 22);
        var (_, cutter) = Camp();
        _town.Until(() => InHand(cutter) == Good.StoneAxe, 3_000);
        Assert.Equal((0, 1), (_town.Total(Good.Stone), _town.Total(Good.StoneAxe)));
    }

    [Fact]
    public void Two_workers_never_walk_to_the_same_stone_for_their_tools()
    {
        _town.Wild(WildType.LooseStones, 32, 22);
        _town.Wild(WildType.LooseStones, 34, 24);
        var (camp, cutter) = Camp();
        var other = Worker(camp, 23, 25);
        _town.Until(() => new[] { cutter, other }.All(person => _town.World.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.MakeTool), 200);
        Assert.NotEqual(_town.World.Get<Errand>(cutter).From, _town.World.Get<Errand>(other).From);
    }

    [Fact]
    public void A_tool_of_another_work_leaves_the_rack()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        _town.Building(BuildingType.Quarry, 14, 14, 0, (Good.StoneAxe, 2));
        _town.Carrier(store, 20, 24);
        _town.Until(() => _town.Stored(store, Good.StoneAxe) == 2, 4_000);
    }

    [Fact]
    public void With_no_material_the_bare_hands_still_cut_the_tree()
    {
        var (camp, _) = Camp();
        _town.Until(() => _town.Stored(camp, Good.Wood) > 0, 4_000);
        Assert.Equal(0, _town.Total(Good.StoneAxe));
    }

    [Fact]
    public void With_nothing_else_to_do_somebody_makes_the_first_pick_of_a_new_city()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 9), (Good.StoneAxe, 1));
        _town.Person(34, 34);
        _town.Person(35, 34);
        _town.Until(() => _town.Stored(store, Good.StoneAxe) + _town.Stored(store, Good.StonePick) == 2, 6_000);
        _town.Run(2_000);
        Assert.Equal((1, 1, 8), (_town.Stored(store, Good.StoneAxe), _town.Stored(store, Good.StonePick), _town.Total(Good.Stone)));
    }

    [Fact]
    public void Nobody_makes_an_axe_when_the_store_has_a_free_one()
    {
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 3), (Good.StoneAxe, 1));
        var (_, cutter) = Camp();
        _town.Person(32, 38);
        _town.Until(() => InHand(cutter) == Good.StoneAxe, 3_000);
        Assert.Equal((3, 1), (_town.Total(Good.Stone), _town.Total(Good.StoneAxe)));
    }

    [Fact]
    public void A_free_person_makes_an_axe_at_the_bench_and_the_cutter_gets_it()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60), (Good.Wood, 60));
        var (camp, cutter) = Camp((Good.Wood, 0));
        var helper = _town.Person(34, 26);
        var atBench = false;
        _town.Until(
            () =>
            {
                atBench |= _town.World.TryGet<Doing>(helper, out var doing) && doing.Act.Deed == Deed.Carve && doing.Act.Target == bench.Id;
                return InHand(cutter) == Good.StoneAxe;
            },
            6_000);

        // One axe stays ready in the store, and then nobody makes more.
        _town.Until(() => _town.Stored(store, Good.StoneAxe) == 1, 6_000);
        _town.Run(3_000);
        Assert.True(atBench);
        Assert.Equal((2, 2), (_town.Total(Good.StoneAxe), GoodKinds.Tools.Sum(_town.Total)));
    }

    [Fact]
    public void Somebody_has_the_job_at_the_bench_only_while_a_tool_is_missing()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60), (Good.Wood, 60));
        _ = Camp();
        var maker = _town.Person(34, 26);
        _town.Until(() => _town.World.TryGet<Job>(maker, out var job) && job.Workplace == bench.Id, 600);
        _town.Until(() => _town.Total(Good.StoneAxe) == 2, 6_000);
        _town.Until(() => HireSystem.Workers(_town.World, bench).Count == 0, 600);
        for (var i = 0; i < 20; i++)
        {
            _town.Run(100);
            Assert.Empty(HireSystem.Workers(_town.World, bench));
        }
    }

    // Else the cutter goes to the bench, the camp lacks no axe any more, the bench closes, and the cutter comes back.
    [Fact]
    public void The_bench_takes_nobody_from_another_workplace()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60), (Good.Wood, 60));
        var (camp, _) = Camp((Good.StoneAxe, 1));
        for (var i = 0; i < 2; i++)
        {
            _town.World.Set(_town.Person(23 + i, 25), new Job(camp.Id, false));
        }
        for (var i = 0; i < 60; i++)
        {
            _town.Run(10);
            Assert.Empty(HireSystem.Workers(_town.World, bench));
        }
    }

    [Fact]
    public void Who_was_sent_to_the_bench_stays_there_with_nothing_to_make()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        var maker = Worker(bench, 34, 26);
        _town.Run(3_000);
        Assert.Equal(bench.Id, _town.World.Get<Job>(maker).Workplace);
    }

    [Fact]
    public void The_player_can_ask_the_bench_for_a_number_of_tools()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60), (Good.Wood, 60));
        _town.Person(34, 26);
        _town.Order(new AskFor(bench.Id, Good.StonePick, AskForm.Once, 2));
        _town.Until(() => _town.Total(Good.StonePick) == 2 && AskRules.Of(_town.World, bench).Count == 0, 6_000);
    }

    [Fact]
    public void Always_ready_counts_the_tools_that_the_carriers_brought_to_the_store()
    {
        var bench = _town.Building(BuildingType.ToolBench, 36, 20);
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 60), (Good.Wood, 60));
        _town.Person(34, 26);
        _town.Order(new AskFor(bench.Id, Good.StonePick, AskForm.Keep, 2));
        _town.Until(() => _town.Stored(store, Good.StonePick) == 2, 6_000);
        _town.Run(3_000);
        Assert.Equal(2, _town.Total(Good.StonePick));
    }

    [Fact]
    public void Better_field_tools_arrive_alone_and_the_old_ones_go_to_the_store()
    {
        var store = _town.Building(BuildingType.Store, 30, 40, 0, (Good.StoneFieldTools, 3));
        var farm = _town.Farm(20, 20, 40);
        _town.World.Set(farm, new Stock(Amounts.Of((Good.WoodFieldTools, 3))));
        Entity[] farmers = [Worker(farm, 22, 27), Worker(farm, 23, 27), Worker(farm, 24, 27)];
        _town.Person(32, 38);
        _town.Until(() => _town.Stored(store, Good.WoodFieldTools) > 0, 20_000);
        Assert.Equal((3, 3), (_town.Total(Good.WoodFieldTools), _town.Total(Good.StoneFieldTools)));
        Assert.Equal(0, _town.Stored(store, Good.StoneFieldTools));
        Assert.Equal(3, farmers.Length);
    }

    [Fact]
    public void An_axe_breaks_after_its_days_of_work_and_not_before()
    {
        var (camp, cutter) = Camp((Good.StoneAxe, 1));
        var life = ToolRules.Life(_town.World, 0, Good.StoneAxe);
        _town.World.Set(camp, new ToolWear(Amounts.Of((Good.StoneAxe, life - 1))));
        _town.Until(() => InHand(cutter) == Good.StoneAxe, 600);
        _town.Until(() => _town.Total(Good.StoneAxe) == 0, 2_000);
        Assert.Equal(Good.None, InHand(cutter));
        Assert.InRange(_town.World.Get<ToolWear>(camp).Ticks[Good.StoneAxe], 0, 2_000);
    }

    [Fact]
    public void A_better_way_to_fix_the_head_makes_an_axe_last_longer()
    {
        _town.Run(1);
        var before = ToolRules.Life(_town.World, 0, Good.StoneAxe);
        KnowledgeRules.Teach(_town.World, [Piece.AxeHeads]);
        Assert.Equal((before * 3 / 2, before), (ToolRules.Life(_town.World, 0, Good.StoneAxe), ToolRules.Life(_town.World, 0, Good.StoneFieldTools)));
    }

    [Fact]
    public void A_digger_fetches_the_spade_for_a_long_canal_and_brings_it_back()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.WoodSpade, 1));
        for (var c = 20; c < 26; c++)
        {
            _town.Site(BuildingType.Canal, c, 40);
        }
        var digger = _town.Person(32, 38);
        _town.Until(() => InHand(digger) == Good.WoodSpade, 600);
        _town.Until(() => _town.World.All<Site>().Count == 0, 6_000);
        Assert.Equal(Good.WoodSpade, InHand(digger));
        _town.Until(() => _town.Stored(store, Good.WoodSpade) == 1, 600);
    }

    [Fact]
    public void The_first_digger_of_a_long_canal_makes_the_spade()
    {
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 5));
        for (var c = 20; c < 36; c++)
        {
            _town.Site(BuildingType.Canal, c, 40);
        }
        Entity[] diggers = [_town.Person(32, 38), _town.Person(33, 38)];
        _town.Until(() => _town.World.All<Site>().Count == 0, 9_000);
        Assert.Equal((4, 1), (_town.Total(Good.Wood), _town.Total(Good.WoodSpade)));
        Assert.Equal(2, diggers.Length);
    }

    [Fact]
    public void A_person_whom_the_player_leads_makes_an_axe_from_the_stone_in_the_hands()
    {
        var me = _town.Puppet(20, 20);
        Assert.Equal(Refusal.HandsEmpty, ActionRules.Check(_town.World, me, Act.MakeTool(Good.StoneAxe)));
        _town.World.Set(me, new Hands(Good.Stone, 2, Good.None));
        Assert.Equal(Refusal.WrongPlace, ActionRules.Check(_town.World, me, Act.MakeTool(Good.StoneFieldTools)));
        _town.Do(me, Act.MakeTool(Good.StoneAxe));
        Assert.Equal(new Hands(Good.Stone, 1, Good.StoneAxe), _town.World.Get<Hands>(me));
        Assert.Equal(Refusal.HandsFull, ActionRules.Check(_town.World, me, Act.MakeTool(Good.StonePick)));
    }
}
