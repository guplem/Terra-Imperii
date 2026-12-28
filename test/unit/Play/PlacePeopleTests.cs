using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// Who works at a building and who uses it, in the same two rows everywhere.
public sealed class PlacePeopleTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private string[] Rows(Entity place, Texts? texts = null) =>
        [.. PlacePeople.Of(World, texts ?? English, place).Select(row => $"{row.Title} {row.Count}{(row.Gives is { } gives ? $" ({gives.Text})" : "")}")];

    [Fact]
    public void Each_place_says_its_people_with_the_same_words()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        World.Set(_town.Person(11, 14), new Job(mill.Id, true));
        Assert.Equal(["Working here 1 of 1"], Rows(mill));
        Assert.Equal(["Working here 0 of 1", "Use 0 of 8 (knowledge)"], Rows(_town.Building(BuildingType.School, 20, 10)));
        Assert.Equal(["Use 0 of 16 (up to +25 mood for each visitor)"], Rows(_town.Building(BuildingType.Temple, 30, 10)));
        Assert.Equal(["Uso 0 de 9 (hasta +15 de ánimo a cada visitante)"], Rows(_town.Building(BuildingType.Shrine, 40, 10), Spanish));
        Assert.Equal(["Working here 0 of 1"], Rows(_town.Building(BuildingType.ToolBench, 50, 10)));
        Assert.Empty(Rows(_town.Building(BuildingType.Hut, 10, 40)));
    }

    [Fact]
    public void A_site_shows_its_builders_and_apart_from_them_who_brings_goods()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        Assert.Equal(["Working here 0 of 4"], Rows(site));
        World.Set(_town.Person(29, 28), new Errand(ErrandKind.Build, site.Id));
        World.Set(_town.Person(12, 12), new Errand(ErrandKind.Haul, site.Id, 0, Good.Wood, 2));
        Assert.Equal(["Working here 1 of 4", "Bring goods 1"], Rows(site));
        Assert.Equal(["Trabajan aquí 1 de 4", "Traen material 1"], Rows(site, Spanish));
        Assert.Equal(3, PlacePeople.Of(World, English, site)[0].Free);
    }

    [Fact]
    public void Who_builds_reads_as_a_builder_and_keeps_the_own_job()
    {
        var (site, mill) = (_town.Site(BuildingType.Farm, 30, 30), _town.Building(BuildingType.Mill, 10, 10));
        var (free, miller) = (_town.Settler(29, 28), _town.Settler(31, 28));
        World.Set(miller, new Job(mill.Id, true));
        Assert.Equal(("Helper: carries and builds", "Works in the mill"), (PersonWords.Job(World, English, free.Id), PersonWords.Job(World, English, miller.Id)));
        World.Set(free, new Errand(ErrandKind.Build, site.Id));
        World.Set(miller, new Errand(ErrandKind.Build, site.Id));
        Assert.Equal("Builder at the farm", PersonWords.Job(World, English, free.Id));
        Assert.Equal("Builder at the farm. Usually: works in the mill", PersonWords.Job(World, English, miller.Id));
        Assert.Equal("Constructora en la granja", PersonWords.Job(World, Spanish, free.Id));
        Assert.Equal("Constructora en la granja. Normalmente: trabaja en el molino", PersonWords.Job(World, Spanish, miller.Id));

        // Only to bring something is the work of a helper.
        World.Set(free, new Errand(ErrandKind.Haul, site.Id, 0, Good.Wood, 2));
        Assert.Equal("Helper: carries and builds", PersonWords.Job(World, English, free.Id));
    }

    [Fact]
    public void A_free_person_at_the_tool_bench_and_a_child_in_the_school_read_as_what_they_do()
    {
        var (bench, school, old) = (_town.Building(BuildingType.ToolBench, 10, 10), _town.Building(BuildingType.School, 30, 10), _town.Building(BuildingType.Hut, 30, 40));
        var (maker, child, breaker) = (_town.Settler(12, 14), _town.Settler(31, 14, 8), _town.Settler(28, 38));
        World.Set(old, new Demolition(0, null));
        World.Set(maker, new Errand(ErrandKind.Craft, bench.Id));
        World.Set(child, new Errand(ErrandKind.Learn, school.Id));
        World.Set(breaker, new Errand(ErrandKind.Demolish, old.Id));
        Assert.Equal(("Makes tools", "Girl: learns in the school", "Takes a building down"), (PersonWords.Job(World, English, maker.Id), PersonWords.Job(World, English, child.Id), PersonWords.Job(World, English, breaker.Id)));
        Assert.Equal(["Working here 1 of 4"], Rows(old));
        Assert.Equal(["Working here 1 of 1"], Rows(bench));
    }

    // A child of eight years helps to carry and to build. Then "plays near home" would be false.
    [Fact]
    public void A_child_who_helps_does_not_read_as_a_child_who_plays()
    {
        var (site, store) = (_town.Site(BuildingType.Hut, 30, 30), _town.Building(BuildingType.Store, 10, 10));
        var child = _town.Settler(29, 28, 9);
        Assert.Equal("Girl: plays near home", PersonWords.Job(World, English, child.Id));
        World.Set(child, new Errand(ErrandKind.Build, site.Id));
        Assert.Equal(("Builder at the hut", "Constructora en la cabaña"), (PersonWords.Job(World, English, child.Id), PersonWords.Job(World, Spanish, child.Id)));
        World.Set(child, new Errand(ErrandKind.Haul, store.Id, 0, Good.Wood, 1));
        Assert.Equal(("Girl: helps the city", "Niña: ayuda a la ciudad"), (PersonWords.Job(World, English, child.Id), PersonWords.Job(World, Spanish, child.Id)));
    }

    [Fact]
    public void Only_places_with_a_limit_have_free_places()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        World.Set(_town.Person(12, 12), new Errand(ErrandKind.Haul, site.Id, 0, Good.Wood, 2));
        Assert.Equal([true, false], PlacePeople.Of(World, English, site).Select(row => row.HasLimit));
        World.Set(_town.Tree(31, 31), new Felling(site.Id));
        var work = PlacePeople.Of(World, English, site)[0];
        Assert.Equal(("0", 1, false, true), (work.Count, work.Free, work.HasLimit, work.CanSend));
    }

    // The plus of a free place promises that a click sends somebody. Nobody sends a visitor or a maker of tools.
    [Fact]
    public void Only_a_place_of_work_takes_a_person_with_a_click()
    {
        bool[] CanSend(Entity place) => [.. PlacePeople.Of(World, English, place).Select(row => row.CanSend)];
        var hut = _town.Building(BuildingType.Hut, 10, 40);
        World.Set(hut, new Demolition(0, null));
        Assert.Equal([true], CanSend(_town.Site(BuildingType.Hut, 30, 30)));
        Assert.Equal([true], CanSend(hut));
        Assert.Equal([true, false], CanSend(_town.Building(BuildingType.School, 20, 10)));
        Assert.Equal([false], CanSend(_town.Building(BuildingType.ToolBench, 50, 10)));
    }

    [Fact]
    public void A_seller_of_the_market_has_a_name_for_the_job()
    {
        var market = _town.Building(BuildingType.Market, 30, 30);
        var seller = _town.Settler(20, 20);
        World.Set(seller, new Job(market.Id, false));
        Assert.Equal(("Sells at the market", "Vende en el mercado"), (PersonWords.Job(World, English, seller.Id), PersonWords.Job(World, Spanish, seller.Id)));
    }

    [Fact]
    public void A_face_keeps_its_place_when_others_come_and_go()
    {
        Entity[] before = [new(7), new(3), new(9)];
        Assert.Equal([new(7), new(9), new(2)], PlacePeople.Steady(before, [new(2), new(7), new(9)]));
        Assert.Equal([new(1), new(2)], PlacePeople.Steady([], [new(1), new(2)]));
    }

    // The places in the rows fit on the card of the menu too, so no two numbers of one building differ.
    [Theory]
    [InlineData(BuildingType.School)]
    [InlineData(BuildingType.Temple)]
    [InlineData(BuildingType.Market)]
    public void The_card_and_the_panel_say_the_same_number(BuildingType type)
    {
        var place = _town.Building(type, 30, 30);
        var use = PlacePeople.Of(World, English, place).Single(row => row.Part == PeoplePart.Use);
        Assert.Contains($" {use.Free} ", Build.BuildingCardTests.UseOf(World, English, type), StringComparison.Ordinal);
    }

    [Fact]
    public void Each_building_of_each_people_has_a_name_for_its_builders()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load).SelectMany(texts => (Texts[])[texts, texts.In(Civilization.Egypt)]))
        {
            Assert.All(Enum.GetValues<BuildingType>(), type => Assert.DoesNotContain("at.", texts[$"at.{type}"], StringComparison.Ordinal));
        }
    }
}
