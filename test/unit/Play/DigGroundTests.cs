using Terra.Play.Build;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DigGroundTests
{
    [Fact]
    public async Task The_nearest_quarry_place_is_free_and_near_the_city()
    {
        var town = new SmallTown(ground: (c, r) => (c > 40 && r > 40) || (c < 12 && r < 12) ? Ground.Stone : Ground.Grass);
        var near = (await Nearest(town.World, SmallTown.At(20, 20)))!;
        Assert.True(near.Column < 12, near.ToString());
        town.Building(BuildingType.Quarry, 2, 2);
        town.Building(BuildingType.Quarry, 6, 7);
        town.Building(BuildingType.Quarry, 0, 7);
        var next = (await Nearest(town.World, SmallTown.At(20, 20)))!;
        Assert.True(next.Column >= 40, next.ToString());
    }

    [Fact]
    public void The_pointer_finds_the_stone_beside_it()
    {
        var town = new SmallTown(ground: (c, r) => c >= 40 && r >= 40 ? Ground.Stone : Ground.Grass);
        var ground = new DigGround(town.World);
        Assert.True(ground.Snap(SmallTown.At(41, 41), 0).Fits);
        Assert.Equal(Refusal.NeedsStone, ground.Snap(SmallTown.At(20, 20), 0).Reason);
    }

    // A poor zone near the west and a rich one in the east, with grass between them.
    private static SmallTown TwoZones(int west, int east)
    {
        var town = new SmallTown(ground: (c, _) => c is < 16 or >= 48 ? Ground.Stone : Ground.Grass, zones: (c, _) => c < 16 ? (1, 20) : c >= 48 ? (2, 90) : (0, 0));
        foreach (var (zone, left, at) in ((int, int, Position)[])[(1, west, SmallTown.At(8, 30)), (2, east, SmallTown.At(56, 30))])
        {
            town.World.Set(town.Deposit(zone, 100), new Deposit(zone, Good.Stone, left, 100, at));
        }
        return town;
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(10, 2)]
    [InlineData(0, 2)]
    public async Task The_way_goes_to_the_nearest_zone_that_has_enough(int left, int zone)
    {
        var town = TwoZones(left, 100);
        var place = (await Nearest(town.World, SmallTown.At(20, 30)))!;
        Assert.Equal(zone, place.Column < 32 ? 1 : 2);
    }

    // The nearest cells are the poor border, and the good heart is some steps farther.
    [Fact]
    public async Task The_way_goes_to_the_good_ground_of_the_zone()
    {
        var town = new SmallTown(ground: (c, _) => c >= 30 ? Ground.Stone : Ground.Grass, zones: (c, _) => c >= 44 ? (1, 80) : c >= 30 ? (1, 25) : (0, 0));
        town.Deposit(1, 1_000, heart: SmallTown.At(50, 30));
        Assert.InRange((await Nearest(town.World, SmallTown.At(20, 30)))!.Column, 38, 50);
    }

    // Each place of the near zone is full, and there are more of them than one look checks.
    [Fact]
    public async Task A_full_zone_does_not_hide_the_next_one()
    {
        var town = TwoZones(100, 100);
        for (var c = 0; c < 15; c += 2)
        {
            for (var r = 0; r < 63; r += 2)
            {
                town.Building(BuildingType.Well, c, r);
            }
        }
        Assert.True((await Nearest(town.World, SmallTown.At(20, 30)))!.Column >= 40);
    }

    [Fact]
    public void The_ground_shines_by_its_richness_until_it_is_empty()
    {
        var shining = new DigGround(TwoZones(5, 100).World).Shining();
        Assert.Equal([(false, 20), (true, 90)], shining.Select(cell => (cell.Cell.C >= 32, cell.Richness)).Distinct().Order());
        Assert.All(new DigGround(TwoZones(0, 100).World).Shining(), cell => Assert.True(cell.Cell.C >= 32));
    }

    [Fact]
    public void Only_a_building_that_digs_needs_this_ground()
    {
        var world = new SmallTown().World;
        Assert.Equal((true, false), (DigGround.Needs(world, BuildingType.Quarry), DigGround.Needs(world, BuildingType.Hut)));
    }

    [Fact]
    public async Task The_search_for_a_clay_pit_looks_for_red_ground_only()
    {
        var town = new SmallTown(ground: (c, _) => c < 12 ? Ground.Stone : c > 44 ? Ground.Clay : Ground.Grass, zones: (c, _) => c < 12 ? (1, 90) : c > 44 ? (2, 90) : (0, 0));
        town.Deposit(1, 100);
        town.World.Set(town.Deposit(2, 100), new Deposit(2, Good.Clay, 100, 100, SmallTown.At(54, 30)));
        var ground = new DigGround(town.World, BuildingType.ClayPit);
        await ground.Look(SmallTown.At(20, 20));
        Assert.Equal((BuildingType.ClayPit, true), (ground.Nearest?.Type, ground.Nearest?.Column > 40));
        Assert.Equal(Refusal.NeedsStone, ground.Snap(SmallTown.At(6, 20), 0).Reason);
    }

    [Fact]
    public async Task A_land_with_no_stone_has_no_place() =>
        Assert.Null(await Nearest(new SmallTown().World, SmallTown.At(20, 20)));

    [Theory]
    [InlineData(12UL)]
    [InlineData(2UL)]
    public async Task A_new_game_has_a_place_for_a_quarry(ulong seed)
    {
        var world = NewGame.Create(GameChoices.Land(seed), []);
        var place = await Nearest(world, world.All<Land>()[0].Component.Start);
        Assert.NotNull(place);
        Assert.Equal(Refusal.None, Placement.Check(world, place, Ownership.FirstCity));
    }

    private static async Task<Building?> Nearest(World world, Position from)
    {
        var ground = new DigGround(world);
        await ground.Look(from);
        Assert.False(ground.IsLooking);
        return ground.Nearest;
    }
}
