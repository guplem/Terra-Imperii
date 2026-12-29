using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Sight;

// What a city hears from its travellers, and what it cannot order because it never saw it.
public sealed class NewsTests
{
    private const int Ours = Ownership.FirstCity;
    private const int Day = Calendar.TicksPerDay;
    private static readonly Vision Explore = new(IsMapKnown: false, HasFog: true);
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];

    // Only somebody in the middle of the way sees this place, and nobody near one of the two cities.
    private static readonly Position BesideTheWay = SmallTown.At(62, 85);

    private static (SmallTown Town, int City, Entity Theirs) Two(Vision vision)
    {
        var (town, city, _, theirs) = Neighbors.Two(Full, Full);
        Sights.Begin(town.World, vision);
        return (town, city, theirs);
    }

    private static Refusal? Refused(SmallTown town, Order order)
    {
        town.Order(order);
        town.Run(1);
        return town.World.All<RefusedOrder>().Select(item => item.Component).LastOrDefault(item => item.Order == order)?.Reason;
    }

    [Fact]
    public void A_messenger_of_another_city_tells_where_that_city_lives()
    {
        var (town, city, theirs) = Two(Explore);
        Assert.False(Sights.Knows(town.World, Ours, city));
        town.Until(() => town.Messenger(Purpose.Greet) != 0, 2 * Day);
        town.Run(SightSystem.Round);
        Assert.True(Sights.Knows(town.World, Ours, city));
        Assert.Equal(View.Remembered, Sights.Of(town.World, Ours, theirs));
        // The messenger told nothing about the land beside the way.
        Assert.Equal(View.Unknown, Sights.Of(town.World, Ours, SmallTown.At(88, 100)));
    }

    // One of our people brings a present to the other city.
    private static void Leaves(SmallTown town, int city)
    {
        Assert.Null(Refused(town, DealTown.Present(city, Good.Wood)));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.BringGift), 2 * Day);
    }

    [Fact]
    public void A_traveller_tells_what_was_on_the_way_only_at_home()
    {
        var (town, city, theirs) = Two(Explore);
        town.Meet(city);
        var middle = BesideTheWay;
        // We heard of their store, and of nothing else.
        town.World.Set(town.World.All<Land>()[0].Entity, new SightSystem().Story(town.World, city, Ours));
        var well = town.World.All<Building>().Single(item => item.Component is { Type: BuildingType.Well, Column: > 60 }).Entity;
        Leaves(town, city);
        var person = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.BringGift).Entity;
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Return, Day);
        Assert.Equal(View.Unknown, Sights.Of(town.World, Ours, middle));
        Assert.Equal(View.Seen, Sights.Of(town.World, person.Id, theirs));
        town.Until(() => !town.World.Has<Journey>(person), Day);
        town.Run(SightSystem.Round);
        Assert.NotEqual(View.Unknown, Sights.Of(town.World, Ours, middle));
        Assert.Equal(View.Remembered, Sights.Of(town.World, Ours, well));
        Assert.False(town.World.Has<SightMap>(person));
    }

    [Theory]
    [InlineData("control")]
    [InlineData("duty")]
    [InlineData("a day without an end")]
    public void A_traveller_who_gets_other_work_far_away_tells_about_the_way_only_at_home(string interruption)
    {
        var (town, city, _) = Two(Explore);
        town.Meet(city);
        town.World.Set(town.World.All<Land>()[0].Entity, new SightSystem().Story(town.World, city, Ours));
        var way = BesideTheWay;
        Leaves(town, city);
        var (person, _) = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.BringGift);
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Return, Day);
        Assert.Equal((View.Unknown, View.Remembered), (Sights.Of(town.World, Ours, way), Sights.Of(town.World, person.Id, way)));
        var left = town.World.Now;
        switch (interruption)
        {
            case "control":
                town.Order(new TakeControl(person.Id));
                break;
            case "duty":
                town.Order(new StartDuty(person.Id, DutyKind.Defend, 0, new([Cell.Of(town.World.Get<Position>(person))])));
                break;
            default:
                town.World.Set(person, town.World.Get<Journey>(person) with { Since = left - Day - 1 });
                town.World.Remove<Doing>(person);
                break;
        }
        town.Run(3 * SightSystem.Round);
        Assert.False(town.World.Has<Journey>(person));
        Assert.Equal(View.Unknown, Sights.Of(town.World, Ours, way));
        // The free person looks for the city again.
        Assert.Equal(View.Seen, Sights.Of(town.World, Ours, town.World.Get<Position>(person)));
        town.World.Set(person, SmallTown.At(10, 58));
        town.Run(SightSystem.Round);
        Assert.Equal(View.Remembered, Sights.Of(town.World, Ours, way));
        Assert.InRange(Sights.LastLook(town.World, Ours, way)!.Value, 1, left);
        Assert.False(town.World.Has<SightMap>(person));
    }

    // The person has a journey again before the city could ask, or passes the own store on a later one.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_traveller_who_leaves_again_at_once_still_tells_the_old_story(bool isStopped)
    {
        var (town, city, _) = Two(Explore);
        town.Meet(city);
        town.World.Set(town.World.All<Land>()[0].Entity, new SightSystem().Story(town.World, city, Ours));
        var way = BesideTheWay;
        Leaves(town, city);
        var (person, first) = town.World.All<Journey>().Single(item => item.Component.Purpose == Purpose.BringGift);
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Return, Day);
        if (isStopped)
        {
            town.World.Remove<Journey>(person);
            town.Run(2 * SightSystem.Round);
            Assert.Equal(View.Unknown, Sights.Of(town.World, Ours, way));
        }
        else
        {
            town.Until(() => !town.World.Has<Journey>(person), Day);
        }
        // It has no load, so it begins with the walk. The stopped person comes back past the store.
        town.World.Set(person, first with { Stage = Stage.Go, Since = town.World.Now, Gives = Load.None });
        if (isStopped)
        {
            town.World.Set(person, SmallTown.At(14, 58));
        }
        town.Run(15);
        Assert.Equal(Stage.Go, town.World.Get<Journey>(person).Stage);
        Assert.Equal(View.Remembered, Sights.Of(town.World, Ours, way));
    }

    [Fact]
    public void An_older_story_does_not_replace_what_the_city_saw_later()
    {
        var land = new SmallTown(64).World.All<Land>()[0].Component;
        var everywhere = Enumerable.Repeat(true, 256).ToArray();
        KnownBuilding Hut(int id) => new(id, 7, new(BuildingType.Hut, 8 * id, 8, 0), true, id);
        var old = SightMap.Of(land).See(everywhere, 100, [Hut(1), Hut(2)]).See(new bool[256], 100, [Hut(1), Hut(2)]);
        var late = SightMap.Of(land).See(everywhere, 900, [Hut(2), Hut(3)]).See(new bool[256], 900, [Hut(2), Hut(3)]);
        // The hut 1 is gone in the later look, and the hut 3 is new.
        Assert.Equal([2, 3], old.Hear(late, 1_000, Ours).Buildings.Select(item => item.Id));
        Assert.Same(late, late.Hear(old, 1_000, Ours));
    }

    [Fact]
    public void An_order_that_needs_a_hidden_thing_is_refused_and_a_walk_into_the_unknown_is_not()
    {
        var (town, city, _) = Two(Explore);
        var tree = town.Tree(60, 100);
        var person = town.Person(16, 60);
        Assert.Equal(Refusal.NotSeen, Refused(town, new Send(person.Id, new(ErrandKind.Chop, tree.Id))));
        Assert.Equal(Refusal.NotSeen, Refused(town, new Perform(person.Id, new(Deed.Walk, tree.Id))));
        Assert.Equal(Refusal.NotSeen, Refused(town, new PlaceBuilding(BuildingType.Hut, 60, 90, 0)));
        Assert.Equal(Refusal.NotSeen, Refused(town, new PlaceFarm(60, 90, 0, new([new Cell(62, 95)]))));
        Assert.Equal(Refusal.NotSeen, Refused(town, new PlaceRoad(new([new Cell(60, 90)]))));
        Assert.Equal(Refusal.NotMet, Refused(town, DealTown.Present(city, Good.Wood)));
        Assert.Null(Refused(town, new PlaceBuilding(BuildingType.Hut, 26, 60, 0)));
        Assert.Null(Refused(town, new Perform(person.Id, Act.WalkTo(SmallTown.At(60, 98)))));
        town.Until(() => Sights.Of(town.World, Ours, tree) == View.Seen, 2_000);
        Assert.Null(Refused(town, new Send(person.Id, new(ErrandKind.Chop, tree.Id))));
    }

    // A soldier far in the west, a stranger in the east, and a friend of ours who sees the stranger.
    private static (SmallTown Town, Entity Soldier, Entity Stranger, Entity Friend, StartDuty Attack) Hunt()
    {
        var town = new SmallTown(110);
        var city = town.City(100, 55);
        var soldier = town.Settler(20, 55);
        var stranger = town.Puppet(100, 55).For(town, city);
        var friend = town.Puppet(96, 60);
        Sights.Begin(town.World, Explore);
        return (town, soldier, stranger, friend, new(soldier.Id, DutyKind.Attack, stranger.Id, new([])));
    }

    [Fact]
    public void A_soldier_cannot_choose_a_hidden_target_and_loses_one_that_nobody_sees_any_more()
    {
        var (town, soldier, stranger, friend, attack) = Hunt();
        Assert.Null(Refused(town, attack));
        town.Run(300);
        Assert.Equal(DutyKind.Attack, town.World.Get<Duty>(soldier).Kind);
        town.World.Set(friend, SmallTown.At(10, 100));
        town.World.Set(stranger, SmallTown.At(105, 5));
        town.Until(() => town.World.Get<Duty>(soldier).Kind == DutyKind.Defend, 300);
        Assert.Equal(Refusal.NotSeen, Refused(town, attack));
    }

    [Fact]
    public void A_soldier_does_not_wait_a_day_for_a_target_that_stays_in_a_house()
    {
        var (town, soldier, stranger, _, attack) = Hunt();
        var hut = town.Building(BuildingType.Hut, 100, 50).For(town, Ownership.Of(town.World, stranger));
        town.World.Set(stranger, town.World.Get<Building>(hut).Middle);
        Assert.Null(Refused(town, attack));
        Assert.Equal(DutyKind.Attack, town.World.Get<Duty>(soldier).Kind);
        town.Until(() => town.World.Get<Duty>(soldier).Kind == DutyKind.Defend, 300);
    }

    [Fact]
    public void A_soldier_who_sleeps_loses_a_target_that_nobody_sees()
    {
        var (town, soldier, stranger, friend, attack) = Hunt();
        var bed = town.Building(BuildingType.Hut, 18, 50);
        Assert.Null(Refused(town, attack));
        town.Run(50);
        town.World.Set(friend, SmallTown.At(10, 100));
        town.World.Set(stranger, SmallTown.At(105, 5));
        town.Until(() =>
        {
            town.World.Set(soldier, new Errand(ErrandKind.Sleep, bed.Id));
            return town.World.Get<Duty>(soldier).Kind == DutyKind.Defend;
        }, 300);
    }

    [Fact]
    public void A_field_never_grows_into_the_unknown()
    {
        var town = new SmallTown(110);
        town.Puppet(20, 20);
        Sights.Begin(town.World, Explore);
        var farm = Enumerable.Range(20, 60).Select(r => new Building(BuildingType.Farm, 18, r, 0)).Last(place => Placement.Check(town.World, place, Ownership.FirstCity) == Refusal.None);
        var field = Farming.Farms.Suggest(town.World, farm, 80);
        Assert.NotEmpty(field);
        Assert.Equal(Refusal.None, Farming.Farms.Check(town.World, farm, field, Ownership.FirstCity));
    }

    [Fact]
    public void A_loaded_game_goes_on_with_the_same_view_for_each_city_and_traveller()
    {
        var (town, city, _) = Two(Explore);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Greet, Stage: Stage.Go } && town.World.Has<SightMap>(item.Entity)), 2 * Day);
        town.Run(3);
        var loaded = SaveFile.Read(SaveFile.Write(town.World, new SaveHeader(), []), GameRules.Systems());
        Assert.Equal(town.World.All<SightMap>().Select(item => $"{item}"), loaded.All<SightMap>().Select(item => $"{item}"));
        for (var i = 0; i < Day / 2; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
        Assert.True(Sights.Knows(loaded, Ours, city));
    }

    [Fact]
    public void A_view_of_the_wrong_size_is_not_whole()
    {
        var (town, _, _) = Two(Explore);
        Assert.True(Sights.IsWhole(town.World));
        town.World.Set(town.World.All<Land>()[0].Entity, SightMap.Of(new SmallTown(64).World.All<Land>()[0].Component));
        Assert.False(Sights.IsWhole(town.World));
    }
}
