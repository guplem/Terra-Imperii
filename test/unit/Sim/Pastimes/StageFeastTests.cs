using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;
using Terra.Sim.Terrain;
using Terra.Sim.Living;
using Terra.Sim.Transport;
using Terra.Sim.Paths;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Pastimes;

/// <summary>The evening of a new stage: everybody stands around one place in the open and cheers.</summary>
public sealed class StageFeastTests
{
    private const int Day = Calendar.TicksPerDay;

    // The sun is low then, and it is not night.
    private static readonly int Start = (int)StageFeast.Date(0);

    // A town in the last minutes before the sunset, and its feast is this evening.
    private static (SmallTown Town, Entity[] People) Eve()
    {
        var town = new SmallTown();
        town.WaitUntil(Start - 100);
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(1, 0, Start, SmallTown.At(26, 32)));
        town.Building(BuildingType.Well, 34, 28);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 12 + (i * 8), 14);
        }
        Entity[] people = [.. Enumerable.Range(0, 12).Select(i => town.Settler(20 + (2 * i), 40))];
        return (town, people);
    }

    private static Entity[] Cheering(SmallTown town) => [.. town.World.All<Doing>().Where(item => item.Component.Act.Deed == Deed.Celebrate).Select(item => item.Entity)];

    [Fact]
    public void Everybody_comes_and_each_one_has_an_own_place_around_the_middle()
    {
        var (town, people) = Eve();
        town.Until(() => Cheering(town).Length >= people.Length - 2, Day / 9);
        var middle = StageRules.Reached(town.World)!.Feast!;
        Position[] places = [.. Cheering(town).Select(person => town.World.Get<Position>(person))];
        Assert.All(places, place => Assert.InRange(Reach(place, middle), 1_900, 7_000));
        Assert.All(places, place => Assert.All(places.Where(other => other != place), other => Assert.True(Reach(place, other) > 900)));

        // The night is for sleep. Nobody stands there when it is over.
        town.Run(Day / 7);
        Assert.Empty(Cheering(town));
        Assert.DoesNotContain(town.World.All<Visit>(), item => item.Component.Deed == Deed.Celebrate);
    }

    [Fact]
    public void A_worker_puts_down_the_tool_and_comes_too()
    {
        var (town, people) = Eve();
        var bench = town.Building(BuildingType.ToolBench, 44, 40);
        town.World.Set(people[0], new Job(bench.Id, false));
        town.World.Set(people[0], Hands.Empty with { Tool = Good.StoneAxe, ToolHome = bench.Id });
        town.Until(() => Cheering(town).Contains(people[0]), Day / 9);
        Assert.Equal(Good.None, town.World.Get<Hands>(people[0]).Tool);
    }

    // Who cannot come goes on with the work. Else that person carries the tool home and back all evening.
    [Fact]
    public void A_worker_who_is_too_tired_for_the_feast_keeps_the_tool()
    {
        var (town, people) = Eve();
        var camp = town.Building(BuildingType.ChoppingPlace, 44, 40);
        for (var i = 0; i < 6; i++)
        {
            town.Tree(48 + i, 46);
        }
        town.World.Set(people[0], new Job(camp.Id, false));
        town.World.Set(people[0], Hands.Empty with { Tool = Good.StoneAxe, ToolHome = camp.Id });
        var changes = 0;
        for (var i = 0; i < 700; i++)
        {
            town.World.Set(people[0], town.World.Get<Needs>(people[0]) with { Health = 600 });
            var before = town.World.Get<Hands>(people[0]).Tool;
            town.Run(1);
            changes += town.World.Get<Hands>(people[0]).Tool == before ? 0 : 1;
        }
        Assert.Equal(0, changes);
    }

    // The fire is most beautiful in the first dark, so the bed waits a little.
    [Fact]
    public void They_stay_around_the_fire_in_the_first_dark()
    {
        var (town, people) = Eve();
        town.WaitUntil(Clock.NightStart + (StageFeast.Late / 2));
        Assert.True(Cheering(town).Length >= people.Length - 2);
    }

    // Two logs from the store. They burn, so nobody finds them there tomorrow.
    [Fact]
    public void Somebody_brings_wood_and_lights_a_fire_in_the_middle()
    {
        var (town, _) = Eve();
        var store = town.Building(BuildingType.Store, 24, 28, 0, (Good.Wood, 20));
        Assert.Equal(-1, StageRules.Reached(town.World)!.LitAt);
        town.Until(() => StageRules.Reached(town.World)!.LitAt >= 0, Day / 12);
        Assert.Equal((StageFeast.Logs, 0), (20 - town.Stored(store, Good.Wood), 20 - StageFeast.Logs - town.Total(Good.Wood)));
        Assert.True(StageFeast.Burns(town.World, Ownership.FirstCity));
        town.WaitUntil(Clock.NightStart + 700);
        Assert.False(StageFeast.Burns(town.World, Ownership.FirstCity));
    }

    // The wood arrives after half of the evening. It burns all the same, and no heap stays there.
    [Fact]
    public void A_store_that_is_far_away_only_makes_the_fire_later()
    {
        var (town, _) = Eve();
        town.Building(BuildingType.Store, 8, 40, 0, (Good.Wood, 20));
        town.Until(() => StageRules.Reached(town.World)!.LitAt >= 0, Day / 9);
        Assert.Equal(20 - StageFeast.Logs, town.Total(Good.Wood));
    }

    // Somebody comes late, and all go home later. No one takes the short way through the flames.
    [Fact]
    public void Nobody_walks_through_the_fire()
    {
        var (town, _) = Eve();
        town.Building(BuildingType.Store, 24, 28, 0, (Good.Wood, 20));
        town.Until(() => StageFeast.Burns(town.World, Ownership.FirstCity), Day / 12);
        var middle = StageRules.Reached(town.World)!.Feast!;
        town.Settler(26, 50);
        while (StageFeast.Burns(town.World, Ownership.FirstCity))
        {
            town.Run(1);
            Assert.All(town.World.All<Citizen>(), item => Assert.True(Reach(town.World.Get<Position>(item.Entity), middle) > 900));
        }
    }

    [Fact]
    public void Without_wood_they_celebrate_with_no_fire()
    {
        var (town, people) = Eve();
        town.Until(() => Cheering(town).Length >= people.Length - 2, Day / 9);
        Assert.Equal(-1, StageRules.Reached(town.World)!.LitAt);
    }

    // Many people of a large city are too far away or ill. They do not hold up the joy of the others.
    [Fact]
    public void The_joy_begins_when_most_of_those_who_come_are_there()
    {
        var (town, people) = Eve();
        for (var i = 0; i < 20; i++)
        {
            var ill = town.Settler(4 + (2 * i), 58);
            town.World.Set(ill, town.World.Get<Needs>(ill) with { Health = 500 });
        }
        Assert.False(StageFeast.IsFull(town.World, Ownership.FirstCity));
        town.Until(() => StageFeast.IsFull(town.World, Ownership.FirstCity), Day / 9);
        Assert.InRange(Cheering(town).Length, people.Length / 2, people.Length);
    }

    // The ground around the fire is empty: no wall, no tree, no heap and no cart.
    [Fact]
    public void The_place_is_open_ground_away_from_carts_and_trees()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Well, 30, 30);
        town.Tree(32, 34);
        var cart = town.World.Create();
        town.World.Set(cart, SmallTown.At(35, 32));
        town.World.Set(cart, new Carrier(CarrierType.HandCart, 0, 0, Good.None, 0, SmallTown.At(35, 32)));
        var place = new StageFeast(town.World, new Ways()).FindPlace(Ownership.FirstCity)!;
        Assert.All((Position[])[SmallTown.At(32, 34), SmallTown.At(35, 32), SmallTown.At(31, 31)], thing => Assert.True(Reach(place, thing) > 6_000));
    }

    [Fact]
    public void The_inner_ring_moves_around_the_fire_and_nobody_shares_a_place()
    {
        var (town, people) = Eve();
        town.Until(() => Cheering(town).Length >= people.Length - 2, Day / 9);
        var before = Cheering(town).ToDictionary(person => person, town.World.Get<Position>);
        town.Run(3 * StageFeast.Beat);
        Assert.Contains(before, item => Reach(town.World.Get<Position>(item.Key), item.Value) > 1_500);
    }

    [Fact]
    public void It_is_on_the_first_evening_that_is_not_in_winter()
    {
        Assert.InRange(Start, Clock.NightStart - 1_000, Clock.NightStart - 300);
        Assert.Equal(Day + Start, StageFeast.Date(Start - 10));
        Assert.Equal((4 * Day) + Start, StageFeast.Date((3 * Day) + 50));
    }

    [Fact]
    public void Another_evening_is_as_always()
    {
        var (town, _) = Eve();
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(1, 0));
        for (var i = 0; i < 20; i++)
        {
            town.Run(50);
            Assert.Empty(Cheering(town));
        }
    }

    private static long Reach(Position one, Position other) =>
        (long)Math.Sqrt(Math.Pow(one.X - (double)other.X, 2) + Math.Pow(one.Z - (double)other.Z, 2));
}
