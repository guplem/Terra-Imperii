using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Lives;

public sealed class GraveTests
{
    private static (Entity Entity, Grave Grave) Only(SmallTown town) => Assert.Single(town.World.All<Grave>());

    [Fact]
    public void The_family_walks_to_the_grave_and_the_first_one_lays_the_stone_that_stays()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 30, 30);
        var (mother, father) = town.Couple(30, 34, age: 44);
        var daughter = town.Child(32, 34, 20, (mother, father));
        var stranger = town.Settler(33, 36);
        town.World.Set(father, new Life(new([new(LifeEvent.Worked, 0, null, null, Skill.Baking, 9, 8)])));
        town.Order(new Remember(father.Id, true));
        town.Run(1);
        Deaths.Die(town.World, father, DeathCause.OldAge);
        var (entity, grave) = Only(town);
        Assert.Equal((new Named(father.Id, Sex.Male, 0), 44, true, Civilization.Rome), (grave.Name, grave.Age, grave.WasRemembered, grave.Builders));
        Assert.Equal(Skill.Baking, Life.Of(town.World, entity).MainWork?.Skill);
        Assert.Contains(town.World.All<Notice>(), item => item.Component is { Kind: NoticeKind.DiedOfAge } news && news.Place == entity.Id);

        town.Run(20);
        Assert.False(Only(town).Grave.IsLaid);
        Assert.Equal([mother.Id, daughter.Id], town.World.All<Farewell>().Select(item => item.Entity.Id));
        town.Until(() => Only(town).Grave.IsLaid, 1_500);
        var place = town.World.Get<Position>(entity);
        var visitor = town.World.All<Doing>().First(item => item.Component.Act.Deed == Deed.Mourn).Entity;
        Assert.InRange(Apart(town, visitor, place), 1_000, 1_500);
        town.Until(() => town.World.All<Farewell>().Count == 0, 1_500);
        Assert.False(town.World.Has<Errand>(stranger));

        // Both stood there at their own place, and the grave is still there after some days.
        town.Run(2 * Day);
        Assert.Equal(place, town.World.Get<Position>(entity));
    }

    [Fact]
    public void A_canal_goes_around_a_grave()
    {
        var town = new SmallTown(48, (c, _) => c < 4 ? Ground.River : Ground.Grass);
        Stone(town, new(15, 10));
        var way = CanalRoute.Between(town.World, new(4, 10), new(30, 10))!;
        Assert.Equal((Refusal.None, 29), (Canals.Check(town.World, way), way.Count));
    }

    [Fact]
    public void A_plan_of_a_computer_city_does_not_know_a_grave_in_the_fog()
    {
        var town = new SmallTown(96);
        var city = town.City(80, 80);
        town.Building(BuildingType.Hut, 80, 80).For(town, city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        Stone(town, new(11, 11));
        var hut = new Building(BuildingType.Hut, 10, 10, 0);
        Assert.Equal((Refusal.None, Refusal.GraveInTheWay), (Placement.Check(town.World, hut, city, asKnown: true), Placement.Check(town.World, hut, city)));
    }

    private static Entity Stone(SmallTown town, Cell at)
    {
        var grave = town.World.Create();
        town.World.Set(grave, new Grave(new(1, Sex.Male, 0), 0, 0, DeathCause.OldAge, 0, 0, Civilization.Rome, false, 1));
        town.World.Set(grave, at.Center);
        return grave;
    }

    [Fact]
    public void Somebody_who_stands_where_a_grave_appears_can_walk_away_and_nobody_walks_back_in()
    {
        var town = new SmallTown();
        var person = town.Puppet(20, 20);
        Stone(town, new(20, 20));
        Assert.True(new Ways().CanReach(town.World, new(20, 20), new(30, 20)));
        town.Do(person, Act.WalkTo(new Cell(30, 20).Center));
        Assert.Equal(new Cell(30, 20), Cell.Of(town.World.Get<Position>(person)));
        var ways = new Ways();
        Assert.All((Cell[])[new(19, 20), new(21, 20), new(20, 19), new(20, 21)], side => Assert.False(ways.IsOpen(town.World, side, new(20, 20))));
    }

    [Fact]
    public void No_building_has_its_entrance_on_a_grave()
    {
        var town = new SmallTown();
        var hut = new Building(BuildingType.Hut, 30, 30, 0);
        Stone(town, hut.Entrance);
        Assert.Equal(Refusal.GraveInTheWay, Placement.Check(town.World, hut, Ownership.FirstCity));
    }

    private static Cell First(SmallTown town)
    {
        Deaths.Die(town.World, town.Settler(30, 34, 80), DeathCause.OldAge);
        town.Run(20);
        return Cell.Of(town.World.Get<Position>(Only(town).Entity));
    }

    [Fact]
    public void A_grave_and_goods_never_have_the_same_place()
    {
        var usual = First(new());
        var town = new SmallTown();
        Piles.Drop(town.World, usual.Center, Good.Wood, 5, Ownership.FirstCity);
        var place = First(town);
        Assert.NotEqual(usual, place);
        Assert.NotEqual(place, Cell.Of(Reach.Ground(town.World, place.Center)));
    }

    // A grave stays for ever, so it would close the place for a quarry for ever.
    [Fact]
    public void A_grave_never_lies_on_ground_that_has_a_material()
    {
        var usual = First(new());
        var town = new SmallTown(zones: (c, r) => Math.Abs(c - usual.C) < 5 && Math.Abs(r - usual.R) < 5 ? (1, 50) : (0, 0));
        town.Deposit(1, 1_000, heart: usual.Center);
        var place = First(town).Center;
        Assert.Equal(0, town.World.All<Land>()[0].Component.ZoneAt(place.X, place.Z));
    }

    // Wheels cannot leave closed ground, so nobody could pull this cart home.
    [Fact]
    public void A_grave_never_lies_below_a_cart_that_somebody_left()
    {
        var usual = First(new());
        var town = new SmallTown();
        var cart = town.World.Create();
        town.World.Set(cart, usual.Center);
        town.World.Set(cart, new Carrier(CarrierType.HandCart, 0, 0, Good.None, 0, new Cell(usual.C + 1, usual.R).Center));
        Assert.NotEqual(usual, First(town));
    }

    [Fact]
    public void A_grave_never_closes_the_end_of_a_bridge()
    {
        // The next grave of a yard lies two cells to the east. Here, a bridge ends there.
        var town = new SmallTown();
        var first = First(town);
        var next = new Cell(first.C + Graveyard.Step, first.R);
        Construction.Found(town.World, new Building(BuildingType.Footbridge, next.C, next.R - 7, 0) { Length = 7 }, true);
        Deaths.Die(town.World, town.Settler(32, 34, 80), DeathCause.OldAge);
        town.Run(20);
        Assert.Equal(2, town.World.All<Grave>().Count);
        Assert.DoesNotContain(town.World.All<Grave>(), item => Cell.Of(town.World.Get<Position>(item.Entity)) == next);

        var river = new SmallTown(ground: (c, _) => c is >= 30 and < 34 ? Ground.River : Ground.Grass);
        var bridge = Crossings.Plan(river.World, BuildingType.Footbridge, new(26, 20), 1);
        Assert.Equal(Refusal.None, Placement.Check(river.World, bridge, Ownership.FirstCity));
        Stone(river, Crossings.Mouths(bridge).First());
        Assert.Equal(Refusal.GraveInTheWay, Placement.Check(river.World, bridge, Ownership.FirstCity));
    }

    // A tree on steep ground needs an open cell beside it, or nobody can cut it.
    [Fact]
    public void A_grave_never_takes_the_only_place_beside_a_tree_on_a_cliff()
    {
        var usual = First(new());
        // The cliff goes along the north of the yard, so a tree on it stands behind a grave.
        var town = new SmallTown(height: (_, r) => r == usual.R ? 5_000 : r == usual.R - 1 ? 9_000 : 5_000);
        var place = First(town);
        var tree = new Cell(place.C, place.R - 1);
        var goal = Reach.Goal(town.World, town.Tree(tree.C, tree.R));
        Assert.NotEqual(place, goal);
    }

    // Else somebody on a new grave could step into the water, and out of it on the other side.
    [Fact]
    public void A_grave_never_lies_beside_closed_ground()
    {
        var usual = First(new());
        var town = new SmallTown(ground: (_, r) => r == usual.R - 1 ? Ground.River : Ground.Grass);
        var place = First(town);
        for (var i = 0; i < 9; i++)
        {
            Assert.Equal(Refusal.None, Placement.Ground(Placement.TheLand(town.World), new(place.C + (i % 3) - 1, place.R + (i / 3) - 1)));
        }
    }

    // The player sends somebody. Thirst comes first, and then the person still wants to say goodbye.
    [Fact]
    public void A_visitor_who_drinks_on_the_way_still_comes_to_the_grave()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Well, 40, 40, 0, (Good.Water, 40));
        var visitor = town.Settler(38, 36);
        var grave = Stone(town, new(16, 16));
        town.World.Set(grave, town.World.Get<Grave>(grave) with { Laid = 1 });
        town.Order(new Send(visitor.Id, new(ErrandKind.Mourn, grave.Id)));
        town.Run(20);
        Assert.Equal(ErrandKind.Mourn, town.World.Get<Errand>(visitor).Kind);
        town.World.Set(visitor, town.World.Get<Needs>(visitor) with { Water = 100 });
        town.Until(() => town.World.TryGet<Errand>(visitor, out var errand) && errand.Kind == ErrandKind.Drink, 600);
        town.Until(() => town.World.TryGet<Doing>(visitor, out var doing) && doing.Act.Deed == Deed.Mourn, 2_000);
        town.Until(() => !town.World.TryGet<Errand>(visitor, out var errand) || errand.Kind != ErrandKind.Mourn, 600);
        town.Run(20);
        Assert.False(town.World.TryGet<Errand>(visitor, out var next) && next.Kind == ErrandKind.Mourn);
    }

    private static int Apart(SmallTown town, Entity person, Position place)
    {
        var at = town.World.Get<Position>(person);
        return (int)Math.Sqrt(Math.Pow(at.X - place.X, 2) + Math.Pow(at.Z - place.Z, 2));
    }

    [Fact]
    public void A_neighbor_goes_to_the_grave_of_a_person_with_no_family()
    {
        var town = new SmallTown();
        var (dead, far, near) = (town.Settler(30, 34, 80), town.Settler(5, 5), town.Settler(31, 35));
        Deaths.Die(town.World, dead, DeathCause.OldAge);
        town.Run(20);
        Assert.Contains(Assert.Single(town.World.All<Farewell>()).Entity, (Entity[])[far, near]);
        town.Until(() => Only(town).Grave.IsLaid, 2_000);
    }

    [Fact]
    public void The_graves_stand_apart_in_a_yard_outside_the_houses_and_nobody_builds_there()
    {
        var town = new SmallTown(96);
        var hut = town.World.Get<Building>(town.Building(BuildingType.Hut, 48, 48));
        town.Settler(48, 52);
        for (var i = 0; i < 14; i++)
        {
            Deaths.Die(town.World, town.Settler(50, 52, 70), DeathCause.Cold);
        }
        town.Run(30);
        Cell[] cells = [.. town.World.All<Grave>().Select(item => Cell.Of(town.World.Get<Position>(item.Entity)))];
        Assert.Equal(14, cells.Distinct().Count());
        Assert.All(cells, cell => Assert.True(Math.Max(Math.Abs(cell.C - hut.Column), Math.Abs(cell.R - hut.Row)) >= 8));
        Assert.All(cells, cell => Assert.All(cells, other => Assert.True(cell == other || Math.Max(Math.Abs(cell.C - other.C), Math.Abs(cell.R - other.R)) >= 2)));
        Assert.Single(town.World.All<Grave>().Select(item => item.Component.Yard).Distinct());
        Assert.Equal(Refusal.GraveInTheWay, Placement.Check(town.World, new(BuildingType.Hut, cells[0].C - 1, cells[0].R - 1, 0), Ownership.FirstCity));
    }

    [Fact]
    public void The_stone_stands_there_also_when_nobody_can_come()
    {
        var town = new SmallTown();
        Deaths.Die(town.World, town.Settler(30, 34, 80), DeathCause.OldAge);
        town.Run(GraveSystem.Patience + 20);
        Assert.True(Only(town).Grave.IsLaid);
    }

    [Fact]
    public void A_land_with_no_room_has_no_grave_and_the_game_goes_on()
    {
        var town = new SmallTown(20);
        Deaths.Die(town.World, town.Settler(10, 10, 80), DeathCause.OldAge);
        town.Run(20);
        Assert.Equal(Grave.NoPlace, Only(town).Grave.Laid);
        town.Run(Day + 20);
        Assert.Empty(town.World.All<Grave>());
    }

    [Fact]
    public void The_player_can_send_a_person_to_a_grave()
    {
        var town = new SmallTown();
        Deaths.Die(town.World, town.Settler(30, 34, 80), DeathCause.OldAge);
        var friend = town.Settler(31, 35);
        town.Until(() => Only(town).Grave.IsLaid && town.World.All<Farewell>().Count == 0, 3_000);
        town.Order(new Send(friend.Id, new(ErrandKind.Mourn, Only(town).Entity.Id)));
        town.Run(2);
        Assert.Equal(ErrandKind.Mourn, town.World.Get<Errand>(friend).Kind);
        town.Until(() => !town.World.TryGet<Errand>(friend, out var errand) || errand.Kind != ErrandKind.Mourn, 1_500);
        Assert.Empty(town.World.All<RefusedOrder>());
    }
}
