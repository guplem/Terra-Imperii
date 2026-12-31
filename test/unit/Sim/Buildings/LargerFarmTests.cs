using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// A later farm is larger, and it takes over the field of the first one with all that grows there.
public sealed class LargerFarmTests
{
    private readonly SmallTown _town = new(80);

    public LargerFarmTests() => _town.Know(BuildingType.Farm);

    private World World => _town.World;

    // Each plot has another age, so a lost or a mixed one shows.
    private Entity Chest(int plots = 40, Slant? slant = null, int row = 30)
    {
        var chest = Construction.Found(World, new Building(BuildingType.FieldChest, 30, row, 0) { Slant = slant }, true);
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

    private Entity NewFarm => World.All<Building>().Single(item => item.Component.Type == BuildingType.Farm).Entity;

    // Two farmers work at the chest, and two others build.
    private Entity[] Farmers(Entity chest)
    {
        Entity[] farmers = [_town.Person(26, 40), _town.Person(27, 40)];
        foreach (var farmer in farmers)
        {
            _town.Order(new AssignJob(farmer.Id, chest.Id));
        }
        _town.Person(24, 40);
        _town.Person(25, 40);
        return farmers;
    }

    private void Goods() => _town.Building(BuildingType.Store, 14, 44, 0, (Good.Wood, 40), (Good.Clay, 20));

    // The chest is gone too, so the field has all of its plots.
    private Entity Replaced(Entity chest)
    {
        Goods();
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        Assert.Empty(World.All<RefusedOrder>());
        _town.Until(() => !World.Has<Building>(chest), 20_000);
        Assert.True(Storage.IsReady(World, NewFarm));
        return NewFarm;
    }

    // A game from before can have such a farm: a neighbor began on a place with no soil. The game stopped when somebody looked at the larger farm then.
    [Fact]
    public void A_farm_with_no_field_has_nothing_to_give()
    {
        var chest = Chest(plots: 0);
        Assert.Empty(World.Get<Field>(chest).Cells);
        Assert.Equal(Refusal.WrongPlace, Demolishing.CheckReplace(World, chest, new(BuildingType.Farm)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void People_work_the_field_until_the_farmhouse_is_ready_and_nothing_that_grows_is_lost(int degrees)
    {
        var chest = Chest(slant: degrees == 0 ? null : new(degrees, 0, 0));
        var farmers = Farmers(chest);
        Goods();
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        _town.Run(1);
        var farm = NewFarm;
        Assert.True(World.Has<Site>(farm));
        var before = Growth(chest);
        while (World.Has<Site>(farm))
        {
            before = Growth(chest);
            Assert.False(World.Has<Demolition>(chest));
            Assert.True(World.Now < 20_000);
            _town.Run(1);
        }
        var after = Growth(farm);
        Assert.Equal(40, after.Count);
        Assert.Contains(before.Values, growth => growth > 0);
        Assert.All(before, plot => Assert.True(after[plot.Key] >= plot.Value, $"{plot.Key} has {after[plot.Key]} and had {plot.Value}"));
        Assert.All(farmers, farmer => Assert.Equal(farm.Id, World.Get<Job>(farmer).Workplace));

        _town.Until(() => !World.Has<Building>(chest), 5_000);
        var (house, field) = (World.Get<Building>(farm), World.Get<Field>(farm));
        Assert.All(field.Cells, cell => Assert.False(house.Covers(cell) || cell == house.Entrance));
        Assert.All(Enumerable.Range(0, field.Cells.Count), i => Assert.Equal(farm.Id, World.Get<Plot>(field.Plot(i)).Farm));
        Assert.All(before.Keys, cell => Assert.Contains(cell, field.Cells));
        var grain = _town.Total(Good.Grain);
        _town.Until(() => _town.Total(Good.Grain) > grain, 40_000);
    }

    // Without clay, the site waits for ever. It costs no harvest, and a cancel leaves the farm as it was.
    [Fact]
    public void A_site_that_waits_or_stops_leaves_a_farm_that_works()
    {
        var chest = Chest();
        Farmers(chest);
        _town.Building(BuildingType.Store, 14, 44, 0, (Good.Wood, 40));
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        _town.Until(() => _town.Total(Good.Grain) > 0, 40_000);
        Assert.True(World.Has<Site>(NewFarm));
        _town.Order(new CancelSite(NewFarm.Id));
        _town.Run(1);
        Assert.Equal((1, 40), (World.All<Building>().Count(item => item.Component.Role == Role.Farm), World.Get<Field>(chest).Cells.Count));
        Assert.True(Storage.IsReady(World, chest));
        Assert.Equal(2, HireSystem.Workers(World, chest).Count);
        Assert.Empty(World.All<TakesOver>());
        var grain = _town.Total(Good.Grain);
        _town.Until(() => _town.Total(Good.Grain) > grain, 40_000);
    }

    [Fact]
    public void The_old_farm_cannot_stay_when_its_field_went_to_the_new_one()
    {
        var chest = Chest();
        Farmers(chest);
        Goods();
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        _town.Until(() => World.Has<Demolition>(chest), 20_000);
        _town.Order(new CancelSite(chest.Id));
        _town.Run(1);
        Assert.Equal(Refusal.NotReady, World.All<RefusedOrder>().Single().Component.Reason);
        _town.Until(() => !World.Has<Building>(chest), 5_000);
        Assert.Equal(80, World.Get<Field>(NewFarm).Cells.Count);
    }

    // The player can also take the chest down by hand. Then its field goes to the site.
    [Fact]
    public void A_chest_that_goes_first_gives_its_field_to_the_site()
    {
        var chest = Chest();
        Farmers(chest);
        _town.Order(new Replace(chest.Id, BuildingType.Farm));
        _town.Order(new Demolish(chest.Id));
        _town.Until(() => !World.Has<Building>(chest), 5_000);
        Assert.Equal(40, World.Get<Field>(NewFarm).Cells.Count);
        Goods();
        _town.Until(() => !World.Has<Site>(NewFarm), 20_000);
        Assert.Equal(80, World.Get<Field>(NewFarm).Cells.Count);
    }

    [Fact]
    public void Two_farms_change_at_once_and_each_one_keeps_its_own_field()
    {
        var (one, other) = (Chest(), Chest(row: 48));
        Farmers(one);
        _town.Building(BuildingType.Store, 10, 40, 0, (Good.Wood, 60), (Good.Clay, 40));
        var fields = new[] { one, other }.Select(chest => World.Get<Field>(chest).Cells).ToArray();
        _town.Order(new Replace(one.Id, BuildingType.Farm));
        _town.Order(new Replace(other.Id, BuildingType.Farm));
        _town.Order(new Replace(other.Id, BuildingType.Farm));
        _town.Run(1);
        Assert.Equal(Refusal.NotReady, World.All<RefusedOrder>().Single().Component.Reason);
        _town.Until(() => !World.Has<Building>(one) && !World.Has<Building>(other), 40_000);
        var farms = World.All<Building>().Where(item => item.Component.Type == BuildingType.Farm).Select(item => World.Get<Field>(item.Entity).Cells).ToArray();
        Assert.Equal(2, farms.Length);
        Assert.All(fields, field => Assert.Single(farms, farm => field.All(farm.Contains)));
        Assert.Empty(farms[0].Intersect(farms[1]));
    }

    [Fact]
    public void The_field_grows_with_the_farm_and_stays_in_one_part()
    {
        var chest = Chest();
        Farmers(chest);
        var farm = Replaced(chest);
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

    [Fact]
    public void A_house_never_becomes_a_farm_and_a_large_field_never_goes_to_a_small_farm()
    {
        var hut = _town.Building(BuildingType.Hut, 10, 10);
        Assert.Equal(Refusal.WrongPlace, Demolishing.CheckReplace(World, hut, BuildingType.Farm));
        var farm = _town.Farm(30, 30, 60);
        Assert.Equal(Refusal.TooLarge, Demolishing.CheckReplace(World, farm, BuildingType.FieldChest));
    }

    // Rome's farm once had room for 120 plots.
    [Fact]
    public void A_farm_of_an_old_save_keeps_a_field_that_is_larger_than_the_limit()
    {
        var farm = _town.Building(BuildingType.Farm, 60, 60);
        Farms.AddField(World, farm, new([.. Enumerable.Range(0, 120).Select(i => new Cell(70 + (i % 12), 60 + (i / 12)))]));
        Assert.InRange(BuildingKinds.Of(BuildingType.Farm, Terra.Sim.Civilizations.Civilization.Rome).MostPlots, 1, 119);
        _town.Run(Calendar.TicksPerDay);
        Assert.Equal((120, 120), (World.Get<Field>(farm).Cells.Count, World.All<Plot>().Count(item => item.Component.Farm == farm.Id)));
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
