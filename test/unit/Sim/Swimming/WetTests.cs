using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Swimming;

// Who goes into water gets wet, and time or a fire dries the clothes.
public sealed class WetTests
{
    private const int Winter = 3 * Calendar.TicksPerSeason;

    // Deep water in the west, and shallow water in the south: 0.3 m under the surface.
    private static SmallTown WithWater() =>
        new(ground: (c, r) => c is >= 10 and <= 13 ? Ground.River : Ground.Grass);

    private static Wet? WetOf(SmallTown town, Entity person) => town.World.TryGet<Wet>(person, out var wet) ? wet : null;

    private static Entity Swimmer(SmallTown town, Needs? needs = null)
    {
        var person = town.Settler(8, 30, needs: needs);
        town.World.Set(person, new Terra.Sim.Work.Controlled());
        town.Do(person, Act.StrideTo(SmallTown.At(16, 30)));
        return person;
    }

    [Fact]
    public void A_swim_makes_the_whole_body_wet_and_time_dries_it()
    {
        var town = WithWater();
        var person = Swimmer(town);
        Assert.True(WetOf(town, person)?.IsWhole);
        var ticks = town.Until(() => WetOf(town, person) is null, 3_000);
        Assert.InRange(ticks, 600, 2_000);
    }

    [Fact]
    public void A_person_on_dry_ground_stays_dry()
    {
        var town = WithWater();
        var person = town.Puppet(20, 30);
        town.Do(person, Act.StrideTo(SmallTown.At(30, 30)));
        Assert.Null(WetOf(town, person));
    }

    [Fact]
    public void In_a_ford_only_the_legs_get_wet_and_they_dry_sooner()
    {
        var town = new SmallTown(height: (c, _) => c is >= 30 and <= 33 ? 4_700 : 5_000, water: (c, _) => c is >= 30 and <= 33 ? 5_000 : Land.NoWater);
        var person = town.Puppet(27, 30);
        town.Do(person, Act.StrideTo(SmallTown.At(36, 30)));
        Assert.False(WetOf(town, person)?.IsWhole ?? true);
        Assert.InRange(town.Until(() => WetOf(town, person) is null, 3_000), 100, 600);
    }

    [Fact]
    public void A_bridge_keeps_the_feet_dry()
    {
        var town = WithWater();
        Construction.Found(town.World, Crossings.Plan(town.World, BuildingType.Footbridge, new(8, 30), 1), true);
        var person = town.Puppet(6, 30);
        var bridge = town.World.All<Building>()[0].Component;
        var (west, east) = (Crossings.Mouths(bridge).MinBy(cell => cell.C), Crossings.Mouths(bridge).MaxBy(cell => cell.C));
        town.World.Set(person, west.Center);
        town.Do(person, Act.WalkTo(east.Center));
        Assert.Equal(east, Cell.Of(town.World.Get<Position>(person)));
        Assert.Null(WetOf(town, person));
    }

    [Fact]
    public void In_winter_a_wet_body_gets_cold_faster_but_the_water_alone_kills_nobody()
    {
        int After(bool swims, int warmth)
        {
            var town = WithWater();
            town.WaitUntil(Winter + 100);
            var person = town.Settler(16, 30, needs: Needs.Fresh with { Warmth = warmth });
            if (swims)
            {
                town.World.Set(person, new Wet(town.World.Now + 2_000, true));
            }
            town.World.Set(person, new Terra.Sim.Work.Controlled());
            town.Run(1_000);
            return town.NeedsOf(person).Warmth;
        }
        Assert.True(After(true, 1_000) < After(false, 1_000) - 100);
        Assert.Equal(After(false, 300), After(true, 300));
    }

    [Fact]
    public void A_fire_dries_the_clothes_much_faster()
    {
        var town = WithWater();
        var home = town.Building(BuildingType.Hut, 30, 30, 0, (Good.Wood, 5));
        town.WaitUntil(Winter + 100);
        var person = town.Settler(30, 36, needs: Needs.Fresh with { Warmth = 500 });
        town.World.Set(person, new Resident(home.Id));
        town.World.Set(person, new Wet(town.World.Now + 2_400, true));
        Assert.InRange(town.Until(() => WetOf(town, person) is null, 2_400), 1, 1_400);
        Assert.True(town.IsIn(person, home.Id));
    }

    [Fact]
    public void Clothes_dry_much_slower_in_winter()
    {
        long Left(bool isWinter)
        {
            var town = WithWater();
            town.WaitUntil(isWinter ? Winter + 100 : 100);
            return WetOf(town, Swimmer(town))!.Until - town.World.Now;
        }
        Assert.InRange(Left(true), Left(false) * 3 / 2, Left(false) * 5 / 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void In_winter_a_soaked_person_goes_to_the_fire_before_the_cold_is_dangerous(bool isSoaked)
    {
        var town = WithWater();
        var home = town.Building(BuildingType.Hut, 30, 30, 0, (Good.Wood, 5));
        town.WaitUntil(Winter + 100);
        var person = town.Settler(30, 36, needs: Needs.Fresh with { Warmth = 650 });
        town.World.Set(person, new Resident(home.Id));
        if (isSoaked)
        {
            town.World.Set(person, new Wet(town.World.Now + 2_400, true));
        }
        var goes = false;
        for (var i = 0; i < 300; i++)
        {
            town.Run(1);
            goes |= town.World.TryGet<Terra.Sim.Work.Errand>(person, out var errand) && errand.Kind == Terra.Sim.Work.ErrandKind.Warm;
        }
        Assert.Equal(isSoaked, goes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_canal_wets_the_legs_but_a_road_over_it_does_not(bool hasRoad)
    {
        var town = new SmallTown(64, (c, _) => c < 4 ? Ground.River : Ground.Grass);
        for (var c = 4; c <= 12; c++)
        {
            town.Building(BuildingType.Canal, c, 30);
        }
        if (hasRoad)
        {
            town.Building(BuildingType.Road, 10, 30);
        }
        town.Run(50);
        var person = town.Puppet(10, 27);
        town.Do(person, Act.StrideTo(SmallTown.At(10, 33)));
        Assert.Equal(new Cell(10, 33), Cell.Of(town.World.Get<Position>(person)));
        Assert.Equal(hasRoad ? null : false, WetOf(town, person)?.IsWhole);
    }
}
