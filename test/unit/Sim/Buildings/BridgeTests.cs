using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class BridgeTests
{
    private const int West = 29;
    private const int East = 33;

    // The wet cells are the columns 29 to 33. With a ford, the river has a way through at the rows 50 to 53.
    private static SmallTown WithRiver(int width = 4, bool hasFord = false, Func<int, int, int>? height = null) =>
        new(ground: (c, r) => c >= 30 && c < 30 + width && !(hasFord && r is >= 50 and <= 54) ? Ground.River : Ground.Grass, height: height);

    private static Building Planned(SmallTown town, int c = 26, int r = 20, int turn = 1) =>
        Crossings.Plan(town.World, BuildingType.Footbridge, new(c, r), turn);

    private static Entity Bridge(SmallTown town, bool ready = true, int r = 20)
    {
        var plan = Planned(town, r: r);
        Assert.Equal(Refusal.None, Placement.Check(town.World, plan, Ownership.FirstCity));
        return Construction.Found(town.World, plan, ready);
    }

    private static Refusal Check(SmallTown town, Building plan) => Placement.Check(town.World, plan, Ownership.FirstCity);

    private static Cell CellOf(SmallTown town, Entity person) => Cell.Of(town.World.Get<Position>(person));

    [Theory]
    [InlineData(28, 1)]
    [InlineData(25, 1)]
    [InlineData(31, 1)]
    [InlineData(37, 3)]
    public void A_bridge_goes_from_the_first_dry_cell_to_the_first_dry_cell(int from, int turn)
    {
        var town = WithRiver();
        var plan = Planned(town, from, 20, turn);
        Assert.Equal((West - 1, 20, 7, 1), (plan.Column, plan.Row, plan.Columns, plan.Rows));
        Assert.Equal(new Cell(turn == 1 ? West - 1 : East + 1, 20), plan.Entrance);
        Assert.Equal(Refusal.None, Check(town, plan));
        Assert.Equal(14, plan.Kind.Cost[Good.Wood]);
    }

    [Fact]
    public void A_bridge_goes_over_water_that_runs_from_west_to_east_too()
    {
        var town = new SmallTown(ground: (_, r) => r is >= 30 and <= 33 ? Ground.River : Ground.Grass);
        var plan = Planned(town, 20, 26, 2);
        Assert.Equal((20, 28, 1, 7, new Cell(20, 28)), (plan.Column, plan.Row, plan.Columns, plan.Rows, plan.Entrance));
        Assert.Equal(Refusal.None, Check(town, plan));
    }

    [Fact]
    public void A_wrong_place_says_why()
    {
        Assert.Equal(Refusal.NothingToCross, Check(WithRiver(), Planned(WithRiver(), 8)));
        Assert.Equal(Refusal.TooWide, Check(WithRiver(10), Planned(WithRiver(10))));
        Assert.Equal(Refusal.None, Check(WithRiver(9), Planned(WithRiver(9))));
        var high = WithRiver(height: (c, _) => c > 32 ? 5_800 : 5_000);
        Assert.Equal(Refusal.BanksTooDifferent, Check(high, Planned(high)));
        var cliff = WithRiver(height: (c, _) => c < 28 ? 9_000 : 5_000);
        Assert.Equal(Refusal.NoWayIn, Check(cliff, Planned(cliff)));
        var town = WithRiver();
        town.Building(BuildingType.Hut, 25, 19);
        Assert.Equal(Refusal.NoWayIn, Check(town, Planned(town)));
    }

    [Fact]
    public void A_house_cannot_close_a_bridge_and_a_second_bridge_needs_a_gap()
    {
        var town = WithRiver();
        Bridge(town);
        Assert.Equal(Refusal.BlocksAnEntrance, Check(town, new(BuildingType.Hut, 25, 19, 2)));
        Assert.Equal(Refusal.SomethingInTheWay, Check(town, Planned(town, r: 21)));
        Assert.Equal(Refusal.None, Check(town, Planned(town, r: 22)));
    }

    [Fact]
    public void A_bridge_takes_the_last_cell_of_a_road_and_a_road_stops_at_the_bridge()
    {
        var town = WithRiver();
        var end = town.Building(BuildingType.Road, 28, 20);
        var road = town.Building(BuildingType.Road, 27, 20);
        Bridge(town);
        Assert.Equal((false, true), (town.World.Has<Building>(end), town.World.Has<Building>(road)));
        Assert.Equal(Refusal.SomethingInTheWay, Check(town, new(BuildingType.Road, 28, 20, 0)));
    }

    [Fact]
    public void The_wood_beside_the_bridge_gets_less_as_the_floor_grows()
    {
        var town = WithRiver();
        var site = Construction.Found(town.World, Planned(town), false);
        var kind = town.World.Get<Building>(site).Kind;
        town.World.Set(site, new Stock(kind.Cost));
        Assert.Equal(kind.Cost[Good.Wood], Construction.Left(town.World, site, Good.Wood));
        Construction.Build(town.World, site, kind.Work / 2);
        Assert.Equal(kind.Cost[Good.Wood] / 2, Construction.Left(town.World, site, Good.Wood));
        Assert.Equal(0, Construction.Left(town.World, site, Good.Stone));
    }

    [Fact]
    public void The_floor_starts_at_the_ground_and_rises_softly()
    {
        var town = WithRiver(height: (c, r) => c > 32 ? 5_300 : 5_000 + (r * 7));
        var plan = Planned(town);
        var land = Placement.TheLand(town.World);
        int[] line = [.. Enumerable.Range(0, 141).Select(i => Floors.HeightAt(land, plan, (28 * 2_000) + (i * 100), 41_000))];
        Assert.Equal((land.HeightAt(56_000, 41_000), land.HeightAt(70_000, 41_000)), (line[0], line[^1]));
        Assert.InRange(line[70], 5_600, 5_900);
        Assert.All(line.Zip(line.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, 40));
        var back = plan with { Turn = 3 };
        Assert.InRange(Floors.HeightAt(land, back, 60_300, 41_000) - Floors.HeightAt(land, plan, 60_300, 41_000), -2, 2);
    }

    [Fact]
    public void A_ready_bridge_makes_the_way_short_and_nobody_leaves_it_at_the_side()
    {
        var town = WithRiver(hasFord: true);
        var (from, to) = (new Cell(24, 20), new Cell(38, 20));
        var before = new Ways().Distance(town.World, from, to);
        var site = Bridge(town, false);
        Assert.Equal(before, new Ways().Distance(town.World, from, to));
        town.World.Destroy(site);
        Bridge(town);
        var ways = new Ways();
        Assert.InRange(ways.Distance(town.World, from, to), 90, 140);
        Assert.InRange(before, 500, 1_500);
        Assert.False(ways.IsOpen(town.World, new(28, 20), new(28, 21)));
        Assert.False(ways.IsOpen(town.World, new(27, 21), new(28, 20)));
        Assert.True(ways.IsOpen(town.World, new(27, 20), new(28, 20)));
        Assert.True(ways.IsOpen(town.World, new(29, 20), new(28, 20)));
        Assert.True(ways.IsAlongFloor(town.World, new(27, 20), new(28, 20)));
        Assert.False(ways.IsAlongFloor(town.World, new(28, 20), new(27, 20)));
    }

    [Fact]
    public void Two_people_who_meet_on_a_bridge_pass_each_other()
    {
        var town = WithRiver();
        Bridge(town);
        var (one, other) = (town.Puppet(24, 20), town.Puppet(38, 20));
        ActionRules.Start(town.World, one, Act.WalkTo(SmallTown.At(38, 22)));
        ActionRules.Start(town.World, other, Act.WalkTo(SmallTown.At(24, 22)));
        var nearest = long.MaxValue;
        town.Until(
            () =>
            {
                var (a, b) = (town.World.Get<Position>(one), town.World.Get<Position>(other));
                nearest = Math.Min(nearest, WholeMath.Root(((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Z - b.Z) * (a.Z - b.Z))));
                foreach (var at in (Position[])[a, b])
                {
                    if (Cell.Of(at).C is >= West and <= East)
                    {
                        Assert.InRange(at.Z, 40_250, 41_750);
                    }
                }
                return !town.World.Has<Doing>(one) && !town.World.Has<Doing>(other);
            },
            2_000);
        Assert.Equal((new Cell(38, 22), new Cell(24, 22)), (CellOf(town, one), CellOf(town, other)));
        Assert.InRange(nearest, 650, 2_000);
    }

    [Fact]
    public void A_body_that_the_player_leads_stays_on_the_bridge()
    {
        var town = WithRiver();
        Bridge(town);
        var ways = new Ways();
        var at = SmallTown.At(31, 20);
        var led = town.Puppet(31, 20);
        for (var i = 0; i < 20; i++)
        {
            at = Stride.Slide(town.World, ways, led, at, at with { Z = at.Z + 200 });
        }
        Assert.Equal(new Cell(31, 20), Cell.Of(at));
        for (var i = 0; i < 60; i++)
        {
            at = Stride.Slide(town.World, ways, led, at, at with { X = at.X + 200 });
        }
        Assert.Equal(new Cell(37, 20), Cell.Of(at));
    }

    [Fact]
    public void Goods_that_fall_on_a_bridge_lie_on_the_bank()
    {
        var town = WithRiver();
        Bridge(town);
        Assert.Equal(new Cell(27, 20), Cell.Of(Reach.Ground(town.World, SmallTown.At(30, 20))));
        Assert.Equal(new Cell(35, 20), Cell.Of(Reach.Ground(town.World, SmallTown.At(33, 20))));
    }

    [Fact]
    public void People_carry_the_wood_build_the_bridge_and_carry_goods_over_it()
    {
        var town = WithRiver();
        for (var i = 0; i < 3; i++)
        {
            town.Person(20 + i, 24);
        }
        town.Building(BuildingType.Store, 18, 26, 0, (Good.Wood, 40), (Good.Straw, 20));
        town.Order(new PlaceBridge(BuildingType.Footbridge, new(26, 20), 1));
        town.Run(1);
        var site = town.World.All<Site>().Single().Entity;
        town.Until(() => !town.World.Has<Site>(site), 12_000);
        Assert.Equal(26, town.Total(Good.Wood));
        var hut = town.Site(BuildingType.Hut, 40, 20);
        town.Until(() => !town.World.Has<Site>(hut), 12_000);
    }

    [Fact]
    public void A_bridge_goes_away_when_nobody_is_on_it_and_half_of_the_wood_comes_back()
    {
        var town = WithRiver();
        var bridge = Bridge(town);
        var last = town.Puppet(31, 20);
        town.Person(24, 22);
        town.Person(25, 23);
        town.Order(new Demolish(bridge.Id));
        town.Run(400);
        Assert.False(town.World.Has<Barred>(bridge));
        town.World.Set(last, SmallTown.At(26, 20));
        town.Until(() => town.World.Has<Barred>(bridge), 40);
        Assert.False(new Ways().IsOpen(town.World, new(28, 20), new(29, 20)));
        town.Until(() => !town.World.Has<Building>(bridge), 5_000);
        Assert.Equal(7, town.Total(Good.Wood));
    }

    [Fact]
    public void The_only_way_to_the_other_bank_stays_while_the_city_needs_that_bank()
    {
        Refusal Try(SmallTown town)
        {
            var bridge = Bridge(town);
            town.Order(new Demolish(bridge.Id));
            town.Run(1);
            return town.World.Has<Demolition>(bridge) ? Refusal.None : town.World.All<RefusedOrder>().Single().Component.Reason;
        }

        var empty = WithRiver();
        empty.Building(BuildingType.Hut, 20, 20);
        Assert.Equal(Refusal.None, Try(empty));

        var house = WithRiver();
        house.Building(BuildingType.Hut, 20, 20);
        house.Building(BuildingType.Hut, 40, 20);
        Assert.Equal(Refusal.OnlyWayOver, Try(house));

        var ford = WithRiver(hasFord: true);
        ford.Building(BuildingType.Hut, 20, 20);
        ford.Building(BuildingType.Hut, 40, 20);
        Assert.Equal(Refusal.None, Try(ford));

        var goods = WithRiver();
        goods.Building(BuildingType.Hut, 20, 20);
        Piles.Drop(goods.World, SmallTown.At(40, 20), Good.Stone, 2, Ownership.FirstCity);
        Assert.Equal(Refusal.OnlyWayOver, Try(goods));

        // Somebody else lives there, and has no need of us.
        var other = WithRiver();
        other.Building(BuildingType.Hut, 20, 20);
        Ownership.Give(other.World, other.Building(BuildingType.Hut, 40, 20), 7);
        Assert.Equal(Refusal.None, Try(other));
    }

    [Fact]
    public void A_bridge_that_is_half_built_or_half_gone_opens_again_as_it_was()
    {
        var town = WithRiver(hasFord: true);
        town.Person(24, 22);
        var ready = Bridge(town, r: 30);
        var site = Bridge(town, false);
        Storage.Change(town.World, site, Good.Wood, 9);
        Construction.Build(town.World, site, 20_000);
        town.Order(new Demolish(ready.Id));
        town.Until(() => town.World.Has<WorkDone>(ready), 6_000);
        var copy = SaveFile.Read(SaveFile.Write(town.World, new() { Format = SaveSteps.Newest }, []), GameRules.Systems());
        Assert.Equal(town.World.StateHash(), copy.StateHash());
        Assert.Equal((7, true), (copy.Get<Building>(site).Length, copy.Has<Barred>(ready)));
        town.Run(300);
        for (var i = 0; i < 300; i++)
        {
            copy.Tick();
        }
        Assert.Equal(town.World.StateHash(), copy.StateHash());
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(20, true)]
    public void Only_grown_people_build_a_bridge(int age, bool builds)
    {
        var town = WithRiver();
        var site = Bridge(town, ready: false);
        town.World.Set(site, new Stock(Planned(town).Kind.Cost));
        for (var i = 0; i < 4; i++)
        {
            town.Person(22 + i, 22, age: age);
        }
        town.Run(600);
        Assert.Equal(builds, town.World.Has<WorkDone>(site) || !town.World.Has<Site>(site));
    }
}
