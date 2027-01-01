using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Hunting;

public class HuntTests
{
    private readonly SmallTown _town = new(96);

    private World World => _town.World;

    private Entity Herd(HerdType type, int c, int r, int grown = 6, int young = 0) => WildHerds.Add(World, type, SmallTown.At(c, r), grown, young);

    // The person stands so near to the herd, on its west side.
    private Entity Hunter(Entity herd, int metres, Good spear)
    {
        var group = World.Get<WildHerd>(herd);
        var at = Herds.Spot(group, Herds.Nearest(group, new(0, Herds.At(group, World.Now).Z), World.Now), World.Now);
        var person = _town.Puppet(10, 10);
        World.Set(person, new Position(at.X - (metres * 1000), at.Z));
        World.Set(person, Hands.Empty with { Tool = spear });
        return person;
    }

    [Fact]
    public void A_stone_spear_brings_more_meat_than_a_wooden_one_and_a_wooden_one_more_than_none()
    {
        int Meat(Good spear)
        {
            var town = new SmallTown(96);
            for (var i = 0; i < 200; i++)
            {
                var herd = WildHerds.Add(town.World, HerdType.Rabbits, SmallTown.At(48, 48), 3, 0);
                var at = Herds.Spot(town.World.Get<WildHerd>(herd), 0, town.World.Now);
                var person = town.Puppet(10, 10);
                town.World.Set(person, new Position(at.X - 7_000, at.Z));
                town.World.Set(person, Hands.Empty with { Tool = spear });
                town.Do(person, Act.Throw(herd));
                town.World.Destroy(herd);
                town.World.Destroy(person);
            }
            return town.Total(Good.Meat);
        }
        var (none, wood, stone) = (Meat(Good.None), Meat(Good.WoodSpear), Meat(Good.StoneSpear));
        Assert.True(none < wood && wood < stone, $"{none} {wood} {stone}");

        // Each rabbit gives two. About half of the throws hit with wood, and two of three with stone.
        Assert.InRange(wood, 160, 240);
        Assert.InRange(stone, 235, 310);
    }

    [Fact]
    public void Nobody_hunts_a_deer_with_empty_hands()
    {
        var herd = Herd(HerdType.Deer, 48, 48);
        Assert.Equal(Refusal.NeedsSpear, ActionRules.Check(World, Hunter(herd, 12, Good.None), Act.Throw(herd)));
        Assert.Equal(Refusal.None, ActionRules.Check(World, Hunter(herd, 12, Good.WoodSpear), Act.Throw(herd)));
        Assert.Equal(Refusal.TooFar, ActionRules.Check(World, Hunter(herd, 40, Good.WoodSpear), Act.Throw(herd)));
    }

    [Fact]
    public void After_a_throw_the_spear_lies_there_and_the_herd_runs_away()
    {
        var herd = Herd(HerdType.Deer, 48, 48);
        var person = Hunter(herd, 12, Good.StoneSpear);
        _town.Do(person, Act.Throw(herd));
        Assert.False(World.Get<Hands>(person).HasTool);
        var spear = World.All<FlyingSpear>().Single().Entity;
        Assert.Equal((Good.StoneSpear, 1), (World.Get<Pile>(spear).Good, World.Get<Pile>(spear).Amount));
        var before = Herds.At(World.Get<WildHerd>(herd), World.Now);
        _town.Run(100);
        Assert.False(Reach.Near(before, Herds.At(World.Get<WildHerd>(herd), World.Now), 30_000));
    }

    [Fact]
    public void An_animal_that_falls_lies_there_as_its_meat()
    {
        var herd = Herd(HerdType.Deer, 48, 48);
        for (var i = 0; i < 40 && World.All<Prey>().Count == 0; i++)
        {
            var person = Hunter(herd, 12, Good.StoneSpear);
            _town.Do(person, Act.Throw(herd));
            _town.Until(() => !World.Get<WildHerd>(herd).IsRunning(World.Now), 400);
        }
        var prey = World.All<Prey>().Single();
        Assert.Equal((Good.Meat, 10), (World.Get<Pile>(prey.Entity).Good, World.Get<Pile>(prey.Entity).Amount));
        Assert.Equal(5, Herds.Count(World.Get<WildHerd>(herd)));
    }

    [Fact]
    public void The_people_of_a_camp_bring_meat_and_leave_a_pair_and_the_young()
    {
        // In summer no more young are born, and the herds that came by themselves go away.
        _town.Run(Calendar.FourDays + 1);
        World.All<WildHerd>().ToList().ForEach(item => World.Destroy(item.Entity));
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 2));
        var camp = _town.Building(BuildingType.HuntersCamp, 34, 34);
        var herd = Herd(HerdType.Deer, 56, 56, 4, 2);
        for (var i = 0; i < 6; i++)
        {
            _town.Person(30 + i, 30);
        }
        _town.Until(() => _town.Stored(camp, Good.Meat) + _town.Stored(store, Good.Meat) >= 10, 4_000);
        _town.Run(16_000);
        var left = World.Get<WildHerd>(herd);
        Assert.Equal((2, 2), (Herds.Grown(left), Herds.Young(left)));
        Assert.Equal(20, _town.Total(Good.Meat));

        // Nobody lost a spear.
        Assert.Equal(2, _town.Total(Good.StoneSpear));
        Assert.Empty(World.All<FlyingSpear>());
    }

    [Fact]
    public void From_the_click_on_the_ground_to_the_first_meat_are_some_minutes()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 12), (Good.Straw, 6), (Good.Stone, 6));
        Herd(HerdType.Deer, 56, 56);
        Herd(HerdType.Rabbits, 40, 60);
        for (var i = 0; i < 6; i++)
        {
            _town.Person(30 + i, 30);
        }
        _town.Order(new PlaceBuilding(BuildingType.HuntersCamp, 34, 34, 0));

        // Nobody has a spear yet. Ten ticks are a second, so this is less than seven minutes at the normal speed.
        _town.Until(() => _town.Total(Good.Meat) > 0, 4_000);
    }

    [Fact]
    public void With_no_spear_the_people_of_a_camp_catch_only_rabbits()
    {
        _town.Building(BuildingType.Store, 20, 20);
        _town.Building(BuildingType.HuntersCamp, 34, 34);
        var (deer, rabbits) = (Herd(HerdType.Deer, 56, 40), Herd(HerdType.Rabbits, 40, 56));
        for (var i = 0; i < 6; i++)
        {
            _town.Person(30 + i, 30);
        }
        _town.Until(() => _town.Total(Good.Meat) >= 4, 5_000);
        Assert.Equal(6, Herds.Count(World.Get<WildHerd>(deer)));
        Assert.InRange(Herds.Count(World.Get<WildHerd>(rabbits)), 2, 4);
    }

    [Fact]
    public void The_player_sends_a_person_to_a_herd_and_the_spear_goes_home()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.StoneSpear, 1));
        var herd = Herd(HerdType.Deer, 50, 50);
        var person = _town.Person(30, 30);
        _town.Order(new Send(person.Id, new(ErrandKind.Hunt, herd.Id, store.Id, Good.StoneSpear)));
        _town.Until(() => _town.Stored(store, Good.Meat) == 10 && _town.Stored(store, Good.StoneSpear) == 1, 6_000);
        Assert.Equal(5, Herds.Count(World.Get<WildHerd>(herd)));
    }

    [Fact]
    public void One_meat_feeds_as_much_as_two_loaves() =>
        Assert.Equal(2 * GoodKinds.Of(Good.Bread).Meal!.Feeds, GoodKinds.Of(Good.Meat).Meal!.Feeds);
}
