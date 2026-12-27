using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Water;

public sealed class WaterTests
{
    private const int Year = Calendar.TicksPerYear;
    private static readonly Climate Desert = new(10, 0, 10, 10, 0, 1);

    // The river is at the west edge. The farm is far from it.
    private static SmallTown Dry(Climate? climate = null, Func<int, int, int>? height = null) =>
        new(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, height, climate: climate ?? Desert);

    private static CellList Row(int from, int to, int row) => new(Enumerable.Range(from, to - from + 1).Select(c => new Cell(c, row)));

    private static void Dig(SmallTown town, CellList cells) => Canals.Found(town.World, cells, true, 0);

    [Fact]
    public void In_a_dry_land_only_a_field_beside_a_canal_gives_a_full_harvest()
    {
        var (far, near) = (Dry(), Dry());
        far.Farm(60, 40, 30);
        near.Farm(60, 40, 30);
        Dig(near, Row(4, 58, 47));
        foreach (var town in new[] { far, near })
        {
            town.Run(1);
            foreach (var (entity, plot) in town.World.All<Plot>())
            {
                town.World.Set(entity, plot.Sow(town.World.Now));
            }
            town.Run(Calendar.TicksPerDay * 3 / 2);
        }
        Assert.All(near.World.All<Plot>(), item => Assert.Equal(PlotStage.Ripe, item.Component.Stage(near.World)));
        Assert.All(far.World.All<Plot>(), item => Assert.InRange(item.Component.Growth(far.World), 1, 250));
    }

    [Fact]
    public void The_growth_is_the_same_as_before_when_a_field_has_enough_water()
    {
        var plot = new Plot(1, 80, 500);
        for (var now = 500L; now < Year * 2; now += 777)
        {
            var old = Math.Min(1000, (Clock.WarmTicks(now) - Clock.WarmTicks(500)) * 10 * 80 / (Calendar.TicksPerDay * 3 / 4));
            Assert.Equal(old, plot.Growth(now, Climate.Wet));
        }
    }

    [Fact]
    public void New_water_never_changes_what_already_grew()
    {
        var thirsty = new Plot(1, 80, 0) { Water = 20 };
        var before = thirsty.Growth(3_000, Desert);
        var wet = thirsty.WithWater(100, 3_000, Desert);
        Assert.Equal(before, wet.Growth(3_000, Desert));
        Assert.True(wet.Growth(4_000, Desert) - before > 2 * (thirsty.Growth(4_000, Desert) - before));
        Assert.Equal(0, wet.Clear().Growth(9_000, Desert));
        Assert.Equal(0, wet.Sow(9_000).Growth(9_000, Desert));
        Assert.True(new Plot(1, 80, -1).WithWater(5, 100, Desert).IsBare);
    }

    [Fact]
    public void The_effect_of_a_water_place_ends_with_the_distance()
    {
        var kind = WaterPlaces.Of(WaterPlaceType.Canal);
        Assert.Equal(100, kind.At(0));
        Assert.Equal(100, kind.At(kind.Full));
        Assert.InRange(kind.At((kind.Full + kind.Reach) / 2), 45, 55);
        Assert.Equal(0, kind.At(kind.Reach));
        var land = Placement.TheLand(Dry().World);
        Assert.Equal((WaterPlaceType.River, 100), WaterPlaces.Best(land, [], new(6, 10)));
        Assert.Equal((WaterPlaceType.Canal, 100), WaterPlaces.Best(land, [new(60, 10)], new(62, 10)));
        Assert.Null(WaterPlaces.Best(land, [], new(70, 10)));
    }

    [Fact]
    public void A_dry_year_comes_sometimes_but_never_early_and_never_twice()
    {
        var years = Enumerable.Range(1, 40).SelectMany(seed => Enumerable.Range(0, 60)
            .Select(year => (Year: year, IsDry: Climate.For(null, (ulong)seed).IsDry(year), Next: Climate.For(null, (ulong)seed).IsDry(year + 1)))).ToArray();
        Assert.InRange(years.Count(item => item.IsDry) * 100 / years.Length, 8, 20);
        Assert.DoesNotContain(years, item => item.IsDry && (item.Year < 2 || item.Next));
        Assert.DoesNotContain(Enumerable.Range(0, 60), year => Climate.Wet.IsDry(year));
    }

    [Fact]
    public void Each_real_map_has_its_rain_and_an_old_save_has_enough()
    {
        Assert.Equal(100, Climate.For("latium", 1).UsualSupply(0));
        Assert.Equal(100, Climate.For(null, 1).UsualSupply(0));
        Assert.True(Climate.For("alexandria", 1).UsualSupply(0) < 25);
        Assert.InRange(Climate.For("athens", 1).UsualSupply(0), 50, 90);
        Assert.Equal(Climate.Wet, Climate.Of(new SmallTown().World));
    }

    [Fact]
    public void The_first_village_of_a_dry_land_has_a_canal_and_the_one_of_a_wet_land_has_none()
    {
        var egypt = NewGame.Create(GameChoices.At("alexandria") with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        Assert.NotEmpty(egypt.All<Channel>());
        Assert.All(egypt.All<Channel>(), item => Assert.True(item.Component.HasWater));
        Assert.All(egypt.All<Field>(), item => Assert.True(Climate.Of(egypt).UsualSupply(item.Component.Water(egypt)) >= Climate.Poor));
        Assert.Empty(NewGame.Create(GameChoices.Land(1), GameRules.Systems()).All<Channel>());
    }

    [Fact]
    public void The_player_reads_about_a_dry_field_and_about_a_dry_year()
    {
        var town = Dry();
        town.Farm(60, 40, 30);
        town.Person(50, 50);
        town.World.Set(town.World.All<Sim.Citizens.Citizen>()[0].Entity, Sim.Living.Needs.Fresh);
        bool Has(SmallTown at, NoticeKind kind) => at.World.All<Notice>().Any(item => item.Component.Kind == kind);
        town.Run(100);
        Assert.True(Has(town, NoticeKind.DryFields));
        Dig(town, Row(4, 58, 47));
        town.Run(100);
        Assert.False(Has(town, NoticeKind.DryFields));

        // A year that is dry, for a field that lives from the rain.
        var seed = Enumerable.Range(1, 99).First(seed => Climate.For(null, (ulong)seed).IsDry(2));
        foreach (var isNear in new[] { false, true })
        {
            var rain = Dry(Climate.For(null, (ulong)seed));
            rain.Farm(isNear ? 10 : 60, 40, 30);
            rain.Person(50, 50);
            rain.World.Set(rain.World.All<Sim.Citizens.Citizen>()[0].Entity, Sim.Living.Needs.Fresh);
            var late = World.Restore(GameRules.Systems(), 2 * Year, rain.World.NextId, 1, [.. rain.World.Stores]);
            for (var i = 0; i < 100; i++)
            {
                late.Tick();
            }
            Assert.Equal(!isNear, late.All<Notice>().Any(item => item.Component.Kind == NoticeKind.DryYear));
        }
    }
}
