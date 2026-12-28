using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Tests.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

public sealed class ZoneTests
{
    // A short walk, in straight steps of 2 metres. The way goes around the water, so it is longer than the line.
    private const int ShortWalk = 110;

    private static IEnumerable<(string Name, World World)> AllLands() =>
        Enumerable.Range(1, 20).Select(seed => ($"land {seed}", Lands.World((ulong)seed)))
            .Concat(NewGame.Maps.Select(name => (name, NewGame.Create(GameChoices.At(name), []))));

    [Fact, Trait("Time", "Long")]
    public void Each_land_has_three_zones_of_stone_and_the_first_one_is_a_short_walk_away()
    {
        var bad = AllLands().AsParallel().AsOrdered().Select(item =>
        {
            var steps = Lands.Steps(item.World.All<Land>().Single().Component);
            var walks = item.World.All<Deposit>().Where(zone => zone.Component.Good == Good.Stone)
                .Select(zone => Lands.Fits(item.World, BuildingType.Quarry, zone.Component.Zone, steps).Select(place => steps[place.Entrance.C, place.Entrance.R]).DefaultIfEmpty(0).Min())
                .Where(walk => walk > 0).ToArray();
            return walks.Length >= 3 && walks.Min() <= ShortWalk ? "" : $"{item.Name}: {string.Join(", ", walks)}";
        });
        Assert.Empty(bad.Where(text => text.Length > 0));
    }

    [Fact]
    public void The_near_zone_is_small_and_poor_and_a_far_one_is_large_and_rich()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var land = Lands.Of(seed);
            var zones = Lands.World(seed).All<Deposit>().Select(item => item.Component).Where(zone => zone.Good == Good.Stone).OrderBy(zone => Digging.Apart(zone.Heart, land.Start)).ToArray();
            Assert.All(zones.Skip(1), far =>
            {
                Assert.True(far.Whole > 2 * zones[0].Whole);
                Assert.True(land.RichnessAt(far.Heart.X, far.Heart.Z) > land.RichnessAt(zones[0].Heart.X, zones[0].Heart.Z));
            });
        }
    }

    [Fact, Trait("Time", "Long")]
    public void A_zone_gets_poor_to_its_border_and_is_no_circle()
    {
        var isLong = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var land = Lands.Of(seed);
            foreach (var zone in Lands.World(seed).All<Deposit>().Select(item => item.Component).Where(zone => zone.Good == Good.Stone))
            {
                var corners = Lands.Corners(land).Select(at => new Position(at.C * Land.CellSize, at.R * Land.CellSize))
                    .Where(at => land.ZoneAt(at.X, at.Z) == zone.Zone).ToArray();
                Assert.All(corners, at => Assert.Equal(Ground.Stone, land.GroundAt(at.X, at.Z)));
                var byWay = corners.OrderBy(at => Digging.Apart(at, zone.Heart)).ToArray();
                double Mean(IEnumerable<Position> some) => some.Average(at => land.RichnessAt(at.X, at.Z));
                Assert.True(Mean(byWay.Take(byWay.Length / 5)) > Mean(byWay.TakeLast(byWay.Length / 5)) + 20);

                // The most distant corner of a circle is one radius away.
                var radius = Math.Sqrt(corners.Length * 4 / Math.PI);
                isLong += Digging.Apart(byWay[^1], zone.Heart) > 1.3 * radius ? 1 : 0;
            }
        }
        Assert.True(isLong > 25, $"{isLong} of 80 zones are longer than a circle");
    }

    [Theory, Trait("Time", "Long")]
    [InlineData("")]
    [InlineData("athens")]
    public void The_choice_of_the_materials_changes_the_amounts_and_not_the_land(string place)
    {
        (string Land, int[] Units) Of(Materials materials)
        {
            var world = NewGame.Create((place == "" ? GameChoices.Land(3) : GameChoices.At(place)) with { Materials = materials }, []);
            return (world.All<Land>().Single().Component.ToString(), [.. world.All<Deposit>().Select(item => item.Component.Left)]);
        }
        var (plenty, scarce) = (Of(Materials.Plenty), Of(Materials.Scarce));
        Assert.Equal(plenty.Land, scarce.Land);
        Assert.All(plenty.Units.Zip(scarce.Units), pair => Assert.Equal(pair.First / 8, pair.Second));
        Assert.Equal(plenty.Units, Of(Materials.Endless).Units);
    }

    // The next material is only a row here. A good of the game stands for it, and its people dig it in the building of the quarry.
    [Fact]
    public void The_land_and_the_digging_need_only_a_row_for_a_second_material()
    {
        var salt = new MaterialKind
        {
            Good = Good.Flour,
            Ground = Ground.Sand,
            Habitats = [new(500, 30_000, 0, 20, 8_000, 40_000)],
            Zones = [new(500, 150, 80, 40), new(900, 300, 100, 40)],
            Yield = 400,
        };
        var diggers = (Civilization)210;
        PeopleKinds.Add(diggers, new(
            new()
            {
                { BuildingType.Quarry, shared => shared with { Recipes = [shared.Recipe! with { Out = Good.Flour }] } },
                BuildingType.Store,
            },
            ["Salt Field"], []));
        var world = new World(5, []);
        LandGenerator.Fill(world, 5, kinds: [MaterialKinds.Stone, salt]);
        Culture.Settle(world, diggers);
        var land = world.All<Land>().Single().Component;
        var zones = world.All<Deposit>().Select(item => item.Component).ToLookup(zone => zone.Good);
        Assert.Equal((4, 2), (zones[Good.Stone].Count(), zones[Good.Flour].Count()));
        Assert.All(zones[Good.Flour], zone => Assert.InRange(land.FreshWaterDistance(zone.Heart.X, zone.Heart.Z), 8_000, 40_000));

        var steps = Lands.Steps(land);
        var pit = Lands.Fits(world, BuildingType.Quarry, zones[Good.Flour].First().Zone, steps, diggers).First();
        Assert.Empty(Lands.Fits(world, BuildingType.Quarry, zones[Good.Stone].First().Zone, steps, diggers));
        Assert.Empty(Lands.Fits(world, BuildingType.Quarry, zones[Good.Flour].First().Zone, steps));
        var left = zones[Good.Flour].First().Left;
        Assert.Equal(3, Digging.Take(world, pit, 3));
        Assert.Equal(left - 3, Digging.Under(world, pit)!.Value.Deposit.Left);
    }
}
