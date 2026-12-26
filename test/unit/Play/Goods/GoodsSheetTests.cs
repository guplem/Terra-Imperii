using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Goods;

/// <summary>What the bar at the top knows of the goods: its groups, their lists and what is short.</summary>
public sealed class GoodsSheetTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();
    private readonly GoodsSheet _sheet = new();

    private World World => _town.World;

    private string[] Lines(BarGroup group)
    {
        _sheet.Look(World);
        return [.. _sheet.Lines(World, English, group).Select(line => $"{(line.IsShort ? "!" : "")}{line.Name} {line.Amount} +{line.Came} -{line.Went}")];
    }

    // The log of the first city, as if it had one sample at the start.
    private void Tell(GoodsLog log)
    {
        _town.Run(1);
        World.Set(CityHistory.Keeper(World), log);
    }

    [Fact]
    public void Each_good_stands_in_one_group_and_wood_and_stone_stay_alone()
    {
        Assert.All(GoodKinds.All, good => Assert.Contains(good, BarGroups.GoodsOf(BarGroups.Of(good))));
        Assert.Equal([Good.Wood], BarGroups.GoodsOf(BarGroup.Wood));
        Assert.Equal([Good.Stone], BarGroups.GoodsOf(BarGroup.Stone));
        Assert.Equal((BarGroup.Food, BarGroup.Materials, BarGroup.Tools, BarGroup.Arms),
            (BarGroups.Of(Good.Bread), BarGroups.Of(Good.Flour), BarGroups.Of(Good.Clothes), BarGroups.Of(Good.Shield)));
    }

    [Fact]
    public void The_list_of_a_group_has_only_what_the_city_ever_had()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 30), (Good.Wool, 4));
        Assert.Equal(["Grain 30 +0 -0"], Lines(BarGroup.Food));
        Assert.Equal(["Wool 4 +0 -0"], Lines(BarGroup.Materials));
        Assert.Empty(Lines(BarGroup.Arms));

        // It stays when the last one is gone, so the player sees that it is gone.
        World.Set(store, Stock.Empty);
        Assert.Equal(["Grain 0 +0 -0"], Lines(BarGroup.Food));
        Assert.Equal([], new GoodsSheet().Lines(World, English, BarGroup.Food));
    }

    [Fact]
    public void A_line_says_what_came_and_went_in_the_last_day()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 80));
        Tell(GoodsLog.Empty with { Made = Amounts.Of((Good.Bread, 90)), Got = Amounts.Of((Good.Bread, 6)), Used = Amounts.Of((Good.Bread, 16)) });
        Assert.Equal(["Bread 80 +96 -16"], Lines(BarGroup.Food));
    }

    [Fact]
    public void Bread_that_ends_soon_is_short_although_there_is_much_grain()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 9), (Good.Grain, 80));
        var bakery = _town.Building(BuildingType.Bakery, 40, 20);
        Tell(GoodsLog.Empty with { Used = Amounts.Of((Good.Bread, 20), (Good.Grain, 200)) });
        Assert.Equal(["Grain 80 +0 -200", "!Bread 9 +0 -20"], Lines(BarGroup.Food));
        Assert.Equal(Good.Bread, _sheet.ShortIn(BarGroup.Food));
        Assert.Contains("20", _sheet.Lines(World, English, BarGroup.Food)[1].Why, StringComparison.Ordinal);

        // A loaf more or less does not switch the sign on and off.
        World.Set(store, new Stock(Amounts.Of((Good.Bread, 12), (Good.Grain, 80))));
        Assert.Equal("!Bread 12 +0 -20", Lines(BarGroup.Food)[1]);
        World.Set(store, new Stock(Amounts.Of((Good.Bread, 16), (Good.Grain, 80))));
        Assert.Equal("Bread 16 +0 -20", Lines(BarGroup.Food)[1]);
        Assert.Equal(Good.None, _sheet.ShortIn(BarGroup.Food));

        World.Set(store, Stock.Empty);
        Lines(BarGroup.Food);
        Assert.StartsWith("There is none left", _sheet.Line(World, English, Good.Bread).Why, StringComparison.Ordinal);

        // With no bakery, the bread was a gift, and its end is no lack.
        World.Destroy(bakery);
        Assert.Equal("Bread 0 +0 -20", Lines(BarGroup.Food)[1]);
    }

    [Fact]
    public void A_good_is_short_when_all_sites_need_more_than_the_city_has()
    {
        var store = _town.Building(BuildingType.Store, 40, 20, 0, (Good.Wood, 40), (Good.Stone, 5));
        _town.Site(BuildingType.Bakery, 20, 20);
        Assert.Equal(["!Stone 5 +0 -0"], Lines(BarGroup.Stone));
        Assert.Equal("The city lacks 3 stones.", _sheet.Lines(World, English, BarGroup.Stone)[0].Why);
        Assert.Equal(["Wood 40 +0 -0"], Lines(BarGroup.Wood));
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 40))));

        // Also a good that the city never had is in the list, when it is short.
        var fresh = new GoodsSheet();
        fresh.Look(World);
        Assert.Equal(Good.Stone, fresh.Lines(World, English, BarGroup.Stone).Single(line => line.IsShort).Good);
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 40), (Good.Stone, 8))));
        Assert.Equal(["Stone 8 +0 -0"], Lines(BarGroup.Stone));
    }

    [Fact]
    public void The_number_of_a_group_counts_only_things_that_are_alike()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Clothes, 5), (Good.Flour, 7), (Good.Wood, 12));
        _sheet.Look(World);
        Assert.Equal([null, 12, 0, null, 27, 0], Enum.GetValues<BarGroup>().Select(_sheet.NumberOf));
    }

    [Fact]
    public void Three_goods_at_most_stay_pinned_and_a_save_keeps_them()
    {
        var pins = new PinnedGoods();
        Assert.True(pins.Toggle(Good.Bread) && pins.Toggle(Good.Wool) && pins.Toggle(Good.Grain));
        Assert.True(pins.IsFull);
        Assert.False(pins.Toggle(Good.Flour));
        Assert.Equal([Good.Bread, Good.Wool, Good.Grain], new PinnedGoods(pins.State).Goods);
        Assert.True(pins.Toggle(Good.Wool));
        Assert.Equal([Good.Bread, Good.Grain], pins.Goods);

        // A newer game can know other goods, and a broken save anything. Wood always stands alone.
        Assert.Equal([Good.Bread], new PinnedGoods("Amber,Bread,,Bread,None,3,Wood").Goods);
        Assert.Empty(new PinnedGoods("").Goods);
    }
}
