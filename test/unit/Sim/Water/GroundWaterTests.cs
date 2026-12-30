using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Water;

public sealed class GroundWaterTests
{
    private static readonly Climate Dry = new(20, 10, 15, 30, 0, 3);

    // A river in the west, and then a wide plain.
    private static SmallTown Plain() => new(200, ground: (c, _) => c < 6 ? Ground.River : Ground.Grass, climate: Dry);

    private static Building Well(int c, int r) => new(BuildingType.Well, c, r, 0);

    private static Building Find(SmallTown town, WaterBelow water) =>
        (from c in Enumerable.Range(5, 90) from r in Enumerable.Range(5, 90) select Well(c * 2, r * 2))
        .First(place => LandGifts.WaterUnder(town.World, place) == water && Placement.Check(town.World, place with { Type = BuildingType.Hut }, Ownership.FirstCity) == Refusal.None);

    [Fact]
    public void Water_is_near_beside_a_river_and_a_dry_plain_has_only_some_spots_of_it()
    {
        var town = Plain();
        Assert.All(Enumerable.Range(10, 180), r => Assert.Equal(WaterBelow.Near, GroundWater.At(town.World, SmallTown.At(16, r))));
        var far = (from c in Enumerable.Range(140, 60) from r in Enumerable.Range(0, 200) select GroundWater.At(town.World, SmallTown.At(c, r))).ToArray();
        Assert.InRange(far.Count(water => water == WaterBelow.None) * 100 / far.Length, 60, 98);
    }

    [Fact]
    public void Only_a_well_needs_the_water_and_the_click_and_the_order_say_the_same()
    {
        var town = Plain();
        town.Know(BuildingType.Well);
        var dry = Find(town, WaterBelow.None);
        Assert.Equal(Refusal.NoGroundWater, Placement.Check(town.World, dry, Ownership.FirstCity));
        Assert.Equal(Refusal.None, Placement.Check(town.World, Find(town, WaterBelow.Near), Ownership.FirstCity));
        Assert.Equal(Refusal.None, Placement.Check(town.World, Find(town, WaterBelow.Deep), Ownership.FirstCity));
        town.Order(new PlaceBuilding(dry.Type, dry.Column, dry.Row, 0));
        town.Run(1);
        Assert.Equal(Refusal.NoGroundWater, town.World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact, Trait("Time", "Long")]
    public void A_deep_well_costs_more_work_and_gives_its_water_slower()
    {
        var town = Plain();
        (int Build, int Buckets) Work(WaterBelow water)
        {
            var place = Find(town, water);
            var site = town.Site(place.Type, place.Column, place.Row);
            town.World.Set(site, new Stock(place.Kind.Cost));
            var build = 0;
            for (; town.World.Has<Site>(site); build++)
            {
                Construction.Build(town.World, site, 1_000);
            }
            var person = town.Person(place.Entrance.C, place.Entrance.R);
            town.World.Set(person, new Job(site.Id, true));
            town.Run(400);
            return (build, town.World.Get<Stock>(site).Held[Good.Water]);
        }
        var (near, deep) = (Work(WaterBelow.Near), Work(WaterBelow.Deep));
        Assert.Equal((40, 67), (near.Build, deep.Build));
        Assert.True(deep.Buckets > 0 && near.Buckets > deep.Buckets, $"{near} {deep}");
    }

    [Fact, Trait("Time", "Long")]
    public void Each_start_has_places_for_a_well_in_a_short_walk()
    {
        var worlds = NewGame.Maps.Select(map => (Name: map, World: NewGame.Create(GameChoices.Land(0) with { Place = map }, [])))
            .Concat(Enumerable.Range(1, 20).Select(seed => (Name: $"{seed}", World: Lands.World((ulong)seed))));
        Assert.All(worlds, land =>
        {
            var middle = Cell.Of(Placement.TheLand(land.World).Start);
            var type = Culture.PeopleOf(land.World).First(Role.Water);
            var places = from r in Enumerable.Range(-30, 61)
                         from c in Enumerable.Range(-30, 61)
                         where (r * r) + (c * c) <= 900
                         select Culture.Plan(land.World, type, middle.C + c, middle.R + r, 0);
            var good = places.Count(place => LandGifts.Percent(land.World, place) == 100 && Placement.Check(land.World, place, Ownership.FirstCity) == Refusal.None);
            Assert.True(good >= 40, $"{land.Name}: {good}");
        });
    }

    [Fact]
    public void A_copy_of_the_world_has_the_same_water()
    {
        var world = Lands.World(3);
        var other = NewGame.Create(GameChoices.Land(3), []);
        for (var i = 0; i < 2_000; i++)
        {
            var at = SmallTown.At(i * 7 % 384, i * 13 % 384);
            Assert.Equal(GroundWater.At(world, at), GroundWater.At(other, at));
        }
    }
}
