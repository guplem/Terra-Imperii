using Terra.Play.Inspect;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class InspectShapesTests
{
    private readonly SmallTown _town = new();

    private List<InspectShape> Shapes(int c = 20, int r = 20) => [.. InspectShapes.Of(_town.World, new Ways(), SmallTown.At(c, r))];

    [Fact]
    public void A_building_shows_its_cells_its_door_and_what_is_solid()
    {
        var hut = _town.Building(BuildingType.Shelter, 20, 20);
        var building = _town.World.Get<Building>(hut)!;
        var shapes = Shapes();
        Assert.Equal(building.Cells().Count(), shapes.Count(shape => shape.Mark == InspectMark.Cells && shape.Building == hut.Id));
        Assert.Equal(Stride.SolidParts(_town.World, hut, building).Count(), shapes.Count(shape => shape.Mark == InspectMark.Solid));
        Assert.Contains(shapes, shape => shape.Mark == InspectMark.Door && shape.Line[0] == building.Entrance.Center && shape.Line[^1] == building.Door.Center);

        // Far away, there is nothing.
        Assert.Empty(Shapes(60, 60));
    }

    [Fact]
    public void A_walker_has_a_way_and_a_line_and_the_world_stays_the_same()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        var me = _town.Person(20, 14);
        _town.World.Set(me, new Errand(ErrandKind.Haul, store.Id, 0, Good.Wood, 3));
        _town.World.Set(me, new Hands(Good.Wood, 3, Good.None));
        Assert.Equal(Refusal.None, ActionRules.Start(_town.World, me, Act.WalkTo(store)));
        var before = _town.World.StateHash();
        Assert.Equal(_town.World.Get<Building>(store)!.Entrance, Terra.Sim.Terrain.Cell.Of(Assert.Single(Shapes(), shape => shape.Mark == InspectMark.Way).Line[^1]));
        var (words, all) = InspectShapes.Words(_town.World, SmallTown.At(20, 20));
        Assert.Equal((me.Id, $"#{me.Id} Haul Wood 3 to #{store.Id} · has Wood 3"), Assert.Single(words));
        Assert.Equal(1, all);
        Assert.Equal(before, _town.World.StateHash());
    }

    [Fact]
    public void The_line_names_what_lies_in_a_basket_and_on_a_cart()
    {
        var me = _town.Person(20, 14);
        _town.World.Set(me, new Basket(Amounts.Of((Good.Bread, 4), (Good.Meat, 2))));
        var cart = _town.World.Create();
        _town.World.Set(cart, SmallTown.At(20, 15));
        _town.World.Set(cart, new Carrier(CarrierType.HandCart, 0, me.Id, Good.Stone, 5, SmallTown.At(20, 14)));
        var words = Assert.Single(InspectShapes.Words(_town.World, SmallTown.At(20, 14)).People).Words;
        Assert.Contains("basket Bread 4, Meat 2", words, StringComparison.Ordinal);
        Assert.Contains($"cart #{cart.Id} Stone 5", words, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_nearest_people_have_words()
    {
        for (var i = 0; i < 20; i++)
        {
            _town.Person(20, 10 + i);
        }
        var (words, all) = InspectShapes.Words(_town.World, SmallTown.At(20, 10));
        Assert.Equal((InspectShapes.MostWords, 20), (words.Count, all));
        Assert.Contains("no errand", words[0].Words, StringComparison.Ordinal);
    }

    [Fact]
    public void Another_city_keeps_its_ways_and_its_errands()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        var them = _town.Person(20, 14);
        _town.World.Set(them, new Owner(2));
        _town.World.Set(them, new Errand(ErrandKind.Haul, store.Id, 0, Good.Wood, 3));
        _town.World.Set(them, new Doing(Act.WalkTo(store), _town.World.Now, 0));
        Assert.DoesNotContain(Shapes(), shape => shape.Mark == InspectMark.Way);
        Assert.Equal($"#{them.Id} of another city", Assert.Single(InspectShapes.Words(_town.World, SmallTown.At(20, 20)).People).Words);
    }

    [Fact]
    public void Land_that_nobody_explored_shows_nothing()
    {
        _town.Tree(20, 20);
        Assert.NotEmpty(Shapes());
        _town.World.Set(_town.World.All<Terra.Sim.Terrain.Land>()[0].Entity, new Vision(false, true));
        Assert.Empty(Shapes());
    }

    [Fact]
    public void Each_color_is_in_the_legend()
    {
        var legend = string.Join('\n', InspectShapes.Legend(12, 20, 1.5));
        Assert.All(InspectMarks.All, row => Assert.Contains($"{row.Color}: {row.Meaning}", legend, StringComparison.Ordinal));
        Assert.Equal(Enum.GetValues<InspectMark>(), InspectMarks.All.Select(row => row.Mark));
        Assert.Equal(InspectMarks.All.Count, InspectMarks.All.Select(row => row.Color).Distinct().Count());
        Assert.Contains("words over 12 of 20 people", legend, StringComparison.Ordinal);
    }
}
