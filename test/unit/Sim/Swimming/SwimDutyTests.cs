using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Combat;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Swimming;

// People with a home, food and water live beside a river for two days. Nobody swims to and fro.
public sealed class SwimDutyTests
{
    private const int Row = 41_000;
    private const int NoFord = 999;
    private const int FarFord = 150;
    private const int TwoDays = 2 * Calendar.TicksPerDay;

    private static readonly CellList Over = Arena.Point(40, Row / Land.CellSize);

    // The home and the store are on the west side.
    private readonly Dictionary<int, Entity> _homes = [];

    private static bool IsDeep(Arena arena, Entity person) => SwimRules.IsInDeepWater(arena.World, arena.World.Get<Position>(person));

    // A river with no ford gives no water to drink, so each side has a well for each city.
    private static Arena Land180(int ford, bool isWar = false)
    {
        var arena = new Arena(isWar, 180, (c, r) => c is >= 30 and <= 33 && (r < ford || r > ford + 4) ? Ground.River : Ground.Grass);
        foreach (var (column, city) in new[] { (22, 0), (54, 0), (22, arena.Them), (54, arena.Them) })
        {
            Ownership.Give(arena.World, arena.Town.Building(BuildingType.Well, column, city == 0 ? 30 : 34, 0), city);
        }
        return arena;
    }

    private Entity Soldier(Arena arena, int x, int z = Row, int city = 0, bool isWest = true)
    {
        if (!_homes.TryGetValue(city, out var home))
        {
            home = arena.Town.Building(BuildingType.Hut, isWest ? 15 : 48, 20, 0, (Good.Wood, 20));
            var store = arena.Town.Building(BuildingType.Store, isWest ? 15 : 48, 40, 0, (Good.Bread, 60));
            Ownership.Give(arena.World, home, city);
            Ownership.Give(arena.World, store, city);
            _homes[city] = home;
        }
        var person = arena.Person(x, z, city, Good.Spear, practice: 2_000);
        arena.World.Set(person, new Resident(home.Id));
        return person;
    }

    // The times that the person came to the other side, and the ticks in deep water.
    private static (int Crossings, int Wet) Live(Arena arena, Entity person, int ticks)
    {
        var isWest = arena.World.Get<Position>(person).X < 64_000;
        var (crossings, wet) = (0, 0);
        for (var i = 0; i < ticks; i++)
        {
            arena.Town.Run(1);
            Assert.True(arena.World.Has<Citizen>(person), $"The person died after {i} ticks and {crossings} crossings.");
            wet += IsDeep(arena, person) ? 1 : 0;
            var x = arena.World.Get<Position>(person).X;
            if ((x < 60_000 || x > 68_000) && x < 60_000 != isWest)
            {
                (isWest, crossings) = (!isWest, crossings + 1);
            }
        }
        return (crossings, wet);
    }

    private static Refusal? Refused(Arena arena, StartDuty order)
    {
        OrderSystem.Give(arena.World, order);
        arena.World.Tick();
        return arena.World.All<RefusedOrder>().Select(item => (Refusal?)item.Component.Reason).SingleOrDefault();
    }

    // Food, water and the bed need a way on foot, so the soldier would die there.
    [Theory]
    [InlineData(DutyKind.Advance)]
    [InlineData(DutyKind.Defend)]
    [InlineData(DutyKind.Attack)]
    [InlineData(DutyKind.Follow)]
    [InlineData(DutyKind.Escort)]
    [InlineData(DutyKind.Patrol)]
    public void Nobody_gets_an_order_with_no_way_on_foot(DutyKind kind)
    {
        var arena = Land180(NoFord, true);
        var me = Soldier(arena, 44_000);
        var other = arena.Puppet(80_000, Row, kind == DutyKind.Attack ? arena.Them : 0);
        var order = kind < DutyKind.Attack ? new StartDuty(me.Id, kind, 0, kind == DutyKind.Patrol ? new([new Cell(40, 20), new Cell(40, 24)]) : Over)
            : new StartDuty(me.Id, kind, other.Id, new([]));
        Assert.Equal(Refusal.NoWay, Refused(arena, order));
        Assert.False(arena.World.Has<Duty>(me));
    }

    // Who sleeps in a house or swims comes out again. A false "no way" would stop an order in the night.
    [Theory]
    [InlineData(15, 15, FarFord, Refusal.None)]
    [InlineData(15, 45, FarFord, Refusal.None)]
    [InlineData(15, 31, FarFord, Refusal.None)]
    [InlineData(31, 15, FarFord, Refusal.None)]
    [InlineData(31, 32, FarFord, Refusal.None)]
    [InlineData(15, 45, NoFord, Refusal.NoWay)]
    public void An_order_counts_the_way_out_of_a_house_and_of_the_water(int from, int to, int ford, Refusal answer)
    {
        foreach (var kind in new[] { DutyKind.Attack, DutyKind.Follow, DutyKind.Escort })
        {
            var arena = Land180(ford, true);
            arena.Town.Building(BuildingType.Hut, 15, 20);
            arena.Town.Building(BuildingType.Hut, 45, 20);
            var (me, other) = (arena.Puppet(Inside(from), Row, 0), arena.Puppet(Inside(to), Row, kind == DutyKind.Attack ? arena.Them : 0));
            Assert.Equal(answer, DutyWay.Check(arena.World, new Ways(), new(me.Id, kind, other.Id, new([]))));
        }
    }

    // In a game over the network, the order arrives some ticks after the button. The person can be out of the house then.
    [Theory]
    [InlineData(15, 24)]
    [InlineData(31, 36)]
    public void A_person_who_just_left_a_house_or_the_water_can_hold_the_place(int button, int now)
    {
        var arena = Land180(FarFord);
        arena.Town.Building(BuildingType.Hut, 15, 20);
        var me = arena.Puppet(Inside(now), Row);
        Assert.Equal(Refusal.None, DutyWay.Check(arena.World, new Ways(), new(me.Id, DutyKind.Defend, 0, new([Cell.Of(new(Inside(button), Row))]))));
    }

    // The middle of a hut of this column, or of a cell of the river.
    private static int Inside(int column) => ((column + (column is 15 or 45 ? 1 : 0)) * Land.CellSize) + 1_000;

    [Fact]
    public void A_soldier_swims_to_a_far_post_only_when_a_ford_leads_there_too()
    {
        var arena = Land180(FarFord);
        var me = Soldier(arena, 44_000);
        arena.Duty(me, DutyKind.Advance, 0, Over);
        var (crossings, _) = Live(arena, me, TwoDays);
        Assert.InRange(crossings, 1, 9);
    }

    [Fact]
    public void A_patrol_walks_over_the_ford_and_stays_dry()
    {
        var arena = Land180(FarFord);
        var me = arena.Person(44_000, Row, 0, Good.Spear);
        arena.Duty(me, DutyKind.Patrol, 0, new([new Cell(22, 20), new Cell(40, 20)]));
        var (crossings, wet) = Live(arena, me, 6_000);
        Assert.True(crossings > 0);
        Assert.Equal(0, wet);
    }

    // The bridge behind the soldier is gone.
    [Fact]
    public void A_soldier_on_the_wrong_side_swims_home_one_time_and_stays()
    {
        var arena = Land180(NoFord);
        var me = Soldier(arena, 80_000);
        arena.World.Set(me, new Duty(DutyKind.Defend, 0, Over, 0, 0, 0));
        Assert.Equal(1, Live(arena, me, TwoDays).Crossings);
    }

    [Theory]
    [InlineData(NoFord)]
    [InlineData(FarFord)]
    public void After_a_peace_in_the_middle_of_a_swim_nobody_goes_to_and_fro(int ford)
    {
        var arena = Land180(ford, true);
        var me = Soldier(arena, 48_000);
        var foe = arena.Puppet(80_000, Row, arena.Them);
        if (ford == FarFord)
        {
            arena.Duty(me, DutyKind.Attack, foe.Id, new([]));
            arena.Town.Until(() => IsDeep(arena, me), 1_500);
        }
        else
        {
            // The bridge went away below the soldier.
            arena.World.Set(me, new Duty(DutyKind.Attack, foe.Id, new([]), 0, 0, 0));
            arena.World.Set(me, new Position(65_000, Row));
        }
        Wars.End(arena.World, 0, arena.Them);
        Duties.StopAttacks(arena.World, 0, arena.Them);
        // To the bank, and one time home.
        arena.Town.Run(500);
        Assert.False(IsDeep(arena, me));
        Assert.InRange(Live(arena, me, TwoDays).Crossings, 0, ford == NoFord ? 1 : 9);
    }

    // The computer leads the raiders of a neighbor, and it does not ask for the way.
    [Theory]
    [InlineData(NoFord, 0, 0)]
    [InlineData(FarFord, 1, 9)]
    public void The_raiders_of_a_neighbor_do_not_go_to_and_fro(int ford, int least, int most)
    {
        var arena = Land180(ford);
        var raider = Soldier(arena, 44_000, city: arena.Them);
        Assert.Equal(Refusal.None, Duties.Start(arena.World, raider, new(raider.Id, DutyKind.Advance, 0, Over)));
        Assert.InRange(Live(arena, raider, TwoDays).Crossings, least, most);
    }

    // A worker, a carrier and a neighbor ask for a way on foot before each errand. Only the way home can be a swim.
    [Theory, Trait("Time", "Long")]
    [InlineData(0, true, false)]
    [InlineData(0, true, true)]
    [InlineData(0, false, true)]
    [InlineData(1, true, false)]
    public void Nobody_swims_to_and_fro_between_the_home_and_the_work(int neighbor, bool hasFoodAtHome, bool hasFoodHere)
    {
        var arena = Land180(NoFord);
        var city = neighbor * arena.Them;
        var home = arena.Town.Building(BuildingType.Hut, 15, 20, 0, (Good.Wood, 20));
        Ownership.Give(arena.World, home, city);
        foreach (var (column, isThere) in new[] { (15, hasFoodAtHome), (44, hasFoodHere) })
        {
            if (isThere)
            {
                Ownership.Give(arena.World, arena.Town.Building(BuildingType.Store, column, 40, 0, (Good.Bread, 60)), city);
            }
        }
        var camp = arena.Town.Building(BuildingType.WoodCamp, 44, 24, 0, (Good.StoneAxe, 1), (Good.Wood, 5));
        Ownership.Give(arena.World, camp, city);
        arena.Town.Tree(50, 20);
        var worker = arena.Person(80_000, Row, city);
        arena.World.Set(worker, new Resident(home.Id));
        arena.World.Set(worker, new Job(camp.Id, true));
        Assert.InRange(Live(arena, worker, TwoDays).Crossings, 0, 1);
    }
}
