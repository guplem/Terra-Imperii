using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Xunit;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Tests;

/// <summary>In each building, each good has its own free place with room for all that the building takes.</summary>
public sealed class StockPlaceTests
{
    // Things can touch, and the ground is not exactly flat.
    private const float Touch = 0.02f;
    private const float Skin = 0.025f;
    private const float Uneven = 0.05f;

    // Each model once: a civilization with a gap builds the Roman one.
    public static TheoryData<BuildingType, Civilization> AllBuildings => [.. Enum.GetValues<Civilization>()
        .SelectMany(builders => PeopleKinds.Of(builders).Buildings.Select(type => (type, builders))).Where(item => !BuildingKinds.IsOpen(item.type))
        .DistinctBy(item => (item.type, ModelNames.Of(item.type, item.builders)))];

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void Each_place_has_room_for_all_that_the_building_takes(BuildingType type, Civilization builders)
    {
        var stock = Read(type, builders).Stock;
        foreach (var isSite in (bool[])[false, true])
        {
            foreach (var (good, most) in Limits(type, builders, isSite))
            {
                Assert.True(stock.Filled(good, isSite, most, GoodLooks.Of(good, builders)).Sum(place => place.Units) >= most, $"{most} {good} do not fit. Site: {isSite}.");
            }
        }
    }

    [Theory]
    [InlineData(BuildingType.Footbridge)]
    [InlineData(BuildingType.StoneBridge)]
    public void The_goods_of_the_longest_bridge_have_room_beside_it(BuildingType type)
    {
        var deck = BuildingKinds.Of(type, Civilization.Rome).Deck!;
        var cost = BuildingKinds.Of(type, Civilization.Rome, deck.Most + (2 * deck.Ramp)).Cost;
        Assert.All(GoodKinds.All.Where(good => cost[good] > 0), good => Assert.True(StockPlaces.OfBridge(Civilization.Rome, good).Most(GoodLooks.Of(good, Civilization.Rome)) >= cost[good]));
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void No_good_crosses_the_model_or_another_good(BuildingType type, Civilization builders)
    {
        var (model, fit, _, stock) = Read(type, builders);
        Check(type, builders, stock, false, [.. ((string[])["Body", "Roof", "Interior"]).SelectMany(part => Placed(model, fit, part))]);
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void No_good_of_a_site_crosses_the_work_or_the_rope(BuildingType type, Civilization builders)
    {
        var (model, fit, ground, stock) = Read(type, builders);
        var stakes = Stakes.Draw(ground);
        var rope = stakes.Faces.Chunk(3).Select(face => face.Select(corner => stakes.Points[corner]).ToArray());
        Check(type, builders, stock, true, [.. ((string[])["Stage1", "Stage2", "Stage3"]).SelectMany(part => Placed(model, fit, part)), .. rope]);
    }

    [Theory]
    [MemberData(nameof(AllBuildings))]
    public void The_goods_stay_on_the_own_ground(BuildingType type, Civilization builders)
    {
        var (half, stock) = (new Vector2(BuildingKinds.Of(type, builders).Width, BuildingKinds.Of(type, builders).Depth), Read(type, builders).Stock);
        foreach (var (_, box) in Limits(type, builders, false).SelectMany(item => Boxes(stock, builders, item.Good, item.Most, false)))
        {
            Assert.InRange(Math.Abs(box.Middle.X), 0, half.X + 0.1f);
            Assert.InRange(Math.Abs(box.Middle.Z), 0, half.Y + 0.1f);
        }
    }

    [Fact]
    public void The_name_of_a_marker_says_how_the_goods_stand()
    {
        Assert.Equal((Good.Wood, false, new Form(3, 1, 8, true, 1.2f), 4), StockPlaces.Read("StockWood_3x1x8_posts_apart120_blocks4", Civilization.Rome));
        Assert.Equal((Good.Grain, false, new Form(6, 3, 2, Units: 3), 1), StockPlaces.Read("StockGrain_6x3x2_each3", Civilization.Rome));
        Assert.Equal((Good.Water, false, new Form(8, 1, 1, Bend: 1.38f), 1), StockPlaces.Read("StockWater_8x1x1_bend138", Civilization.Rome));
        Assert.Equal((Good.Wood, true, GoodLooks.Wood.Loose, 1), StockPlaces.Read("SiteWood", Civilization.Rome));
        Assert.Equal((Good.Stone, false, new Form(5, 3, 2, Units: 7, IsStaggered: true), 1), StockPlaces.Read("StockStone_5x3x2_each7_staggered", Civilization.Rome));
        Assert.Equal((Good.Shield, false, new Form(3, 2, 1, Units: 7), 1), StockPlaces.Read("StockShield_3x2x1_each7_hung_then2", Civilization.Rome));

        // Without a form, it is the usual pile of the people who built it.
        Assert.All(Enum.GetValues<Civilization>(), people => Assert.Equal(GoodLooks.Of(Good.Bread, people).Loose, StockPlaces.Read("StockBread", people).Form));
    }

    [Theory]
    [InlineData("StockGold")]
    [InlineData("StockWood_3x1")]
    [InlineData("StockWood_3x1x8_post")]
    public void A_wrong_name_is_an_error(string marker) => Assert.Contains(marker, Assert.Throws<FormatException>(() => StockPlaces.Read(marker, Civilization.Rome)).Message, StringComparison.Ordinal);

    [Fact]
    public void A_marker_places_a_good_and_only_the_height_of_the_land_is_the_land()
    {
        var fit = new Transform3D(Basis.FromScale(Vector3.One * 0.5f), new(1, 0, 0));
        var quarter = new Basis(Vector3.Up, Mathf.Pi / 2);
        var stock = new StockPlaces(new(new Dictionary<string, Transform3D>
        {
            ["Store"] = new(Basis.Identity, new(0, 0.2f, 4)),
            ["StockWood_2x1x4_posts"] = new(quarter, new(2, 0, 6)),
            ["StockBread_1x1x2"] = new(Basis.Identity, new(2, 0.1f, 6)),
        }, fit), new(-5, -5, 10, 10), Civilization.Rome);
        var (wood, bread, tool) = (stock.Of(Good.Wood, false), stock.Of(Good.Bread, false), stock.Of(Good.StoneAxe, false));
        Assert.True(wood.Place.IsEqualApprox(new(quarter, new(2, 0, 3))), "The place moves with the model, but a log keeps its size.");
        Assert.Equal((true, false), (wood.OnGround, bread.OnGround));

        // A good with no marker lies at the store, and a site has its own place.
        Assert.True(tool.Place.Origin.IsEqualApprox(new(1, 0.1f, 2)));
        Assert.True(stock.Of(Good.Wood, true).Place.Origin.Z > 5);
    }

    [Fact]
    public void A_shield_hangs_on_a_wall_a_spear_stands_and_the_last_units_lie_at_the_next_place()
    {
        var stock = new StockPlaces(new(new Dictionary<string, Transform3D>
        {
            ["Store"] = Transform3D.Identity,
            ["StockShield_1x1x2_hung"] = new(Basis.Identity, new(0, 1, 0)),
            ["StockSpear_1x3x1_upright"] = new(Basis.Identity, new(3, 1, 0)),
            ["StockGrain_1x1x1_each4"] = new(Basis.Identity, new(0, 0.2f, 4)),
            ["StockGrain_1x1x1_each5_then2"] = new(Basis.Identity, new(0, 0.2f, 6)),
        }, Transform3D.Identity), new(-5, -5, 10, 10), Civilization.Rome);
        Vector3[] Places(Good good, int units) => [.. Boxes(stock, Civilization.Rome, good, units, false).Select(item => item.Box.Middle)];
        var shields = Places(Good.Shield, 2);
        Assert.True(shields[1].Z - shields[0].Z is > 0.05f and < 0.12f && Math.Abs(shields[1].Y - shields[0].Y) < 0.05f, "The second shield hangs before the first one.");
        var spears = Places(Good.Spear, 3);
        Assert.True(Math.Abs(spears[2].X - spears[0].X) > 0.3f && Math.Abs(spears[2].Y - spears[0].Y) < 0.05f, "The spears stand side by side.");
        Assert.Equal([4], Places(Good.Grain, 4).Select(place => (int)Math.Round(place.Z)));
        Assert.Equal([4, 6], Places(Good.Grain, 7).Select(place => (int)Math.Round(place.Z)));
    }

    [Fact]
    public void The_goods_of_a_site_keep_their_distance_to_the_walls_when_the_model_is_smaller()
    {
        var markers = new Dictionary<string, Transform3D> { ["Store"] = Transform3D.Identity, ["SiteWood"] = new(Basis.Identity, new(8, 0, 11)) };
        var small = new StockPlaces(new(markers, new(Basis.FromScale(Vector3.One * 0.5f), Vector3.Zero)), new(-5, -5, 10, 10), Civilization.Rome);
        Assert.True(small.Of(Good.Wood, true).Place.Origin.IsEqualApprox(new(3, 0, 6)), "It is 2 m left of the corner and 1 m before it.");
    }

    [Fact]
    public void The_check_sees_a_sack_in_a_wall()
    {
        var box = new Box(new(new Basis(Vector3.Up, 0.5f), new(1, 0.5f, 1)), new(0.3f, 0.5f, 0.2f));
        Assert.True(box.Crosses([new(1, -4, -5), new(1, 5, -5), new(1, 0, 9)]));
        Assert.False(box.Crosses([new(1.5f, -4, -5), new(1.5f, 5, -5), new(1.5f, 0, 9)]));
        Assert.True(box.Crosses(new Box(new(Basis.Identity, new(1.4f, 0.5f, 1)), Vector3.One * 0.25f)));
        Assert.False(box.Crosses(new Box(new(Basis.Identity, new(1.7f, 0.5f, 1)), Vector3.One * 0.25f)));
    }

    private static void Check(BuildingType type, Civilization builders, StockPlaces stock, bool isSite, List<Vector3[]> things)
    {
        List<string> found = [];
        var all = Limits(type, builders, isSite).SelectMany(item => Boxes(stock, builders, item.Good, item.Most, isSite)).ToList();
        foreach (var (good, box) in all)
        {
            var reach = box.Half.Length();
            // The pot of a supper stands in the flames.
            found.AddRange((good == Good.Stew ? [] : things)
                .Where(thing => Enumerable.Range(0, 3).All(axis =>
                    thing.Min(point => point[axis]) < box.Middle[axis] + reach && thing.Max(point => point[axis]) > box.Middle[axis] - reach))
                .Where(box.Crosses).Take(1).Select(thing => $"{good} at {box.Middle:0.00} crosses the model at {(thing[0] + thing[1] + thing[2]) / 3:0.00}"));
            found.AddRange(all.Where(other => other.Good > good && box.Crosses(other.Box)).Take(1).Select(other => $"{good} at {box.Middle:0.00} crosses {other.Good}"));
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    /// <summary>The goods of a full building, each one as a box.</summary>
    internal static IEnumerable<(Good Good, Box Box)> Boxes(StockPlaces stock, Civilization builders, Good good, int amount, bool isSite)
    {
        foreach (var (shelf, units) in stock.Filled(good, isSite, amount, GoodLooks.Of(good, builders)))
        {
            foreach (var box in Boxes(shelf, builders, good, units))
            {
                yield return (good, box);
            }
        }
    }

    private static IEnumerable<Box> Boxes(Goods.Shelf shelf, Civilization builders, Good good, int amount)
    {
        var stack = shelf.OnGround ? shelf.Place.Translated(new(0, Skin, 0)) : shelf.Place;
        foreach (var unit in Stacks.Of(GoodLooks.Of(good, builders), amount, 5, shelf.Form))
        {
            var place = stack * unit.Place;

            // A basket and a jar are round, so a box goes a little into them.
            var body = (good switch { Good.Bread or Good.Stone or Good.Ore or Good.Charcoal or Good.Clay or Good.Berries or Good.Greens or Good.Meat => new(0.5f, 0.43f, 0.5f), Good.Water => new(0.29f, 0.6f, 0.29f), _ => StackTests.Body(good) }) * unit.Place.Basis.Scale;
            var foot = good == Good.Wood ? stack * (unit.Place * new Vector3(0, GoodMeshes.LogRadius, 0)) - new Vector3(0, body.Y / 2, 0) : place.Origin;

            // A log turns around its own axis, but its box does not.
            var turn = good == Good.Wood ? stack.Basis : place.Basis.Orthonormalized();
            yield return new(new(turn, foot + (turn.Y * ((body.Y + Uneven) / 2))), (body - new Vector3(Touch, Uneven, Touch)) / 2);
        }
        if (good == Good.Wood)
        {
            foreach (var (post, _) in Stacks.Posts(amount, shelf.Form))
            {
                yield return new(new(stack.Basis, stack * new Vector3(post.X, (post.Y + Uneven) / 2, post.Z)), new(0.02f, (post.Y - Uneven) / 2, 0.02f));
            }
        }
    }

    /// <summary>The triangles of a part of the model on its site.</summary>
    internal static IEnumerable<Vector3[]> Placed(Glb model, Transform3D fit, string part) =>
        model.Triangles(part).Select(triangle => triangle.Select(point => fit * point).ToArray());

    internal static (Glb Model, Transform3D Fit, Rect2 Ground, StockPlaces Stock) Read(BuildingType type, Civilization builders)
    {
        var model = new Glb(ModelNames.Of(type, builders));
        var body = model.Whole;
        var fit = BuildingModel.Fitted(type, builders, body, model.Box("Roof"), model.Markers);
        var box = fit * body;
        var ground = new Rect2(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z);
        return (model, fit, ground, new(new(model.Markers, fit), ground, builders));
    }

    // The rules say it, so a new limit in the rules needs a new place here.
    internal static IEnumerable<(Good Good, int Most)> Limits(BuildingType type, Civilization builders, bool isSite)
    {
        var world = new SimWorld(1, []);
        var entity = world.Create();
        world.Set(entity, new Building(type, 0, 0, 0) { Builders = builders });
        if (isSite)
        {
            world.Set(entity, new Site(0));
        }
        else if (BuildingKinds.Of(type, builders).Home is { } home)
        {
            world.Set(entity, new Household(home.Beds, true, 0, false, false));
        }
        if (type == BuildingType.Market && !isSite)
        {
            var stock = Read(type, builders).Stock;
            foreach (var good in StockPlaces.OnStalls)
            {
                Assert.True(stock.Has(good), $"The market has no place for {good}.");
                yield return (good, stock.Of(good, false).Most(GoodLooks.Of(good, builders)));
            }
        }
        if (BuildingKinds.RoleOf(type) == Role.Square && !isSite)
        {
            // Any traded good can wait there for a neighbor, as much as one part of a deal has.
            foreach (var good in GoodKinds.Traded)
            {
                Assert.True(Read(type, builders).Stock.Has(good), $"The square has no place for {good}.");
                yield return (good, DealPart.Goods(good, DealPart.MostLoads).Whole.Amount);
            }
        }
        foreach (var good in GoodKinds.All)
        {
            // A home takes wood only from autumn on.
            var most = good == Good.Wood && BuildingKinds.RoleOf(type) == Role.Home && !isSite ? Pantry.WinterLogs : Storage.Limit(world, entity, good);
            if (most > 0)
            {
                yield return (good, most);
            }
        }
    }
}
