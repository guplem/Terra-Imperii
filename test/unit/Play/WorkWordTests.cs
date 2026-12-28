using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class WorkWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");
    private readonly SmallTown _town = new();
    private readonly WorkAnswers _answers = new();

    public WorkWordTests() => _town.Person(8, 12);

    private World World => _town.World;

    private static CostEstimate Cost(int wood, int stone, int build, int clear = 0) => new(Amounts.Of((Good.Wood, wood), (Good.Stone, stone)), build, clear);

    [Theory]
    [InlineData(1, "10 min", "10 min")]
    [InlineData(320, "50 min", "50 min")]
    [InlineData(375, "1 h", "1 h")]
    [InlineData(1_500, "4 h", "4 h")]
    [InlineData(9_100, "24 h", "24 h")]
    [InlineData(10_650, "2 days of work", "2 jornadas")]
    [InlineData(13_300, "2.5 days of work", "2,5 jornadas")]
    [InlineData(31_950, "6 days of work", "6 jornadas")]
    [InlineData(106_500, "20 days of work", "20 jornadas")]
    public void Work_is_the_time_of_one_person(int ticks, string english, string spanish) =>
        Assert.Equal((english, spanish), (WorkWords.Time(English, ticks), WorkWords.Time(Spanish, ticks)));

    [Fact]
    public void More_work_never_reads_as_less()
    {
        string[] order = [.. Enumerable.Range(0, 2_000).Select(i => WorkWords.Time(English, i * 20)).Distinct()];
        Assert.Equal(order.Length, Enumerable.Range(0, 2_000).Select(i => WorkWords.Time(English, i * 20)).Aggregate((Count: 0, Last: ""), (all, now) => now == all.Last ? all : (all.Count + 1, now)).Count);
    }

    [Theory]
    [InlineData(2, "2 h of work", "2 h de trabajo")]
    [InlineData(42, "3 days of work", "3 jornadas")]
    public void The_whole_work_says_work_one_time(int hours, string english, string spanish)
    {
        var ticks = hours * Calendar.TicksPerDay / 24;
        Assert.Equal((english, spanish), (WorkWords.Whole(English, ticks), WorkWords.Whole(Spanish, ticks)));
    }

    [Fact]
    public void A_price_ends_with_the_work_and_its_tip_has_the_parts()
    {
        var work = Cost(1_500, 750, 1_500, 750);
        Assert.Equal("6 h to carry, 4 h to build, 2 h to cut the trees", WorkWords.Parts(English, work));
        var line = GoodLines.Costs(English, Amounts.Of((Good.Wood, 8)), Amounts.Empty, work: WorkWords.About(English, work), parts: "x");
        Assert.Equal(("about 12 h of work", "x", ""), (line.Work, line.WorkMore, line.Words));
        Assert.Equal("Costs 8 logs. To build: about 12 h of work", line.Name);
    }

    [Theory]
    [InlineData(1_000, 1_000, 1_000, "8 h of work")]
    [InlineData(200, 500, 500, "less than we thought")]
    [InlineData(1_000, 4_000, 1_000, "it took longer to bring stone")]
    [InlineData(4_000, 1_000, 1_000, "it took longer to bring wood")]
    [InlineData(1_000, 1_000, 4_000, "the work at the site took longer")]
    public void A_ready_building_says_why_it_was_not_as_planned(int wood, int stone, int build, string reason) =>
        Assert.Contains(reason, WorkWords.Took(English, new(Cost(wood, stone, build), Cost(1_000, 1_000, 600))), StringComparison.Ordinal);

    [Fact]
    public void The_plan_shows_more_time_far_from_the_store_and_the_answer_stays_for_a_moment()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40), (Good.Straw, 40));
        var near = Draft.At(World, BuildingType.Hut, SmallTown.At(14, 6), 0);
        var far = Draft.At(World, BuildingType.Hut, SmallTown.At(56, 56), 0);
        var first = _answers.Of(World, near);
        Assert.Same(first, _answers.Of(World, near));

        // A tree far away makes the same plan again. The number still stays.
        Assert.Same(first, _answers.Of(World, Draft.At(World, BuildingType.Hut, SmallTown.At(14, 6), 0)));
        Assert.True(_answers.Of(World, far)!.Total > first!.Total * 2);
        Assert.NotEqual(WorkWords.About(English, first), WorkWords.About(English, _answers.Of(World, far)));

        // Ten cells of a road cost more than one.
        var road = _answers.Of(World, Draft.Road(World, new(10, 20), new(19, 20)));
        Assert.True(road!.Total > _answers.Of(World, Draft.Road(World, new(10, 20), new(10, 20)))!.Total * 5);
    }

    [Fact]
    public void A_change_costs_the_old_walls_too()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        var change = Replacing.Of(World, [hut.Id], BuildingType.Well);
        Assert.Equal([hut.Id], change.Fits);
        var cost = _answers.Of(World, change);
        Assert.Same(cost, _answers.Of(World, change));
        Assert.True(cost.Build > CostEstimates.Of(World, new Ways(), Draft.At(World, BuildingType.Well, World.Get<Building>(hut).Middle, 0).Building).Build);
    }

    [Fact]
    public void A_site_says_what_is_done_and_to_go_and_then_its_true_cost()
    {
        _town.Building(BuildingType.Store, 4, 4, 0, (Good.Wood, 40));
        var site = _town.Site(BuildingType.Hut, 20, 20);
        GoodLine? Line() => GoodLines.Work(World, English, site, () => _answers.Left(World, site));
        Assert.Null(Line());
        World.Set(site, new SiteWork(CostEstimate.Nothing, Cost(1_000, 0, 1_000)));
        Assert.StartsWith("To build: about ", Line()!.Name, StringComparison.Ordinal);
        World.Set(site, new SiteWork(Cost(1_500, 0, 0), Cost(1_500, 0, 1_500)));
        Assert.Matches("^about .* to go$", Line()!.Work);
        Assert.Equal("4 h done. Nobody can walk there", GoodLines.Work(World, English, site, () => null)!.Work);
        Assert.StartsWith("Done: 4 h to carry\nTo go: ", Line()!.WorkMore, StringComparison.Ordinal);
        World.Set(site, new SiteWork(Cost(1_500, 0, 0), Cost(1_500, 0, 300)));
        World.Remove<Site>(site);
        Assert.Equal("Took: 4 h of work", Line()!.Name);
    }

    [Fact]
    public void A_place_that_nobody_can_reach_says_so_and_names_no_time()
    {
        var town = new SmallTown(ground: (c, _) => c is 30 or 31 ? Ground.Sea : Ground.Grass);
        town.Person(10, 10);
        Assert.Null(_answers.Of(town.World, Draft.At(town.World, BuildingType.Hut, SmallTown.At(50, 20), 0)));
        Assert.Equal(("Nobody can walk there", "No se puede llegar a pie"), (WorkWords.About(English, null), WorkWords.About(Spanish, null)));
        Assert.Equal("", WorkWords.Parts(English, null));
    }

    [Fact]
    public void The_button_first_gives_the_place_and_takes_it_back()
    {
        var site = _town.Site(BuildingType.Hut, 20, 20);
        Assert.Equal([new GoFirst(site.Id, true)], CommandOrders.Of(World, Command.First, [site.Id]));
        Assert.Equal("done.First", CommandOrders.Done(World, Command.First, [site.Id]));
        World.Set(site, new FirstSite(0));
        Assert.Equal([new GoFirst(site.Id, false)], CommandOrders.Of(World, Command.First, [site.Id]));
        Assert.Equal("done.NotFirst", CommandOrders.Done(World, Command.First, [site.Id]));
        Assert.DoesNotContain(Command.First, Commands.Shared(World, [site.Id, _town.Site(BuildingType.Hut, 40, 40).Id]));
    }
}
