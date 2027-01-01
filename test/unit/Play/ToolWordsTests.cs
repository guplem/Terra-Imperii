using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ToolWordsTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private ShelfRow Row(Entity place) => ShelfRows.Of(World, English, [], place).Single(row => GoodKinds.IsTool(row.Good));

    [Fact]
    public void A_workplace_counts_the_tools_in_the_hands_and_says_where_the_next_one_comes_from()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 1));
        var people = Enumerable.Range(0, 3).Select(i => _town.Puppet(24 + i, 24)).ToArray();
        foreach (var person in people)
        {
            World.Set(person, new Job(camp.Id));
        }
        World.Set(people[0], new Hands(Good.None, 0, Good.StoneAxe, camp.Id));
        World.Set(camp, Stock.Empty);
        var row = Row(camp);
        Assert.Equal((Good.StoneAxe, 1, 3, true), (row.Good, row.Held, row.Room, row.IsMissing));
        Assert.Equal("Without a tool, the work is slow. A tool bench makes them for all.", row.Note);

        World.Set(people[1], new Errand(ErrandKind.Haul, camp.Id, 0, Good.StoneAxe, 1));
        Assert.Equal("One is on the way from the store.", Row(camp).Note);
        World.Set(people[2], new Errand(ErrandKind.MakeTool, camp.Id, 0, Good.StoneAxe, 1));
        Assert.StartsWith("A worker makes one by hand.", Row(camp).Note, StringComparison.Ordinal);
        World.Remove<Errand>(people[1]);
        World.Remove<Errand>(people[2]);

        _town.Building(BuildingType.ToolBench, 40, 20);
        Assert.Equal("Without a tool, the work is slow.", Row(camp).Note);
    }

    [Fact]
    public void The_note_says_what_the_next_better_tool_brings_with_the_numbers_of_the_rules()
    {
        Assert.Equal("With stone axes: more than twice as fast.", ToolWords.Better(English, ToolUse.Axe, Good.None));
        Assert.Equal("With wooden field tools: 75% faster.", ToolWords.Better(English, ToolUse.Field, Good.None));
        Assert.Equal("With stone field tools: 42% faster.", ToolWords.Better(English, ToolUse.Field, Good.WoodFieldTools));
        Assert.Equal("With iron field tools: 40% faster.", ToolWords.Better(English, ToolUse.Field, Good.StoneFieldTools));
        Assert.Equal("", ToolWords.Better(English, ToolUse.Field, Good.MetalFieldTools));
    }

    [Fact]
    public void A_farm_with_two_kinds_of_tools_has_one_line_with_the_best_one()
    {
        var farm = _town.Farm(20, 20, 16);
        World.Set(farm, new Stock(Amounts.Of((Good.WoodFieldTools, 1), (Good.StoneFieldTools, 1))));
        var row = Row(farm);
        Assert.Equal((Good.StoneFieldTools, 2, false, ""), (row.Good, row.Held, row.IsMissing, row.Note));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_tool_has_its_words(string language)
    {
        var texts = Texts.Load(language);
        Assert.All(GoodKinds.Tools, tool => Assert.True(texts.Has($"tool.{tool}") && texts.Has($"good.{tool}") && texts.Has($"units.{tool}.one")));
        Assert.All(Enum.GetValues<ToolUse>().Skip(1), use => Assert.True(texts.Has($"tool.{use}")));
    }
}
