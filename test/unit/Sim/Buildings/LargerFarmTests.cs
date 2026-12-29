using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// A later farm is larger, and it takes over the field of the first one with all that grows there.
public sealed class LargerFarmTests
{
    private readonly SmallTown _town = new();

    public LargerFarmTests() => _town.Know(BuildingType.Farm);

    private World World => _town.World;

    // Each plot has another age, so a lost or a mixed one shows.
    private Entity Chest(int plots = 40, Slant? slant = null)
    {
        var chest = Construction.Found(World, new Building(BuildingType.FieldChest, 30, 30, 0) { Slant = slant }, true);
        Farms.AddField(World, chest, Farms.Suggest(World, World.Get<Building>(chest), plots));
        var field = World.Get<Field>(chest);
        for (var i = 0; i < field.Cells.Count; i++)
        {
            World.Set(field.Plot(i), World.Get<Plot>(field.Plot(i)) with { SownAt = i % 5 == 0 ? -1 : World.Now, Kept = i % 5 == 0 ? 0 : i * 20 });
        }
        return chest;
    }

    private Dictionary<Cell, int> Growth(Entity farm)
    {
        var field = World.Get<Field>(farm);
        return Enumerable.Range(0, field.Cells.Count).ToDictionary(i => field.Cells[i], i => World.Get<Plot>(field.Plot(i)).Growth(World));
    }

    private Entity Replaced(Entity chest)
    {
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        Assert.Empty(World.All<RefusedOrder>());
        _town.Person(26, 40);
        _town.Until(() => !World.Has<Building>(chest), 3_000);
        return World.All<Building>().Single(item => item.Component.Type == BuildingType.Farm).Entity;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void The_farmhouse_takes_over_the_field_and_nothing_that_grows_is_lost(int degrees)
    {
        var chest = Chest(slant: degrees == 0 ? null : new(degrees, 0, 0));
        var before = Growth(chest);
        var farm = Replaced(chest);
        var after = Growth(farm);
        Assert.All(before, plot => Assert.True(after[plot.Key] >= plot.Value, $"{plot.Key} has {after[plot.Key]} and had {plot.Value}"));
        var (house, field) = (World.Get<Building>(farm), World.Get<Field>(farm));
        Assert.All(field.Cells, cell => Assert.False(house.Covers(cell) || cell == house.Entrance));
        Assert.All(Enumerable.Range(0, field.Cells.Count), i => Assert.Equal(farm.Id, World.Get<Plot>(field.Plot(i)).Farm));
    }

    [Fact]
    public void The_field_grows_with_the_farm_and_stays_in_one_part()
    {
        var farm = Replaced(Chest());
        var (house, field) = (World.Get<Building>(farm), World.Get<Field>(farm));
        Assert.Equal(house.Kind.MostPlots, field.Cells.Count);
        Assert.Equal(field.Cells.Count, World.All<Plot>().Count);
        var seen = new HashSet<Cell> { field.Cells[0] };
        for (var open = new Stack<Cell>(seen); open.TryPop(out var cell);)
        {
            foreach (var next in field.Cells.Where(other => Math.Abs(other.C - cell.C) + Math.Abs(other.R - cell.R) == 1 && seen.Add(other)))
            {
                open.Push(next);
            }
        }
        Assert.Equal(field.Cells.Count, seen.Count);
    }

    // The town can change while people take the chest down. Then the old farm opens again, because a field with no farm is lost.
    [Fact]
    public void The_old_farm_stays_when_its_new_place_is_taken()
    {
        var chest = Chest();
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        _town.Run(1);
        var next = World.Get<Demolition>(chest).Next!;
        Piles.Drop(World, next.Middle, Good.Water, 1);
        _town.Person(26, 40);
        _town.Until(() => World.All<RefusedOrder>().Count > 0, 3_000);
        Assert.Equal(Refusal.GoodsInTheWay, World.All<RefusedOrder>().Single().Component.Reason);
        Assert.False(World.Has<Demolition>(chest));
        Assert.Equal(40, World.Get<Field>(chest).Cells.Count);
    }

    [Fact]
    public void A_house_never_becomes_a_farm_and_a_large_field_never_goes_to_a_small_farm()
    {
        var hut = _town.Building(BuildingType.Hut, 10, 10);
        Assert.Equal(Refusal.WrongPlace, Demolishing.CheckReplace(World, hut, BuildingType.Farm));
        var farm = _town.Farm(30, 30, 60);
        Assert.Equal(Refusal.TooLarge, Demolishing.CheckReplace(World, farm, BuildingType.FieldChest));
    }

    [Fact]
    public void With_no_free_place_beside_the_field_the_answer_is_no()
    {
        // Water lies all around the field and the chest.
        var town = new SmallTown(ground: (c, r) => c is >= 28 and <= 35 && r is >= 30 and <= 37 ? Ground.Grass : Ground.River);
        var chest = Construction.Found(town.World, new(BuildingType.FieldChest, 30, 30, 0), true);
        Farms.AddField(town.World, chest, Farms.Suggest(town.World, town.World.Get<Building>(chest), 40));
        Assert.NotEqual(Refusal.None, Demolishing.CheckReplace(town.World, chest, BuildingType.Farm));
    }
}
