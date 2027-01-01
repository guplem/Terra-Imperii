using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Knowledge;

/// <summary>What a school does when the people need its goods.</summary>
public sealed class SchoolGoodsTests
{
    private readonly SmallTown _town = new();

    [Fact]
    public void Hungry_people_eat_the_bread_of_the_school_and_the_lessons_stop()
    {
        var school = _town.Building(BuildingType.School, 30, 34, 2, (Good.Bread, 12), (Good.Wood, 4));
        for (var i = 0; i < 6; i++)
        {
            _town.Settler(28 + i, 32, needs: Needs.Fresh with { Food = Needs.Fresh.Food / 4 });
        }
        _town.World.Set(_town.Settler(30, 31), new Job(school.Id, true));
        _town.Until(() => _town.Stored(school, Good.Bread) == 0, Day);
        Assert.Equal(4, _town.Total(Good.Wood)); // A lesson burns a log too, so there was none.
        Assert.Empty(KnowledgeRules.Of(_town.World)!.Pieces.Items);
    }

    [Fact]
    public void A_school_asks_for_nothing_while_one_person_starves_or_the_logs_are_only_just_enough()
    {
        var school = _town.Building(BuildingType.School, 30, 34, 2);
        var store = _town.Building(BuildingType.Store, 40, 34, 0, (Good.Bread, 80), (Good.Wood, 80));
        _town.Settler(30, 30);
        _town.Run(1);
        Assert.True(Storage.Wants(_town.World, school, Good.Bread) && Storage.Wants(_town.World, school, Good.Wood));
        var warning = _town.World.Create();
        _town.World.Set(warning, new Notice(NoticeKind.LittleFood, Severity.Danger, new(0, 0), 0, 1, 0, 0));
        Assert.False(Storage.Wants(_town.World, school, Good.Bread));
        Assert.True(Storage.Offers(_town.World, school, Good.Bread));
        _town.World.Destroy(warning);

        // Without a margin, one lesson sends the logs back to the store.
        _town.WaitUntil(Calendar.TicksPerSeason);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 9))));
        _town.World.Set(school, Stock.Empty);
        Assert.False(Storage.Wants(_town.World, school, Good.Wood));
        Assert.False(Storage.Offers(_town.World, school, Good.Wood));
    }
}
