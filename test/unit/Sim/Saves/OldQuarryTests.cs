using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 49, the large quarry gave small stones, and a temple cost 30 of them. Before format 50, nothing needed bricks.
public sealed class OldQuarryTests
{
    private static World Open(World old)
    {
        var saved = OldBars.Undo(SavedWorld.Of(SaveFile.Payload(old)));

        // People held the knowledge until format 52.
        saved.AddField(typeof(Learning).FullName!, "Holders", _ => null);
        saved.AddField(typeof(Learning).FullName!, "LostAt", _ => -1L);
        // Until format 57, three steps stood for all prices.
        Swap("Terra.Sim.Money.Budget", ["Prices"], ["Food", "Fuel", "Comfort"], 1L);
        Swap("Terra.Sim.Money.PurseDay", ["AtBase", "AtOwn"], ["Food", "Fuel", "Comfort"], 0L);
        Swap("Terra.Sim.Money.NearShops", ["FirstWay", "SecondWay", "ThirdWay"], [], 0L);
        foreach (var step in SaveSteps.All.Skip(48 - 1))
        {
            step(saved);
        }
        return saved.Build(GameRules.Systems());

        void Swap(string kind, string[] now, string[] before, long value)
        {
            foreach (var field in now)
            {
                saved.DropField(kind, field);
            }
            foreach (var field in before)
            {
                saved.AddField(kind, field, _ => value);
            }
        }
    }

    // The door of the old quarry, 6 cells wide and 5 deep.
    private static Cell OldDoor(int turn) => turn switch { 0 => new(43, 25), 1 => new(39, 23), 2 => new(43, 19), _ => new(45, 23) };

    private static Position OldMiddle(int turn) => turn % 2 == 0 ? new(86_000, 45_000) : new(85_000, 46_000);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void An_old_quarry_is_a_pit_at_the_same_door_and_keeps_its_stones(int turn)
    {
        var town = new SmallTown(ground: (c, _) => c >= 36 ? Ground.Stone : Ground.Grass);
        var quarry = town.Building(BuildingType.Quarry, 40, 20, turn, (Good.Stone, 11), (Good.StonePick, 2));
        town.World.Set(quarry, OldMiddle(turn));
        var world = Open(town.World);
        var pit = world.Get<Building>(quarry);
        Assert.Equal((OldDoor(turn), pit.Middle), (pit.Entrance, world.Get<Position>(quarry)));
        Assert.All(pit.Cells(), cell => Assert.True(cell.C >= 40 && cell.R >= 20 && cell.C < 40 + (turn % 2 == 0 ? 6 : 5) && cell.R < 20 + (turn % 2 == 0 ? 5 : 6), $"{cell}"));
        Assert.Equal(11, SmallTown.TotalOf(world, Good.Stone));
        Assert.Equal(Good.Stone, pit.Kind.Recipe!.Out);
    }

    // The player sent the last one, so another person goes.
    [Fact]
    public void The_third_worker_of_an_old_quarry_is_free_for_other_work()
    {
        var town = new SmallTown(ground: (c, _) => c >= 36 ? Ground.Stone : Ground.Grass);
        var quarry = town.Building(BuildingType.Quarry, 40, 20);
        Entity[] people = [.. Enumerable.Range(0, 3).Select(i => town.Person(36 + i, 30))];
        for (var i = 0; i < 3; i++)
        {
            town.World.Set(people[i], new Job(quarry.Id, true) { IsFixed = i == 2 });
        }
        Assert.Equal([people[0], people[2]], HireSystem.Workers(Open(town.World), quarry).OrderBy(person => person.Id));
    }

    // A slanted building turns around its middle.
    [Fact]
    public void A_slanted_quarry_stays_on_its_old_ground()
    {
        var town = new SmallTown(ground: (c, _) => c >= 36 ? Ground.Stone : Ground.Grass);
        var quarry = town.Building(BuildingType.Quarry, 40, 20);
        town.World.Set(quarry, town.World.Get<Building>(quarry) with { Slant = new(30, 400, -300) });
        town.World.Set(quarry, new Position(86_400, 44_700));
        var world = Open(town.World);
        var pit = world.Get<Building>(quarry);
        Assert.Equal(pit.Middle, world.Get<Position>(quarry));
        Assert.True(Digging.Apart(pit.Middle, new(86_400, 44_700)) <= 2);
    }

    // Nine tenths of the old work are done, and all 6 logs came. The pit costs 4, and 2 of them come back.
    [Fact]
    public void A_half_built_quarry_gets_ready_and_gives_the_logs_back_that_it_does_not_need()
    {
        var town = new SmallTown(ground: (c, _) => c >= 36 ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 10, 20);
        var site = town.Site(BuildingType.Quarry, 40, 20);
        town.World.Set(site, OldMiddle(0));
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 6))));
        town.World.Set(site, new WorkDone(45_000));
        town.World.Set(town.Person(38, 30), new Job(site.Id, true));
        var world = Open(town.World);
        for (var i = 0; i < 3_000 && !Storage.IsReady(world, site); i++)
        {
            world.Tick();
        }
        Assert.True(Storage.IsReady(world, site));
        Assert.Equal(2, SmallTown.TotalOf(world, Good.Wood));
    }

    // The builders brought 20 of the 30 stones, one of them has two more, and the last 8 lie in the store. So the city had all of
    // them, and it needs no quarry for blocks now.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_half_built_temple_with_all_its_stones_gets_ready_with_no_quarry(bool hasCart)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 20, 0, (Good.Stone, 12));
        var site = town.Site(BuildingType.Temple, 30, 20);
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 8), (Good.Stone, 20))));
        town.World.Set(site, new WorkDone(170_000));
        Entity[] people = [.. Enumerable.Range(0, 3).Select(i => town.Person(26 + i, 30))];
        foreach (var person in people)
        {
            town.World.Set(person, new Job(site.Id, true));
        }
        var cart = town.World.Create();
        if (hasCart)
        {
            town.World.Set(cart, SmallTown.At(25, 30));
            town.World.Set(cart, new Carrier(CarrierType.HandCart, store.Id, people[0].Id, Good.Stone, 2, SmallTown.At(26, 30)));
        }
        else
        {
            town.World.Set(people[0], new Hands(Good.Stone, 2, Good.None));
        }
        town.World.Set(people[0], new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, 2, hasCart ? cart.Id : 0));
        var world = Open(town.World);
        Amounts Held(Entity place) => world.Get<Stock>(place).Held;
        Assert.Equal((8, 18, 0), (Held(site)[Good.Wood], Held(site)[Good.Block], Held(site)[Good.Stone]));
        Assert.Equal((6, 4), (Held(store)[Good.Block], Held(store)[Good.Stone]));
        for (var i = 0; i < 20_000 && !Storage.IsReady(world, site); i++)
        {
            world.Tick();
        }
        Assert.True(Storage.IsReady(world, site));
        Assert.Equal((0, 4), (SmallTown.TotalOf(world, Good.Block), SmallTown.TotalOf(world, Good.Stone)));
    }

    // The city that began them paid the older price, and it has no kiln.
    [Theory]
    [InlineData(BuildingType.BrickHouse)]
    [InlineData(BuildingType.Well)]
    public void A_site_of_an_old_save_waits_for_no_bricks(BuildingType type)
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 10, 20, 0, (Good.Wood, 8), (Good.Stone, 12));
        var site = town.Site(type, 30, 20);
        town.Building(BuildingType.BrickHouse, 40, 40);
        for (var i = 0; i < 3; i++)
        {
            town.World.Set(town.Person(26 + i, 30), new Job(site.Id, true));
        }
        var world = Open(town.World);
        Assert.Equal(world.Get<Building>(site).Kind.Cost[Good.Bricks], SmallTown.TotalOf(world, Good.Bricks));
        for (var i = 0; i < 20_000 && !Storage.IsReady(world, site); i++)
        {
            world.Tick();
        }
        Assert.True(Storage.IsReady(world, site));
    }

    [Fact]
    public void The_buildings_of_an_Egyptian_city_stay_as_they_were()
    {
        var town = new SmallTown(ground: (c, _) => c >= 36 ? Ground.Stone : Ground.Grass);
        Culture.Settle(town.World, Civilization.Egypt);
        var quarry = Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Quarry, 40, 20, 0), true);
        var temple = Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Temple, 10, 20, 0), false);
        town.World.Set(temple, new Stock(Amounts.Of((Good.Stone, 20))));
        var world = Open(town.World);
        Assert.Equal((town.World.Get<Building>(quarry), town.World.Get<Position>(quarry)), (world.Get<Building>(quarry), world.Get<Position>(quarry)));
        Assert.Equal(20, world.Get<Stock>(temple).Held[Good.Stone]);
        Assert.Equal((30, 0), (world.Get<Building>(temple).Kind.Cost[Good.Stone], world.Get<Building>(temple).Kind.Cost[Good.Block]));
    }

    // It opened nothing before, and a city that learned it can build the large quarry at once.
    [Fact]
    public void A_city_that_knew_the_wedges_can_build_the_large_quarry()
    {
        var town = new SmallTown();
        town.Run(1);
        KnowledgeRules.Teach(town.World, [Piece.Wedges]);
        Assert.Equal(Refusal.None, KnowledgeRules.Check(Open(town.World), BuildingType.BlockQuarry, 0));
    }
}
