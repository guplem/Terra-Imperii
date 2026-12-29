using Terra.Measure;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Pastimes;

public sealed class VisitTests
{
    // Homes and people around one place, with nothing to work on.
    private static (SmallTown Town, Entity Place) Around(BuildingType type, int people, int size = 100)
    {
        var town = new SmallTown(size);
        var place = town.Building(type, 40, 40);
        for (var i = 0; i < people; i++)
        {
            if (i % 5 == 0)
            {
                town.Building(BuildingType.Hut, 20 + (i / 5 * 5), 54, 2);
            }
            town.Settler(22 + (i % 5) + (i / 5 * 5), 51);
        }
        return (town, place);
    }

    [Fact, Trait("Time", "Long")]
    public void A_market_in_a_town_of_80_has_visitors_at_noon_and_is_empty_at_night()
    {
        var world = GrownCity.Create(80);
        var market = GrownCity.Add(world, Ownership.FirstCity, Cell.Of(Placement.TheLand(world).Start), BuildingType.Market);
        int Visitors() => world.All<Doing>().Count(item => item.Component.Act.Deed == Deed.Browse && item.Component.Act.Target == market.Id);
        var (noon, night, most) = (0, 0, 0);

        const int Noon = Clock.NightStart / 2;

        // On one day, everybody can have work at noon. So it looks at three days.
        for (var i = 0; i < 4 * Day; i++)
        {
            world.Tick();
            var hour = Clock.TimeOfDay(world.Now);
            noon += i > Day && hour is > Noon - 500 and < Noon + 500 ? Visitors() : 0;
            night += hour > Clock.NightStart + (Day * 11 / 60) ? Visitors() : 0;
            most = Math.Max(most, Visitors());
        }
        Assert.True(noon > 3 * 1_000, $"There was somebody for {noon} ticks of people around noon.");
        Assert.Equal(0, night);
        Assert.InRange(most, 3, 12);
    }

    [Fact]
    public void A_full_market_keeps_the_first_place_for_its_seller()
    {
        var (town, market) = Around(BuildingType.Market, 14);
        var world = town.World;
        CoinRules.Allow(world);
        CoinRules.Change(world, Ownership.FirstCity, chest => chest with { PaySince = 0 });
        var people = world.All<Needs>().Select(item => item.Entity).ToArray();
        Assert.Equal(11, Visits.Free(world, market));
        foreach (var person in people.Take(13))
        {
            if (Visits.Place(world, person, market) is { } number)
            {
                world.Set(person, new Visit(Deed.Browse, market.Id, number, 1));
            }
        }
        Assert.Equal(0, Visits.Free(world, market));
        Assert.Equal(Enumerable.Range(1, 11), world.All<Visit>().Select(item => item.Component.Number).Order());
        Assert.Equal(0, Visits.Place(world, people[13], market, isHost: true));
    }

    [Fact]
    public void Who_prays_keeps_the_place_and_nobody_walks_about_in_the_temple()
    {
        var (town, temple) = Around(BuildingType.Temple, 1);
        var person = town.World.All<Needs>()[0].Entity;
        town.Order(new GoOut(person.Id, temple.Id));
        List<int> numbers = [];
        for (var i = 0; i < 1_500; i++)
        {
            town.Run(1);
            if (town.World.TryGet<Visit>(person, out var visit) && visit is { ByOrder: true })
            {
                numbers.Add(visit.Number);
            }
        }
        Assert.True(numbers.Count > 500, $"The visit lasted {numbers.Count} ticks.");
        Assert.Single(numbers.Distinct());
    }

    [Theory]
    [InlineData(BuildingType.Shrine, 15)]
    [InlineData(BuildingType.Temple, 25)]
    public void The_mood_comes_from_the_visit_and_not_from_the_temple_alone(BuildingType type, int joy)
    {
        var (town, temple) = Around(type, 1);
        var person = town.World.All<Needs>()[0].Entity;
        town.World.Set(person, new Controlled());
        town.Run(400);
        Assert.Null(Worth(town, person, MoodCause.Temple));
        town.Do(person, Act.WalkTo(temple));
        town.Do(person, Act.Visit(Deed.Pray, temple, 50));
        town.Run(101);
        Assert.Equal(joy, Worth(town, person, MoodCause.Temple));
    }

    [Fact]
    public void A_visit_lasts_over_the_winter_and_then_it_fades()
    {
        int After(int days) => Joys.Value(new(MoodCause.Temple, 0, 10, 15), (long)days * Day / 2);
        Assert.Equal([15, 15, 9, 4, 0, 0], ((int[])[0, 7, 8, 9, 10, 40]).Select(After));
    }

    [Fact]
    public void A_far_market_helps_less_and_the_reason_says_so()
    {
        int From(int metres) => Joys.Value(new(MoodCause.Market, 0, metres, 10), 0);
        Assert.Equal([10, 10, 7, 4], ((int[])[20, 130, 195, 260]).Select(From));

        var town = new SmallTown();
        var (near, far) = (town.Settler(10, 10), town.Settler(20, 20));
        town.Remembers(near, MoodCause.Market, 100);
        town.Remembers(far, MoodCause.Market, 200);
        town.Run(101);
        Assert.Equal((10, null), (Worth(town, near, MoodCause.Market), Worth(town, near, MoodCause.MarketFar)));
        Assert.Equal((null, 6), (Worth(town, far, MoodCause.Market), Worth(town, far, MoodCause.MarketFar)));
    }

    [Fact]
    public void Nobody_walks_to_a_market_that_is_too_far()
    {
        var town = new SmallTown(180);
        town.Building(BuildingType.Market, 160, 160);
        town.Building(BuildingType.Hut, 10, 10);
        var person = town.Settler(12, 16);
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            Assert.False(town.World.TryGet<Visit>(person, out var visit) && visit.At != 0 && visit.Deed == Deed.Browse);
        }
    }

    [Fact]
    public void A_small_child_has_a_part_in_the_visit_of_a_parent()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 20, 20);
        var parents = town.Couple(20, 26);
        var (child, stranger) = (town.Child(22, 26, 3, parents), town.Settler(24, 26, 3));
        town.World.Set(stranger, new Family(0, 0, parents.Man.Id));
        town.Run(101);
        town.Remembers(parents.Woman, MoodCause.Temple);
        town.Run(101);
        Assert.Equal(15, Worth(town, child, MoodCause.Temple));
        Assert.Null(Worth(town, parents.Man, MoodCause.Temple));
        Assert.Null(Worth(town, stranger, MoodCause.Temple));
    }

    // Others go in and out there, and they would walk through somebody who stands.
    [Theory]
    [InlineData(BuildingType.Market)]
    [InlineData(BuildingType.Temple)]
    [InlineData(BuildingType.Well)]
    public void Nobody_waits_before_a_door(BuildingType type)
    {
        var (town, place) = Around(type, 20);
        var doors = town.World.All<Building>().Select(item => item.Component.Entrance).ToArray();
        var (waits, visits) = (0, 0);
        for (var i = 0; i < Day; i++)
        {
            town.Run(1);
            foreach (var (person, doing) in town.World.All<Doing>())
            {
                visits += doing.Act.Target == place.Id ? 1 : 0;
                if (doing.Act.Deed != Deed.Wait)
                {
                    continue;
                }
                waits++;
                var at = Cell.Of(town.World.Get<Position>(person));
                Assert.DoesNotContain(doors, door => Math.Abs(door.C - at.C) <= 1 && Math.Abs(door.R - at.R) <= 1);
            }
        }
        Assert.True(visits > 100 && waits > 100, $"{visits} visits, {waits} waits.");
    }

    [Fact]
    public void A_person_with_no_home_does_not_sleep_before_a_door()
    {
        var town = new SmallTown();
        var door = town.World.Get<Building>(town.Building(BuildingType.Market, 30, 30)).Entrance;
        var person = town.Settler(door.C, door.R, needs: Needs.Fresh with { Sleep = 0 });
        town.Until(() => town.Does(person) == Deed.Sleep, 200);
        var at = Cell.Of(town.World.Get<Position>(person));
        Assert.True(Math.Max(Math.Abs(at.C - door.C), Math.Abs(at.R - door.R)) is > 1 and < 6, $"{at} at {door}");
    }

    [Fact]
    public void A_visitor_goes_to_work_when_work_comes()
    {
        var (town, _) = Around(BuildingType.Market, 5);
        town.Building(BuildingType.Store, 60, 60, 0, (Good.Wood, 40));
        town.Until(() => town.World.All<Visit>().Count >= 3, 2_000);
        town.Order(new PlaceBuilding(BuildingType.Hut, 50, 60, 0));
        town.Until(() => town.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Haul), 60);
        town.Run(1);
        Assert.All(town.World.All<Errand>(), item => Assert.False(town.World.Has<Visit>(item.Entity)));
    }

    [Fact]
    public void Each_visitor_has_an_own_place_and_a_full_market_takes_nobody_more()
    {
        var (town, market) = Around(BuildingType.Market, 40);
        var kind = Visits.GuestsOf(town.World, market)!;
        var most = 0;
        for (var i = 0; i < 3_000; i++)
        {
            town.Run(1);
            var numbers = town.World.All<Visit>().Where(item => item.Component.At == market.Id).Select(item => item.Component.Number).ToArray();
            Assert.Equal(numbers.Length, numbers.Distinct().Count());
            Assert.All(numbers, number => Assert.InRange(number, 0, kind.Places - 1));
            // With two people, one shows something and one looks at it.
            Assert.True(numbers.Length < 2 || i < 200 || numbers.Any(number => number < kind.Hosts));
            most = Math.Max(most, numbers.Length);
        }
        Assert.Equal(kind.Places, most);
    }

    [Fact]
    public void Who_gets_an_order_to_go_out_goes_there_and_work_waits()
    {
        var (town, temple) = Around(BuildingType.Temple, 1);
        var person = town.World.All<Needs>()[0].Entity;
        town.Building(BuildingType.Store, 60, 60, 0, (Good.Wood, 40));
        town.Site(BuildingType.Hut, 50, 60);
        town.Order(new GoOut(person.Id, temple.Id));
        town.Until(() => town.Does(person) == Deed.Pray, 1_000);
        Assert.False(town.World.Has<Errand>(person));
        town.Until(() => town.World.Has<Errand>(person), 1_000);
        Assert.NotNull(Joys.Of(town.World, person, MoodCause.Temple));
    }

    [Fact]
    public void Who_gets_an_order_to_go_out_puts_the_load_and_the_tool_away_first()
    {
        var (town, temple) = Around(BuildingType.Temple, 1);
        var person = town.World.All<Needs>()[0].Entity;
        var quarry = town.Building(BuildingType.Quarry, 26, 62);
        town.World.Set(person, new Hands(Good.Wood, 1, Good.StonePick, quarry.Id));
        town.Order(new GoOut(person.Id, temple.Id));
        town.Until(() => town.Does(person) == Deed.Pray, 2_000);
        Assert.Equal(Hands.Empty, town.World.Get<Hands>(person));
        Assert.Equal((1, 1), (town.Total(Good.Wood), town.Stored(quarry, Good.StonePick)));
    }

    [Fact]
    public void A_child_with_no_parent_goes_along_with_the_adults_of_the_home()
    {
        var (town, _) = Around(BuildingType.Temple, 1);
        var woman = town.World.All<Needs>()[0].Entity;
        town.Until(() => town.World.Has<Resident>(woman), 100);
        var orphan = town.Settler(24, 51, 9);
        town.World.Set(orphan, town.World.Get<Resident>(woman));
        town.Remembers(woman, MoodCause.Temple);
        Assert.NotNull(Joys.Of(town.World, orphan, MoodCause.Temple));
    }

    [Fact]
    public void An_order_to_go_out_needs_an_open_place_for_visitors()
    {
        var (town, temple) = Around(BuildingType.Temple, 2);
        var (person, led) = (town.World.All<Needs>()[0].Entity, town.World.All<Needs>()[1].Entity);
        town.World.Set(led, new Controlled());
        var infant = town.Settler(30, 30, 2);
        var (hut, site) = (town.World.All<Building>()[1].Entity, town.Site(BuildingType.Market, 60, 60));
        foreach (var (who, where, reason) in ((Entity, int, Refusal)[])[
            (person, hut.Id, Refusal.WrongPlace), (person, site.Id, Refusal.WrongPlace), (person, 9_999, Refusal.Gone),
            (infant, temple.Id, Refusal.TooYoung), (led, temple.Id, Refusal.UnderControl)])
        {
            town.Order(new GoOut(who.Id, where));
            town.Run(1);
            Assert.Equal(reason, town.World.All<RefusedOrder>()[^1].Component.Reason);
        }
    }

    [Fact]
    public void A_visit_ends_when_the_building_goes_away()
    {
        var (town, market) = Around(BuildingType.Market, 5);
        town.Until(() => town.World.All<Doing>().Any(item => item.Component.Act.Deed == Deed.Browse), 2_000);
        town.Order(new Demolish(market.Id));
        town.Run(120);
        Assert.DoesNotContain(town.World.All<Visit>(), item => item.Component.At == market.Id);
    }

    [Fact]
    public void Who_looks_at_a_stall_finishes_that_before_new_work()
    {
        var (town, market) = Around(BuildingType.Market, 1);
        bool Looks(Entity person) => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Browse;
        town.Until(() => town.World.All<Visit>().Any(item => Looks(item.Entity)), 2_000);
        var visitor = town.World.All<Visit>().First(item => Looks(item.Entity)).Entity;
        var end = town.World.Get<Doing>(visitor).Until;
        town.Building(BuildingType.Store, 24, 24, 0, (Good.Wood, 60));
        town.Site(BuildingType.Hut, 34, 24);
        town.Run((int)(end - town.World.Now) - 1);
        Assert.True(Looks(visitor));
        town.Until(() => town.World.All<Errand>().Any(item => item.Entity == visitor), 400);
    }

    [Fact]
    public void Idle_people_stay_idle_at_the_market_at_noon_but_not_in_the_evening()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20);
        town.World.Set(person, new Doing(Act.Visit(Deed.Browse, new(1), 100), 0, 100));
        town.World.Set(person, new Visit(Deed.Browse, 1, 0, 1));
        Assert.True(Idleness.IsIdle(town.World, person));
        town.World.Set(person, new Visit(Deed.Browse, 1, 0, 1, ByOrder: true));
        Assert.False(Idleness.IsIdle(town.World, person));
        town.World.Remove<Visit>(person);
        town.WaitUntil(Clock.NightStart + 10);
        town.World.Set(person, new Visit(Deed.Rest, 1, 0, 1));
        Assert.False(Idleness.IsIdle(town.World, person));
    }

    internal static int? Worth(SmallTown town, Entity person, MoodCause cause) =>
        Mood.Of(town.World, person).Reasons.Items.FirstOrDefault(reason => reason.Cause == cause)?.Value;
}
