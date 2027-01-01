using System.Collections.Concurrent;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Terrain.Maps;
using Xunit;

namespace Terra.Sim.Tests.Terrain.Maps;

public sealed class RealMapTests
{
    private static readonly ConcurrentDictionary<string, Lazy<World>> Worlds = new();

    public static TheoryData<string> Names => [.. NewGame.Maps];

    // No test changes this world.
    private static World WorldOf(string name) => Worlds.GetOrAdd(name, key => new(() => NewGame.Create(GameChoices.At(key), []))).Value;

    private static Land LandOf(string name) => WorldOf(name).All<Land>().Single().Component;

    [Fact]
    public void The_game_has_its_six_real_places() => Assert.Equal(["alexandria", "athens", "barcelona", "carthage", "latium", "naples"], NewGame.Maps);

    [Fact]
    public void An_unknown_name_says_which_maps_there_are() =>
        Assert.Contains("carthage, latium", Assert.Throws<ArgumentException>(() => NewGame.Create(GameChoices.At("atlantis"), [])).Message);

    [Theory]
    [MemberData(nameof(Names))]
    public void The_same_name_gives_the_same_world(string name) =>
        Assert.Equal(WorldOf(name).StateHash(), NewGame.Create(GameChoices.At(name), []).StateHash());

    // Places in metres from the north-west corner. Rome is in the middle, and one metre is about 65 real ones.
    [Fact]
    public void Latium_has_its_sea_its_plain_and_its_mountains_in_the_right_places()
    {
        var land = LandOf("latium");
        Ground At(int x, int z) => land.GroundAt(x * 1000, z * 1000);
        int High(int x, int z) => land.HeightRange((x - 60) * 1000, (z - 60) * 1000, 120_000, 120_000).High;
        Assert.Equal(Ground.Sea, At(150, 1300));
        Assert.Equal(Ground.Sea, At(100, 700));
        Assert.NotEqual(Ground.Sea, At(100, 300));
        Assert.NotEqual(Ground.Sea, At(1400, 1450));
        Assert.True(High(1070, 1010) > 30_000, "the Alban hills");
        Assert.True(High(1270, 500) > 40_000, "the mountains behind Tibur");
        Assert.InRange(High(900, 700), 0, 15_000);
    }

    // Places in metres from the north-west corner, that a person who knows the coast looks for first.
    [Theory]
    [InlineData("athens", 400, 900, true, "the Saronic Gulf")]
    [InlineData("athens", 260, 680, false, "Salamis")]
    [InlineData("athens", 280, 1260, false, "Aegina")]
    [InlineData("athens", 1400, 700, true, "the sea of Marathon")]
    [InlineData("carthage", 600, 1000, true, "the Gulf of Tunis")]
    [InlineData("carthage", 1400, 600, false, "Cape Bon")]
    [InlineData("carthage", 200, 600, false, "the plain of the Medjerda")]
    [InlineData("carthage", 1450, 1400, true, "the sea behind Cape Bon")]
    [InlineData("alexandria", 400, 400, true, "the sea of Alexandria")]
    [InlineData("alexandria", 1010, 480, true, "the bay of Abu Qir")]
    [InlineData("alexandria", 1370, 230, false, "the cape of Rosetta")]
    [InlineData("alexandria", 720, 640, false, "the drained lake of Abu Qir")]
    [InlineData("barcelona", 800, 1200, true, "the sea before Barcino")]
    [InlineData("barcelona", 637, 1185, false, "Montjuïc")]
    [InlineData("barcelona", 400, 1350, false, "the delta of the Llobregat")]
    [InlineData("barcelona", 1393, 545, false, "Iluro, on the straight coast to the north-east")]
    [InlineData("barcelona", 1300, 800, true, "the sea before that coast")]
    public void The_coast_is_where_it_is_on_the_earth(string name, int x, int z, bool isSea, string place) =>
        Assert.True((LandOf(name).GroundAt(x * 1000, z * 1000) == Ground.Sea) == isSea, place);

    // One metre is about 33 real ones, and about 20 in the city.
    [Fact]
    public void Barcelona_lies_between_its_mountains_its_hill_and_two_rivers()
    {
        var land = LandOf("barcelona");
        int High(int x, int z) => land.HeightRange((x - 60) * 1000, (z - 60) * 1000, 120_000, 120_000).High;
        Assert.True(High(518, 940) > 38_000, "Tibidabo");
        Assert.InRange(High(637, 1185), 14_000, 30_000);

        // Collserola is one ridge, from Sant Pere Màrtir in the south to the slopes before the Besòs.
        Assert.All(Enumerable.Range(0, 11).Select(i => 840 + (i * 20)), z =>
            Assert.True(Enumerable.Range(220, 81).Max(x => land.HeightAt(x * 2_000, z * 1_000)) > 20_000, $"row {z}"));
        Assert.InRange(land.HeightAt(650_000, 1_010_000), 0, 8_000);
        Assert.InRange(High(800, 560), 0, 15_000);

        // On the row of the village, the Llobregat is behind Collserola, and the Besòs in the north-east.
        var (llobregat, besos) = (RealMap.Load("barcelona").Rivers[0].Line, RealMap.Load("barcelona").Rivers[1].Line);
        Assert.True(llobregat.MinBy(at => Math.Abs(at.Z - land.Start.Z)).X < 400_000);
        Assert.All(besos, at => Assert.True(at.X > 700_000 && at.Z < land.Start.Z));
        Assert.All(new[] { llobregat, besos }, river => Assert.Equal(Ground.Sea, land.GroundAt(river[^1].X, river[^1].Z)));
    }

    [Fact]
    public void Rome_has_seven_hills_beside_the_tiber()
    {
        var land = LandOf("latium");
        // The tops, in cells. Between two of them there is always lower ground.
        var tops = Lands.Corners(land)
            .Where(at => Math.Abs(at.C - 400) < 60 && Math.Abs(at.R - 380) < 60)
            .Where(at => Enumerable.Range(0, 17 * 17).All(i =>
                (land.CornerHeight(at.C + (i % 17) - 8, at.R + (i / 17) - 8), -i).CompareTo((land.CornerHeight(at.C, at.R), -144)) <= 0))
            .Where(at => land.CornerHeight(at.C, at.R) - land.HeightRange((at.C - 14) * 2000, (at.R - 14) * 2000, 56_000, 56_000).Low > 4_000)
            .ToArray();
        Assert.True(tops.Length == 7, string.Join(' ', tops));
        // The Tiber flows west of them all, and close to the nearest one.
        var (west, row) = tops.Min();
        Assert.Contains(Enumerable.Range(west - 40, 40), c => Lands.IsRiver(land, c, row));
        Assert.All(tops, top => Assert.DoesNotContain(Enumerable.Range(top.C, 100), c => Lands.IsRiver(land, c, top.R)));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void The_river_goes_down_to_the_sea(string name)
    {
        var land = LandOf(name);
        Assert.True(RiverTests.NeverRises(land).Length > 500);
        RiverTests.BanksHold(land);
        RiverTests.WaterHasNoStep(land);
        RiverTests.WaterIsGiven(land);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void The_village_stands_near_its_city_with_a_field_water_wood_and_stone(string name)
    {
        var (world, land, map) = (WorldOf(name), LandOf(name), RealMap.Load(name));
        long Away(Position at)
        {
            long across = at.X - land.Start.X;
            long down = at.Z - land.Start.Z;
            return WholeMath.Root((across * across) + (down * down));
        }
        Assert.InRange(Away(map.City), 0, 100_000);
        Assert.InRange(land.FreshWaterDistance(land.Start.X, land.Start.Z), 30_000, 120_000);
        var (low, high) = land.HeightRange(land.Start.X - 20_000, land.Start.Z - 20_000, 40_000, 40_000);
        Assert.InRange(high - low, 0, 4_000);
        Assert.Equal(30, world.All<Field>().Single().Component.Cells.Count);
        Assert.Contains(world.All<StoneOutcrop>(), rock => Away(world.Get<Position>(rock.Entity)) < 200_000);
        Assert.True(world.All<Tree>().Count(tree => Away(world.Get<Position>(tree.Entity)) < 200_000) > 200);
        WalkingTests.AllCanBeReached(world);
    }

    // The middle of a river is too deep to walk, but not in its fords.
    [Theory]
    [MemberData(nameof(Names))]
    public void A_walker_can_cross_each_river_at_its_fords(string name)
    {
        var land = LandOf(name);
        var reached = SettlementTests.Walkable(land);
        Assert.All(RealMap.Load(name).Rivers, river => Assert.Equal(river.Fords, FordsOf(land, reached, river.Line)));
    }

    private static int FordsOf(Land land, bool[,] reached, IEnumerable<(int X, int Z)> river)
    {
        var middle = river
            .Where(at => at.X >= 0 && at.Z >= 0 && at.X < land.Columns * Land.CellSize && at.Z < land.Rows * Land.CellSize)
            .Where(at => land.GroundAt(at.X, at.Z) == Ground.River)
            .Select(at => reached[at.X / Land.CellSize, at.Z / Land.CellSize])
            .ToArray();
        return middle.Zip(middle.Skip(1)).Count(pair => !pair.First && pair.Second);
    }

    [Fact]
    public void The_plants_of_the_place_decide_the_trees()
    {
        // On a map from a number, only high ground has pines. The Mediterranean has some at each height.
        var (world, land) = (WorldOf("latium"), LandOf("latium"));
        int Pines(Func<int, bool> isHere)
        {
            var trees = world.All<Tree>().Where(tree => world.Get<Position>(tree.Entity) is var at && isHere(land.HeightAt(at.X, at.Z))).ToArray();
            return trees.Count(tree => tree.Component.Kind == TreeKind.Pine) * 100 / trees.Length;
        }
        Assert.InRange(Pines(height => height < 15_000), 15, 50);
        Assert.InRange(Pines(height => height > 21_000), 5, 50);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(60)]
    [InlineData(5_000)]
    [InlineData(-1)]
    public void A_file_that_is_not_whole_is_refused(int length)
    {
        var bytes = BytesOf("naples");
        Assert.Throws<InvalidDataException>(() => RealMap.Read(length < 0 ? [.. bytes, 0] : bytes[..length]));
    }

    // Alexandria has a river in its south-east. The other one here is new, far from it in the west.
    [Fact]
    public void A_map_can_have_more_than_one_river()
    {
        var known = RealMap.Load("alexandria").Rivers;
        const int fords = 3;
        List<(int X, int Z)> line = [.. Enumerable.Range(0, 600).Select(metre => (250_000 + (metre * 50), 1_240_000 - (metre * 1_000)))];
        // The list of the rivers is the last part of the file: its count, and then the fords, the count of the places and the places of each river.
        var bytes = BytesOf("alexandria");
        var rivers = bytes.Length - known.Sum(river => 8 + (8 * river.Line.Count)) - 4;
        bytes[rivers] = 2;
        var map = RealMap.Read([.. bytes, .. Ints([fords, line.Count, .. line.SelectMany(at => (int[])[at.X, at.Z])])]);
        Assert.Equal([known[0].Line, line], map.Rivers.Select(river => river.Line));
        Assert.Equal([2, fords], map.Rivers.Select(river => river.Fords));

        var world = new World(1, []);
        LandGenerator.Fill(world, map);
        var land = world.All<Land>().Single().Component;
        Assert.Equal(Ground.River, land.GroundAt(260_000, 1_040_000));
        Assert.Equal(0, land.FreshWaterDistance(260_000, 1_040_000));
        Assert.Equal(fords, FordsOf(land, SettlementTests.Walkable(land), line));
        RiverTests.NeverRises(land);
        RiverTests.BanksHold(land);
        RiverTests.WaterHasNoStep(land);
    }

    private static IEnumerable<byte> Ints(IEnumerable<int> values) => values.SelectMany(BitConverter.GetBytes);

    private static byte[] BytesOf(string name)
    {
        using var file = typeof(RealMap).Assembly.GetManifestResourceStream($"{name}.map")!;
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        return bytes;
    }
}
