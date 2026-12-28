using System.Collections.Concurrent;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

// A large land is more than empty ground around a small one.
public sealed class LargeLandTests
{
    private const int Seeds = 6;

    private static readonly ConcurrentDictionary<(LandScale, ulong), Lazy<World>> Made = new();

    public static TheoryData<ulong> Numbers => [.. Enumerable.Range(1, Seeds).Select(seed => (ulong)seed)];

    private static World Of(LandScale scale, ulong seed) => Made.GetOrAdd((scale, seed), key => new(() => NewGame.Create(
        GameChoices.Land(key.Item2) with { Scale = key.Item1, Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []))).Value;

    private static Land LandOf(World world) => world.All<Land>().Single().Component;

    [Theory, Trait("Time", "Long")]
    [InlineData(LandScale.Small, 768)]
    [InlineData(LandScale.Large, 1_536)]
    [InlineData(LandScale.VeryLarge, 3_072)]
    public void Each_size_is_twice_as_wide_as_the_one_before(LandScale scale, int metres)
    {
        Assert.Equal(metres * 1_000, NewGame.SideOf("", scale));
        Assert.Equal(metres * 1_000, LandOf(Of(scale, 1)).Columns * Land.CellSize);
    }

    [Fact]
    public void A_game_that_says_nothing_has_the_small_land() => Assert.Equal(LandScale.Small, GameChoices.Land(1).Scale);

    [Theory]
    [MemberData(nameof(Numbers))]
    public void The_rivers_of_a_large_land_run_down_to_the_sea_between_dry_banks(ulong seed)
    {
        var land = LandOf(Of(LandScale.Large, seed));
        var sources = RiverTests.NeverRises(land).Where(at => at.C == land.Columns).Select(at => at.R).Order().ToArray();
        RiverTests.BanksHold(land);
        RiverTests.WaterHasNoStep(land);

        // Two rivers come over the east edge, with much land between them.
        Assert.Equal(1, sources.Zip(sources.Skip(1)).Count(pair => pair.Second - pair.First > 20));
    }

    // Two or three rivers cut the land in parts, and each part must be open to the player.
    [Theory, Trait("Time", "Long")]
    [InlineData(LandScale.Large)]
    [InlineData(LandScale.VeryLarge)]
    public void A_walker_comes_nearly_everywhere(LandScale scale)
    {
        for (ulong seed = 1; seed <= (scale == LandScale.Large ? Seeds : 2UL); seed++)
        {
            var land = LandOf(Of(scale, seed));
            var reached = SettlementTests.Walkable(land);
            var (open, all) = (0, 0);
            for (var r = 0; r < land.Rows; r++)
            {
                for (var c = 0; c < land.Columns; c++)
                {
                    if (land.StepCost(c, r) > 0)
                    {
                        all++;
                        open += reached[c, r] ? 1 : 0;
                    }
                }
            }
            Assert.True(open > all * 95L / 100, $"seed {seed}: {open} of {all}");
        }
    }

    [Theory]
    [MemberData(nameof(Numbers))]
    public void A_large_land_has_rich_stone_far_from_the_start(ulong seed)
    {
        var world = Of(LandScale.Large, seed);
        var start = LandOf(world).Start;
        var far = world.All<Deposit>().Select(item => (Away: double.Hypot(item.Component.Heart.X - start.X, item.Component.Heart.Z - start.Z), item.Component.Whole)).ToArray();
        Assert.Contains(far, zone => zone.Away < 200_000);
        Assert.Contains(far, zone => zone.Away is > 450_000 and < 1_000_000);
        Assert.True(far.Where(zone => zone.Away > 450_000).Max(zone => zone.Whole) > far.MinBy(zone => zone.Away).Whole * 3);
    }

    [Fact]
    public void The_neighbors_of_a_large_land_live_farther_away_and_all_of_them_fit()
    {
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            var world = Of(LandScale.Large, seed);
            var start = LandOf(world).Start;
            var away = world.All<City>().Select(item => double.Hypot(item.Component.Middle.X - start.X, item.Component.Middle.Z - start.Z)).ToArray();
            Assert.Equal(GameChoices.MostNeighbors, away.Length);
            Assert.InRange(away[0], 260_000, 560_000);
        }
    }
}
