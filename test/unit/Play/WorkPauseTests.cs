using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The line below the number of a piece says when its work stands still, and why. It must be true each time.</summary>
public sealed class WorkPauseTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    public WorkPauseTests() => _town.Run(1);

    private string? Idle(Statistic statistic) => WorkPause.Of(_town.World, English, statistic);

    private Entity Worker(Entity place)
    {
        var person = _town.Settler(30, 30);
        _town.World.Set(person, new Job(place.Id, true));
        return person;
    }

    [Fact]
    public void Who_picks_stones_from_the_ground_brings_stones_and_no_food()
    {
        Assert.Equal("Nobody digs stone now", Idle(Statistic.StonesDug));
        var person = _town.Settler(30, 30);
        _town.World.Set(person, new Doing(Act.Work(Deed.Gather, _town.Wild(WildType.LooseStones, 31, 30)), 0, 0));
        Assert.Null(Idle(Statistic.StonesDug));
        Assert.Equal("Nobody gathers wild food now", Idle(Statistic.WildFoodGathered));

        // On the way to the berries, the work goes on too.
        _town.World.Remove<Doing>(person);
        _town.World.Set(person, new Errand(ErrandKind.Gather, _town.Wild(WildType.BerryBush, 33, 30).Id));
        Assert.Null(Idle(Statistic.WildFoodGathered));
        Assert.NotNull(Idle(Statistic.StonesDug));
    }

    [Fact]
    public void Gatherers_who_bring_straw_do_not_bring_food()
    {
        var person = Worker(_town.Building(BuildingType.GatherersCamp, 20, 20));
        Assert.Null(Idle(Statistic.WildFoodGathered));
        _town.World.Set(person, new Errand(ErrandKind.Gather, _town.Wild(WildType.HighGrass, 31, 30).Id));
        Assert.Equal("Nobody gathers wild food now", Idle(Statistic.WildFoodGathered));
    }

    [Fact]
    public void A_house_of_mud_lays_no_stone_and_a_road_is_no_building()
    {
        Worker(_town.Site(BuildingType.Hut, 20, 20));
        Assert.Null(Idle(Statistic.BuildingsFinished));
        Assert.Equal("Nobody builds with stone now", Idle(Statistic.StonesLaid));
        Worker(_town.Site(BuildingType.Temple, 50, 20));
        Assert.Null(Idle(Statistic.StonesLaid));
    }

    // With full stores nobody cuts, and the number stands still. A player who does not know why waits for nothing.
    [Fact]
    public void A_full_heap_says_why_nobody_cuts_and_what_helps()
    {
        var place = _town.Building(BuildingType.ChoppingPlace, 20, 20);
        _town.World.Set(place, new Stock(Amounts.Empty.With(Good.Wood, Storage.Limit(_town.World, place, Good.Wood))));
        const string Why = "There is no room for more wood. When you build more, the work goes on.";
        Assert.Equal($"Nobody cuts trees now. {Why}", Idle(Statistic.TreesCut));
        Worker(place);
        Assert.Equal($"Nobody cuts trees now. {Why}", Idle(Statistic.TreesCut));

        // The closed card has the same reason, because the player looks there first.
        Assert.Equal($"Trees cut: 0 of 48\n{Why}", KnowledgeWords.HowToLearn(_town.World, English, Piece.Carpentry));
        _town.World.Set(place, new Stock(Amounts.Empty));
        _town.World.Set(place, new BareCamp());
        Assert.Equal("Nobody cuts trees now. The woodcutters have no trees near. Build a new place for them beside a forest.", Idle(Statistic.TreesCut));
        _town.World.Remove<BareCamp>(place);
        Assert.Equal("Trees cut: 0 of 48", KnowledgeWords.HowToLearn(_town.World, English, Piece.Carpentry));
        Assert.Null(Idle(Statistic.TreesCut));
    }
}
