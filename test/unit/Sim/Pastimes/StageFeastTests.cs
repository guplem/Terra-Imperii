using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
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
    private static (SmallTown Town, Entity[] People) Eve(int before = 100)
    {
        var town = new SmallTown();
        town.WaitUntil(Start - before);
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

        // The page of the city says where the wood went.
        Assert.Equal(StageFeast.Logs, GoodsLog.Of(town.World).Used[Good.Wood]);
        town.WaitUntil(Clock.NightStart + 700);
        Assert.False(StageFeast.Burns(town.World, Ownership.FirstCity));
    }

    // The heap goes up in flames in the middle of a tick. Who looks for wood later in the same tick does not find it any more.
    [Fact]
    public void Who_looks_for_wood_when_the_fire_begins_does_not_look_in_the_flames()
    {
        var (town, people) = Eve();
        var store = town.Building(BuildingType.Store, 44, 28);
        var site = town.Site(BuildingType.Hut, 44, 40);
        Piles.Drop(town.World, SmallTown.At(26, 32), Good.Wood, StageFeast.Logs, Ownership.FirstCity);
        Entity[] tired = [people[0], people[^1]];
        town.World.Set(tired[0], new Job(store.Id, false));
        town.World.Set(tired[1], new Job(site.Id, false));
        town.Until(
            () =>
            {
                foreach (var person in tired)
                {
                    town.World.Remove<Doing>(person);
                    town.World.Set(person, town.World.Get<Needs>(person) with { Health = 600 });
                }
                return StageRules.Reached(town.World)!.LitAt >= 0;
            },
            Day / 9);
        Assert.Equal(0, town.Total(Good.Wood));
    }

    // The lighter came too late with the wood. After the evening the logs are for everybody, so nobody burns them.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_lights_logs_that_are_no_more_for_the_feast(bool isLate)
    {
        var (town, people) = Eve();
        if (isLate)
        {
            // Nobody can come before the evening is over.
            foreach (var person in people)
            {
                town.World.Set(person, new Controlled());
            }
            town.WaitUntil(Start + StageFeast.Evening + 5);
        }
        var heap = Piles.Drop(town.World, SmallTown.At(26, 32), Good.Wood, StageFeast.Logs, isLate ? Ownership.FirstCity : 7);
        var feast = new StageFeast(town.World, new Ways());
        var lighter = people[0];
        town.World.Set(lighter, SmallTown.At(26, 28));
        if (!isLate)
        {
            town.WaitUntil(Start + 5);
            town.World.Set(lighter, SmallTown.At(26, 28));
        }
        feast.Step(lighter, new Visit(Deed.Celebrate, 0, 0, 20, StageRules.Reached(town.World)!.Feast));
        Assert.True(town.World.Has<Pile>(heap));
        Assert.Equal(-1, StageRules.Reached(town.World)!.LitAt);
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

    // A young village has no store yet. Its logs lie where the cutters bring them.
    [Fact]
    public void Without_a_store_the_wood_comes_from_the_place_of_the_cutters()
    {
        var (town, _) = Eve();
        var camp = town.Building(BuildingType.ChoppingPlace, 36, 30, 0, (Good.Wood, 5));
        town.Until(() => StageRules.Reached(town.World)!.LitAt >= 0, Day / 9);
        Assert.Equal((3, 3), (town.Stored(camp, Good.Wood), town.Total(Good.Wood)));
    }

    [Fact]
    public void Logs_on_the_ground_are_wood_for_the_fire_too()
    {
        var (town, _) = Eve();
        Piles.Drop(town.World, SmallTown.At(38, 32), Good.Wood, 3);
        town.Until(() => StageRules.Reached(town.World)!.LitAt >= 0, Day / 9);
        Assert.Equal(1, town.Total(Good.Wood));
    }

    // The forest is far from the houses, so the walk begins in the afternoon. The two logs lie there for all to see, and wait.
    [Fact]
    public void The_wood_lies_at_the_place_before_the_feast_begins()
    {
        var (town, _) = Eve(2_500);
        var middle = StageRules.Reached(town.World)!.Feast!;
        town.Building(BuildingType.ChoppingPlace, 2, 56, 0, (Good.Wood, 5));
        town.Building(BuildingType.Store, 36, 30);
        int There() => town.World.All<Pile>().Where(item => town.World.Get<Position>(item.Entity) == middle).Sum(item => item.Component.Amount);
        town.Until(() => There() == StageFeast.Logs, 1_700);
        town.WaitUntil(Start);
        Assert.Equal((StageFeast.Logs, middle, -1), (There(), StageRules.Reached(town.World)!.Feast, StageRules.Reached(town.World)!.LitAt));
        town.Until(() => StageFeast.Burns(town.World, Ownership.FirstCity), 400);
    }

    // What lies in a home is private.
    [Fact]
    public void With_wood_only_in_the_homes_there_is_no_fire_and_no_family_loses_a_log()
    {
        var (town, people) = Eve();
        Entity[] homes = [.. town.World.All<Building>().Where(item => item.Component.Type == BuildingType.Hut).Select(item => item.Entity)];
        for (var i = 0; i < people.Length; i++)
        {
            town.World.Set(people[i], new Resident(homes[i % homes.Length].Id));
        }
        foreach (var home in homes)
        {
            town.World.Set(home, new Stock(Amounts.Of((Good.Wood, 6))));
        }
        town.Until(() => Cheering(town).Length >= people.Length - 2, Day / 9);
        for (var i = 0; i < 900; i++)
        {
            town.Run(1);
            Assert.All(homes, home => Assert.Equal(6, town.Stored(home, Good.Wood)));
        }
        Assert.Equal(-1, StageRules.Reached(town.World)!.LitAt);
    }

    // The logs of an oven bake the bread, the logs of a site are its walls, and an empty home waits for a family.
    [Theory]
    [InlineData(BuildingType.ChoppingPlace, 2, false, true)]
    [InlineData(BuildingType.ChoppingPlace, 1, false, false)]
    [InlineData(BuildingType.WoodCamp, 5, true, false)]
    [InlineData(BuildingType.Oven, 3, false, false)]
    [InlineData(BuildingType.ToolBench, 3, false, false)]
    [InlineData(BuildingType.Hut, 6, false, false)]
    public void Only_free_wood_of_the_city_burns(BuildingType type, int logs, bool isSite, bool burns)
    {
        var (town, people) = Eve();
        town.Building(BuildingType.Store, 24, 22, 0, (Good.Wood, 1));
        var place = isSite ? town.Site(type, 34, 34) : town.Building(type, 34, 34);
        town.World.Set(place, new Stock(Amounts.Of((Good.Wood, logs))));
        town.WaitUntil(Start);
        town.World.Set(place, new Stock(Amounts.Of((Good.Wood, logs))));
        foreach (var person in people)
        {
            // Nobody else fetches it.
            town.World.Remove<Errand>(person);
            town.World.Remove<Visit>(person);
        }
        Assert.Equal(burns, First(town, people[0], place) == Act.Take(place, Good.Wood, StageFeast.Logs));
    }

    // Somebody is on the way for two of the three logs, so only one of them is free.
    [Fact]
    public void Wood_that_somebody_fetches_already_stays_there()
    {
        var (town, people) = Eve();
        var store = town.Building(BuildingType.Store, 44, 40);
        var camp = town.Building(BuildingType.ChoppingPlace, 30, 36);
        town.WaitUntil(Start);
        town.World.Set(camp, new Stock(Amounts.Of((Good.Wood, 3))));
        Assert.Equal(Deed.Take, First(town, people[0], camp)?.Deed);
        town.World.Set(people[1], new Errand(ErrandKind.Haul, store.Id, camp.Id, Good.Wood, 2));
        Assert.NotEqual(Deed.Take, First(town, people[0], camp)?.Deed);
    }

    // Else a carrier is faster, and the walk to the forest was for nothing.
    [Fact]
    public void Nobody_else_takes_the_logs_that_somebody_fetches_for_the_fire()
    {
        var (town, people) = Eve();
        var camp = town.Building(BuildingType.ChoppingPlace, 30, 36, 0, (Good.Wood, 3));
        town.World.Set(people[0], new Visit(Deed.Celebrate, 0, 0, 9, SmallTown.At(26, 32)));
        town.World.Set(people[0], new Doing(Act.WalkTo(camp), 0, Day));
        Assert.Equal(1, new Ledger(town.World).Available(camp, Good.Wood));
    }

    // What the first guest does with empty hands at the door of this place.
    private static Act? First(SmallTown town, Entity person, Entity place)
    {
        town.World.Set(person, Hands.Empty);
        town.World.Set(person, Sim.Actions.Reach.Goal(town.World, place).Center);
        return new StageFeast(town.World, new Ways()).Step(person, new Visit(Deed.Celebrate, 0, 0, 9, SmallTown.At(26, 32)));
    }

    // Else a house stands in the flames.
    [Fact]
    public void Nobody_builds_on_the_place_of_the_feast_until_the_fire_is_out()
    {
        var (town, _) = Eve();
        town.Building(BuildingType.Store, 24, 22, 0, (Good.Wood, 20));
        var hut = new Building(BuildingType.Hut, 25, 31, 0);
        var beside = new Building(BuildingType.Hut, 30, 31, 0);
        Refusal At(Building place) => Placement.Check(town.World, place, Ownership.FirstCity);
        Assert.Equal(Refusal.None, At(hut));
        town.Until(() => Cheering(town).Length > 0, Day / 12);
        Assert.Equal(Refusal.FeastInTheWay, At(hut));
        town.Until(() => StageFeast.Burns(town.World, Ownership.FirstCity), Day / 12);
        town.WaitUntil(Clock.NightStart + StageFeast.Late + 100);
        Assert.Equal((Refusal.FeastInTheWay, Refusal.None), (At(hut), At(beside)));
        town.WaitUntil(Clock.NightStart + 700);
        Assert.Equal(Refusal.None, At(hut));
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
