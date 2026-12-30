using System.Text.Json;
using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class BuildTests
{
    private readonly SmallTown _town = new(ground: (c, _) => c >= 55 ? Ground.Sea : Ground.Grass);

    [Theory]
    [InlineData(0, 29, 28)]
    [InlineData(1, 29, 28)]
    public void The_pointer_holds_a_building_by_its_middle(int turn, int column, int row)
    {
        var draft = Draft.At(_town.World, BuildingType.WoodCamp, new(62_500, 60_500), turn);
        Assert.Equal(new Building(BuildingType.WoodCamp, column, row, turn), draft.Building);
        Assert.True(draft.Fits);
        Assert.Equal(new PlaceBuilding(BuildingType.WoodCamp, draft.Building.Column, draft.Building.Row, turn, Civilization.Rome), draft.Order);
    }

    [Fact]
    public void A_place_in_the_sea_says_why() =>
        Assert.Equal(Refusal.Water, Draft.At(_town.World, BuildingType.Hut, SmallTown.At(56, 20), 0).Reason);

    // All the soil here is good. At night the person sees only a small circle.
    [Fact]
    public void A_field_that_ends_at_the_unknown_does_not_blame_the_soil()
    {
        var town = new SmallTown();
        town.Puppet(30, 30);
        town.Know(BuildingType.Farm);
        while (!Clock.IsNight(town.World.Now))
        {
            town.Run(1);
        }
        Sights.Begin(town.World, new(IsMapKnown: false, HasFog: true));
        var reasons = Enumerable.Range(0, 64 * 64).Where(i => i % 3 == 0)
            .Select(i => Draft.At(town.World, BuildingType.Farm, SmallTown.At(i % 64, i / 64), 0))
            .Where(draft => Placement.Check(town.World, draft.Building, Ownership.FirstCity) == Refusal.None).Select(draft => draft.Reason).Distinct().Order().ToArray();
        Assert.Equal([Refusal.None, Refusal.NotSeen], reasons);
    }

    [Theory]
    [InlineData(40, 24, 3)]
    [InlineData(10, 24, 1)]
    [InlineData(24, 40, 0)]
    [InlineData(24, 10, 2)]
    public void A_drag_turns_the_farm_and_its_field_to_the_pointer(int c, int r, int turn)
    {
        _town.Know(BuildingType.Farm);
        var draft = Draft.Farm(_town.World, BuildingType.Farm, SmallTown.At(24, 24), SmallTown.At(c, r));
        Assert.True(draft.Fits, draft.Reason.ToString());
        Assert.Equal(turn, draft.Building.Turn);
        Assert.InRange(draft.Cells.Average(cell => (cell.C - 24) * Math.Sign(c - 24) + ((cell.R - 24) * Math.Sign(r - 24))), 4, 14);
        _town.Order(draft.Order);
        _town.Run(1);
        Assert.Single(_town.World.All<Site>());
    }

    [Fact]
    public void A_long_drag_of_a_small_field_does_not_make_a_strip()
    {
        var cells = Draft.Farm(_town.World, BuildingType.FieldChest, SmallTown.At(20, 24), SmallTown.At(48, 24)).Cells;
        Assert.Equal(40, cells.Count);
        Assert.InRange(cells.GroupBy(cell => cell.C).Average(column => column.Count()), 4, 9);
    }

    [Fact]
    public void A_longer_drag_gives_a_larger_field()
    {
        int Size(int c) => Draft.Farm(_town.World, BuildingType.Farm, SmallTown.At(24, 24), SmallTown.At(c, 24)).Cells.Count;
        Assert.True(Size(30) < Size(36) && Size(36) < Size(42));
    }

    [Theory]
    [InlineData(20, 14)]
    [InlineData(5, 5)]
    [InlineData(10, 25)]
    public void A_road_has_no_gap(int c, int r)
    {
        var road = Draft.Road(_town.World, new(10, 10), new(c, r)).Cells;
        Assert.Equal((new Cell(10, 10), new Cell(c, r)), (road[0], road[^1]));
        Assert.All(road.Zip(road.Skip(1)), pair => Assert.Equal(1, Math.Abs(pair.First.C - pair.Second.C) + Math.Abs(pair.First.R - pair.Second.R)));
    }

    [Fact]
    public void A_road_leaves_out_the_cells_that_do_not_fit()
    {
        _town.Building(BuildingType.Hut, 14, 9);
        var road = Draft.Road(_town.World, new(10, 10), new(20, 10));
        Assert.True(road.Fits);
        Assert.Equal((3, 8), (road.Bad.Count, road.Copies));
        Assert.False(Draft.Road(_town.World, new(14, 10), new(15, 10)).Fits);
    }

    [Fact]
    public void The_price_counts_only_the_goods_that_carriers_can_take()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 5));
        _town.Building(BuildingType.Mill, 30, 20, 0, (Good.Grain, 3), (Good.Flour, 2));
        Piles.Drop(_town.World, SmallTown.At(10, 10), Good.Wood, 2);
        var site = _town.Site(BuildingType.Hut, 40, 20);
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 1))));
        Assert.Equal(Amounts.Of((Good.Straw, 6)), BuildMenu.Missing(_town.World, BuildingType.Hut));
        Assert.Equal(Amounts.Of((Good.Wood, 1), (Good.Stone, 4), (Good.Straw, 4)), BuildMenu.Missing(_town.World, BuildingType.Mill));
        Assert.Equal(Amounts.Of((Good.Flour, 2), (Good.Wood, 7)), CityGoods.Free(_town.World));
        var count = CityGoods.Count(_town.World);
        Assert.Equal(new Holding(5, 0, 2, 0), count[(int)Good.Wood]);
        Assert.Equal(new Holding(0, 3, 0, 0), count[(int)Good.Grain]);
    }

    [Fact]
    public void The_player_knows_how_many_trees_must_fall()
    {
        _town.Tree(30, 30);
        _town.Tree(40, 40);
        var draft = Draft.At(_town.World, BuildingType.Hut, SmallTown.At(30, 30), 0);
        Assert.Equal((true, 1), (draft.Fits, draft.Trees(_town.World)));
        Assert.Equal(1, Draft.Road(_town.World, new(28, 30), new(32, 30)).Trees(_town.World));
    }

    [Fact]
    public void Many_buildings_change_at_once_and_the_ones_that_do_not_fit_stay()
    {
        var free = _town.Building(BuildingType.Hut, 10, 10).Id;
        var tight = _town.Building(BuildingType.Hut, 30, 30).Id;
        _town.Building(BuildingType.Hut, 30, 26);
        var change = Replacing.Of(_town.World, [free, tight], BuildingType.Store);
        Assert.Equal([free], change.Fits);
        Assert.Equal((tight, Refusal.SomethingInTheWay), change.Refused.Single());
        Assert.Equal(("order.replace-some", new Replace(free, BuildingType.Store)), (change.Response.Text, change.Response.Orders.Single()));
        Assert.Equal("refusal.SomethingInTheWay", Replacing.Of(_town.World, [tight], BuildingType.Store).Response.Text);
        Assert.Equal("order.replace", Replacing.Of(_town.World, [free], BuildingType.Well).Response.Text);
        Assert.Equal((false, true), (Replacing.CanBecome(BuildingType.Hut, BuildingType.Farm), Replacing.CanBecome(BuildingType.FieldChest, BuildingType.Farm)));
    }

    // The player knows it before the click, and so do the rules after it.
    [Fact]
    public void Homes_that_have_no_room_for_larger_houses_together_say_so_before_the_order()
    {
        var wide = _town.World.Get<Building>(_town.Building(BuildingType.Hut, 40, 50)).Columns + 1;
        int[] huts = [.. Enumerable.Range(0, 5).Select(i => _town.Building(BuildingType.Hut, 10 + (i * wide), 20).Id)];
        _town.Know(BuildingType.BrickHouse);
        var change = Replacing.Of(_town.World, huts, BuildingType.BrickHouse);
        Assert.InRange(change.Fits.Count, 1, 4);
        Assert.All(change.Refused, item => Assert.Equal(Refusal.HouseComesHere, item.Reason));
        var texts = Terra.Play.Words.Texts.Load("en");
        Assert.Contains(texts["replace.tight"], BuildingCards.Of(_town.World, texts, BuildingType.BrickHouse, change: change).Note, StringComparison.Ordinal);
        foreach (var order in change.Response.Orders)
        {
            _town.Order(order);
        }
        _town.Run(1);
        Assert.Empty(_town.World.All<RefusedOrder>());
    }

    [Fact]
    public void A_plan_does_not_fit_where_another_one_waits_for_the_end_of_the_pause()
    {
        Draft At(BuildingType type, int c, int r) => Draft.At(_town.World, type, SmallTown.At(c, r), 0).Among(Waiting.Drafts(_town.World));
        _town.Order(At(BuildingType.Hut, 20, 20).Order);
        Assert.Equal(Refusal.SomethingInTheWay, At(BuildingType.Hut, 21, 20).Reason);
        Assert.Equal(Refusal.BlocksAnEntrance, At(BuildingType.Hut, 20, 23).Reason);
        Assert.True(At(BuildingType.Hut, 30, 20).Fits);
        var road = Draft.Road(_town.World, new(15, 20), new(26, 20)).Among(Waiting.Drafts(_town.World));
        Assert.Equal((true, 3), (road.Fits, road.Bad.Count));
        _town.Order(road.Order);
        _town.Order(new Demolish(7));
        Assert.Equal([7], Waiting.Demolitions(_town.World));
        Assert.Equal(2, Waiting.Drafts(_town.World).Count);
        Assert.Equal(Refusal.SomethingInTheWay, At(BuildingType.Hut, 26, 20).Reason);
    }

    [Fact]
    public void A_plan_in_an_Egyptian_city_has_the_size_and_the_look_of_Egypt()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { People = Civilization.Egypt }, []);
        var spot = world.All<Land>()[0].Component.Start;
        var well = Draft.At(world, BuildingType.Well, spot, 0).Building;
        Assert.Equal((Civilization.Egypt, 4, 3), (well.Builders, well.Columns, well.Rows));
        Assert.Equal(Civilization.Egypt, Draft.Road(world, new(5, 5), new(8, 5)).Building.Builders);
        OrderSystem.Give(world, new PlaceBuilding(BuildingType.Well, 20, 20, 0));
        Assert.Equal((Civilization.Egypt, 4), (Waiting.Drafts(world)[0].Building.Builders, Waiting.Drafts(world)[0].Building.Columns));
        Assert.All(new DigGround(world).Places(0), place => Assert.Equal(Civilization.Egypt, place.Builders));
    }

    // The rules know only the cells of a site, and the picture only the model. This test keeps them together.
    [Fact]
    public void Each_model_fits_on_its_site_nearly_in_real_size()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "Terra.Game.sln")))
        {
            root = Path.GetDirectoryName(root)!;
        }
        foreach (var (type, civilization) in Enum.GetValues<Civilization>()
            .SelectMany(civilization => PeopleKinds.Of(civilization).Buildings.Select(type => (type, civilization))).Where(item => !BuildingKinds.IsOpen(item.type)))
        {
            var file = File.ReadAllBytes(Path.Combine(root, "src", "Game", "Buildings", "Models", $"{ModelNames.Of(type, civilization)}.glb"));
            using var json = JsonDocument.Parse(file.AsMemory(20, BitConverter.ToInt32(file, 12)));
            var body = json.RootElement.GetProperty("nodes").EnumerateArray().Single(node => node.GetProperty("name").GetString() == "Body");
            var mesh = json.RootElement.GetProperty("meshes")[body.GetProperty("mesh").GetInt32()];
            var points = json.RootElement.GetProperty("accessors")[mesh.GetProperty("primitives")[0].GetProperty("attributes").GetProperty("POSITION").GetInt32()];
            double Length(int axis) => points.GetProperty("max")[axis].GetDouble() - points.GetProperty("min")[axis].GetDouble();
            var kind = BuildingKinds.Of(type, civilization);
            var scale = Math.Min(kind.Width * 2 / Length(0), kind.Depth * 2 / Length(2));
            Assert.True(scale is > 0.78 and < 1.35, $"{civilization} {type}: scale {scale:F2}");
        }
    }
}
