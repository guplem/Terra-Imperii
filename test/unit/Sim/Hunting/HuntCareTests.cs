using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Hunting;

/// <summary>The rare cases of a hunt: nobody gets stuck, nothing gets lost, and no kind of animal dies out by hand.</summary>
public sealed class HuntCareTests
{
    private readonly SmallTown _town = new(96);

    private World World => _town.World;

    private Entity Herd(HerdType type, int c, int r, int grown = 6, int young = 0) => WildHerds.Add(World, type, SmallTown.At(c, r), grown, young);

    [Fact]
    public void By_hand_too_nobody_takes_the_last_pair_or_the_young()
    {
        var person = _town.Puppet(10, 10);
        World.Set(person, Hands.Empty with { Tool = Good.StoneSpear });
        Refusal At(Entity herd, int animal)
        {
            var spot = Herds.Spot(World.Get<WildHerd>(herd), animal, World.Now);
            World.Set(person, new Position(spot.X - 9_000, spot.Z));
            return ActionRules.Check(World, person, Act.Throw(herd, animal));
        }
        var (pair, family) = (Herd(HerdType.Deer, 40, 40, 2, 1), Herd(HerdType.Deer, 70, 70, 4, 2));
        Assert.Equal(Refusal.Spared, At(pair, 0));
        Assert.Equal(Refusal.Spared, At(family, 5));
        Assert.Equal(Refusal.None, At(family, 0));
    }

    [Fact]
    public void A_spear_that_nobody_can_reach_does_not_hold_its_hunter()
    {
        var town = new SmallTown(96, ground: (c, _) => c is >= 60 and < 70 ? Ground.Sea : Ground.Grass);
        town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 2));
        var camp = town.Building(BuildingType.HuntersCamp, 34, 34);
        for (var i = 0; i < 4; i++)
        {
            town.Person(30 + i, 30);
        }
        WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(48, 48), 8, 0);
        town.Until(() => town.World.All<Job>().Any(item => item.Component.Workplace == camp.Id), 1_000);
        foreach (var (hunter, job) in town.World.All<Job>().Where(item => item.Component.Workplace == camp.Id).ToArray())
        {
            // The spears of old throws lie on the other bank.
            var pile = town.World.Create();
            town.World.Set(pile, SmallTown.At(80, 48));
            town.World.Set(pile, new Pile(Good.WoodSpear, 1, 0));
            town.World.Set(pile, new FlyingSpear(SmallTown.At(48, 48), hunter.Id, camp.Id, 0, 1, false));
        }
        town.Until(() => town.Total(Good.Meat) >= 30, 30_000);

        // Each hunter goes on with another spear, and fetches this one after each throw.
        Assert.Equal(2, town.Total(Good.StoneSpear));
        Assert.Equal(2, town.World.All<FlyingSpear>().Count(item => town.World.Get<Pile>(item.Entity).Good == Good.WoodSpear));
    }

    [Fact]
    public void A_herd_walks_away_from_a_house_that_somebody_builds_in_the_middle_of_it()
    {
        var herd = Herd(HerdType.Deer, 50, 50);
        _town.Building(BuildingType.Hut, 49, 49);
        _town.Run(6_000);
        Assert.False(Reach.Near(Herds.At(World.Get<WildHerd>(herd), World.Now), SmallTown.At(50, 50), 12_000));
    }

    [Fact]
    public void A_herd_leaves_a_new_field()
    {
        var herd = Herd(HerdType.Deer, 50, 50);
        var farm = _town.Building(BuildingType.Farm, 30, 50);
        World.Set(farm, new Field(new([.. Enumerable.Range(0, 120).Select(i => new Cell(45 + (i % 11), 45 + (i / 11)))]), 0));
        _town.Run(6_000);
        Assert.False(Reach.Near(Herds.At(World.Get<WildHerd>(herd), World.Now), SmallTown.At(50, 50), 15_000));
    }

    [Fact]
    public void No_herd_walks_through_a_house()
    {
        _town.Building(BuildingType.Hut, 50, 50);
        var house = World.All<Building>()[0].Component.Middle;
        var beside = new Position(house.X - 8_000, house.Z);
        var land = OpenLand.Of(World);
        Assert.False(land.HasWay(beside, new(house.X + 40_000, house.Z)));
        Assert.True(land.HasWay(beside, new(house.X - 40_000, house.Z)));
    }

    [Fact]
    public void The_player_can_send_somebody_who_carries_wood_and_a_hunter_of_a_camp_far_away()
    {
        var town = new SmallTown(200);
        var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 1));
        var camp = town.Building(BuildingType.HuntersCamp, 34, 34);
        var person = town.Person(30, 30);
        town.World.Set(person, new Hands(Good.Wood, 1, Good.None));
        town.World.Set(person, new Job(camp.Id, false));
        var herd = WildHerds.Add(town.World, HerdType.Deer, SmallTown.At(160, 160), 6, 0);
        town.Order(new Send(person.Id, new(ErrandKind.Hunt, herd.Id, store.Id, Good.StoneSpear)));
        town.Until(() => town.World.Get<Hands>(person).Load == Good.Meat, 12_000);
    }

    [Fact]
    public void Who_brings_the_animal_home_carries_it_whole_and_meat_from_a_store_is_pieces()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 1));
        var person = _town.Person(30, 30);
        _town.Order(new Send(person.Id, new(ErrandKind.Hunt, Herd(HerdType.Deer, 50, 50).Id, store.Id, Good.StoneSpear)));
        _town.Until(() => World.Get<Hands>(person).Load == Good.Meat, 6_000);
        Assert.Equal(HerdType.Deer, World.Get<Carries>(person).Type);
        _town.Until(() => _town.Stored(store, Good.Meat) == 10, 6_000);
        World.Set(person, new Controlled());
        World.Set(person, Hands.Empty);
        World.Set(person, World.Get<Building>(store).Entrance.Center);
        _town.Do(person, Act.Take(store, Good.Meat, 4));
        Assert.Equal(4, World.Get<Hands>(person).Amount);
        Assert.False(World.Has<Carries>(person));
    }

    [Theory]
    [InlineData(HerdType.Deer)]
    [InlineData(HerdType.WildPigs)]
    public void A_hunter_who_lifts_the_spear_also_throws_it(HerdType type)
    {
        var (lifted, thrown) = (0, 0);
        for (var i = 0; i < 25; i++)
        {
            var town = new SmallTown(96);
            town.Run(i * 7);
            var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 1));
            var person = town.Person(24, 24);
            var herd = WildHerds.Add(town.World, type, SmallTown.At(48, 48 + (i % 5)), 6, 0);

            // They walk away from the hunter, slower than a person.
            var calm = town.World.Get<WildHerd>(herd);
            town.World.Set(herd, calm with { To = SmallTown.At(82, 82), Since = town.World.Now, Until = town.World.Now + 1_000 });
            town.Order(new Send(person.Id, new(ErrandKind.Hunt, herd.Id, store.Id, Good.StoneSpear)));
            var before = false;
            for (var tick = 0; tick < 2_500 && !town.World.All<FlyingSpear>().Any(); tick++)
            {
                town.Run(1);
                var now = town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Throw;
                lifted += now && !before ? 1 : 0;
                before = now;
            }
            thrown += town.World.All<FlyingSpear>().Any() ? 1 : 0;
        }
        Assert.InRange(thrown, 24, 25);
        Assert.InRange(lifted, thrown, thrown + 1);
    }

    [Fact]
    public void A_stone_flies_to_the_rabbit_and_soon_nobody_finds_it()
    {
        var herd = Herd(HerdType.Rabbits, 50, 50);
        var spot = Herds.Spot(World.Get<WildHerd>(herd), 0, World.Now);
        var person = _town.Puppet(10, 10);
        World.Set(person, new Position(spot.X - 7_000, spot.Z));
        _town.Do(person, Act.Throw(herd, 0));
        Assert.Single(World.All<FlyingStone>());
        _town.Run(80);
        Assert.Empty(World.All<FlyingStone>());
    }

    [Fact]
    public void Goods_that_somebody_drops_never_join_a_spear_that_waits_for_its_hunter()
    {
        var at = SmallTown.At(30, 30);
        var spear = World.Create();
        World.Set(spear, at);
        World.Set(spear, new Pile(Good.WoodSpear, 1, 0));
        World.Set(spear, new FlyingSpear(at, 5, 0, 0, 1, false));
        Assert.NotEqual(spear, Piles.Drop(World, at, Good.WoodSpear, 1));
    }

    [Fact]
    public void A_city_does_not_know_a_herd_that_came_after_its_last_look()
    {
        var world = _town.World;
        Sights.Begin(world, new Vision(false, true));
        var watcher = _town.Person(50, 50);
        var old = Herd(HerdType.Deer, 50, 50);
        _town.Run(40);
        world.Set(watcher, SmallTown.At(5, 5));
        _town.Run(40);
        var late = Herd(HerdType.Rabbits, 52, 52);
        Assert.True(Herds.Knows(world, Ownership.FirstCity, world.Get<WildHerd>(old)));
        Assert.False(Herds.Knows(world, Ownership.FirstCity, world.Get<WildHerd>(late)));
    }
}
