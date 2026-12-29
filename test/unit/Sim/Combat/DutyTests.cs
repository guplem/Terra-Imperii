using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

public sealed class DutyTests
{
    private const int Second = World.TicksPerSecond;
    private readonly Arena _arena = new();

    private World World => _arena.World;

    private bool IsNear(Entity person, Position place, int most = 8_000) => Reach.Near(World.Get<Position>(person), place, most);

    [Fact]
    public void Defenders_go_to_their_place_and_each_one_has_an_own_spot()
    {
        var people = Enumerable.Range(0, 5).Select(i => _arena.Person(20_000 + (i * 1_000), 20_000, weapon: Good.Spear)).ToArray();
        foreach (var person in people)
        {
            _arena.Duty(person, DutyKind.Defend, 0, Arena.Point(30, 30));
        }
        _arena.Town.Run(60 * Second);
        Assert.All(people, person => Assert.True(IsNear(person, SmallTown.At(30, 30))));
        // They wait, but the top bar does not call them idle.
        Assert.DoesNotContain(people, person => Idleness.IsFree(World, person) || Idleness.IsIdle(World, person));
        Assert.True(people.Select(person => Cell.Of(World.Get<Position>(person))).Distinct().Count() >= 4);
    }

    [Fact]
    public void A_patrol_walks_its_route_again_and_again()
    {
        var person = _arena.Person(20_000, 20_000);
        _arena.Duty(person, DutyKind.Patrol, 0, new([new(10, 10), new(30, 10)]));
        for (var i = 0; i < 2; i++)
        {
            _arena.Town.Until(() => IsNear(person, SmallTown.At(30, 10)), 60 * Second);
            _arena.Town.Until(() => IsNear(person, SmallTown.At(10, 10)), 60 * Second);
        }
    }

    [Fact]
    public void A_patrol_leaves_out_a_point_that_nobody_can_reach()
    {
        var arena = new Arena(ground: (c, _) => c == 40 ? Ground.River : Ground.Grass);
        var person = arena.Person(20_000, 20_000);
        arena.Duty(person, DutyKind.Patrol, 0, new([new(10, 10), new(50, 10), new(10, 30)]));
        arena.Town.Until(() => Reach.Near(arena.World.Get<Position>(person), SmallTown.At(10, 10), 8_000), 60 * Second);
        arena.Town.Until(() => Reach.Near(arena.World.Get<Position>(person), SmallTown.At(10, 30), 8_000), 60 * Second);
    }

    [Theory]
    [InlineData(DutyKind.Defend, false)]
    [InlineData(DutyKind.Follow, false)]
    [InlineData(DutyKind.Defend, true)]
    public void Nobody_waits_under_the_stones(DutyKind kind, bool isOverWater)
    {
        var arena = new Arena(ground: (c, _) => isOverWater && c == 34 ? Ground.River : Ground.Grass);
        var person = arena.Person(60_000, 60_000, weapon: Good.Spear);
        // Nobody goes over the water, so only a player can throw from there.
        var slinger = isOverWater ? arena.Puppet(76_000, 60_000, arena.Them, Good.Sling, practice: 50_000)
            : arena.Person(90_000, 60_000, arena.Them, Good.Sling, practice: 50_000);
        var friend = arena.Puppet(60_000, 62_000);
        arena.Duty(person, kind, kind == DutyKind.Follow ? friend.Id : 0, kind == DutyKind.Follow ? new([]) : Arena.Point(29, 29));
        if (!isOverWater)
        {
            arena.Duty(slinger, DutyKind.Attack, person.Id, new([]), arena.Them);
        }
        for (var i = 0; i < 180 * Second && arena.Stands(person) && arena.Health(slinger) >= 990; i++)
        {
            if (isOverWater)
            {
                arena.Start(slinger, Act.Strike(Attack.Sling, arena.World.Get<Position>(person)));
            }
            arena.World.Tick();
        }
        Assert.True(arena.Health(person) > 0);
        Assert.Equal(isOverWater, !arena.Stands(person));
    }

    [Fact]
    public void A_job_in_another_city_goes_on_after_the_night_at_home()
    {
        var arena = new Arena(isWar: false, size: 140);
        var home = arena.Town.Building(BuildingType.Hut, 4, 4);
        var person = arena.Person(200_000, 200_000);
        var foe = arena.Puppet(262_000, 262_000, arena.Them);
        arena.World.Set(person, new Terra.Sim.Homes.Resident(home.Id));
        arena.World.Set(person, Needs.Fresh with { Food = 1_000, Water = 1_000, Sleep = 200 });
        arena.World.Set(person, new Duty(DutyKind.Follow, foe.Id, new([]), 0, arena.World.Now, arena.World.Now));
        arena.World.Set(person, new Position(230_000, 230_000));
        void Until(Func<bool> condition) => arena.Town.Until(() =>
        {
            arena.World.Set(foe, Needs.Fresh with { Food = 900 });
            arena.World.Set(person, arena.World.Get<Needs>(person) with { Food = 900, Water = 900 });
            return condition();
        }, 9_000);
        Until(() => arena.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep);
        Until(() => !arena.World.Has<Errand>(person));
        Until(() => Reach.Near(arena.World.Get<Position>(person), arena.World.Get<Position>(foe), 50_000));
        Assert.True(arena.Stands(person));
    }

    [Fact]
    public void An_advance_ends_as_a_defence()
    {
        var person = _arena.Person(20_000, 20_000);
        _arena.Duty(person, DutyKind.Advance, 0, Arena.Point(30, 10));
        _arena.Town.Until(() => World.Get<Duty>(person).Kind == DutyKind.Defend, 60 * Second);
        Assert.True(IsNear(person, SmallTown.At(30, 10)));
    }

    [Theory]
    [InlineData(DutyKind.Follow)]
    [InlineData(DutyKind.Escort)]
    public void A_person_who_follows_stays_near_and_holds_the_place_when_the_other_dies(DutyKind kind)
    {
        var (person, friend) = (_arena.Person(20_000, 20_000), _arena.Puppet(24_000, 20_000));
        _arena.Duty(person, kind, friend.Id, new([]));
        ActionRules.Start(World, friend, Act.WalkTo(SmallTown.At(40, 40)));
        _arena.Town.Run(80 * Second);
        Assert.True(IsNear(friend, SmallTown.At(40, 40), 3_000));
        Assert.True(IsNear(person, World.Get<Position>(friend)));
        Terra.Sim.Families.Deaths.Die(World, friend, DeathCause.Hunger);
        _arena.Town.Run(20);
        Assert.Equal(DutyKind.Defend, World.Get<Duty>(person).Kind);
    }

    [Fact]
    public void An_escort_fights_the_enemy_of_its_friend_and_a_follower_only_a_near_one()
    {
        int Harm(DutyKind kind)
        {
            var arena = new Arena();
            var friend = arena.Puppet(60_000, 60_000);
            var person = arena.Person(58_000, 60_000, weapon: Good.Spear);
            var foe = arena.Puppet(68_000, 60_000, arena.Them);
            arena.Duty(person, kind, friend.Id, new([]));
            arena.Town.Run(15 * Second);
            return 1_000 - arena.Health(foe);
        }
        Assert.True(Harm(DutyKind.Escort) > 0);
        Assert.Equal(0, Harm(DutyKind.Follow));
    }

    [Fact]
    public void An_attack_ends_when_the_target_is_lost()
    {
        var (person, foe) = (_arena.Person(20_000, 20_000), _arena.Puppet(30_000, 20_000, _arena.Them));
        _arena.Duty(person, DutyKind.Attack, foe.Id, new([]));
        _arena.Town.Run(20);
        World.Set(foe, new Position(120_000, 120_000));
        _arena.Town.Run(5 * Second);
        Assert.True(World.Has<Duty>(person));
        for (var i = 0; i < 17 * Second; i++)
        {
            World.Set(person, new Position(20_000, 20_000));
            World.Tick();
        }
        // The soldier holds the place then. Only the player sends soldiers back to work.
        Assert.Equal(DutyKind.Defend, World.Get<Duty>(person).Kind);
    }

    // "People are afraid. Somebody with a bad wound, or alone against three, runs home." A soldier with neither stays.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Soldiers_whose_target_runs_or_dies_do_not_run_from_the_other_enemies(bool dies)
    {
        var foe = _arena.Person(40_000, 40_000, _arena.Them, Good.Sword);
        _arena.Person(47_000, 40_000, _arena.Them, Good.Sword);
        Entity[] mine = [.. Enumerable.Range(0, 3).Select(i => _arena.Person(37_000, 39_000 + (i * 1_000), 0, Good.Sword))];
        _arena.Duty(World.All<Hands>().Select(item => item.Entity).First(person => World.Get<Position>(person).X == 47_000), DutyKind.Defend, 0, Arena.Point(23, 20), _arena.Them);
        foreach (var person in mine)
        {
            _arena.Duty(person, DutyKind.Attack, foe.Id, new([]));
        }
        if (dies)
        {
            World.Destroy(foe);
        }
        else
        {
            World.Set(foe, new Flight(World.Now));
        }
        for (var i = 0; i < 30; i++)
        {
            _arena.Town.Run(1);
            Assert.DoesNotContain(World.All<Flight>(), item => mine.Contains(item.Entity));
        }
        Assert.All(mine, person => Assert.Equal(DutyKind.Defend, World.Get<Duty>(person).Kind));
    }

    [Fact]
    public void A_soldier_takes_a_weapon_and_a_shield_and_brings_them_back()
    {
        var ground = _arena.Ground((Good.Sword, 1), (Good.Shield, 1));
        var person = _arena.Person(40_000, 40_000);
        World.Set(person, new Hands(Good.None, 0, Good.StoneAxe));
        _arena.Duty(person, DutyKind.Defend, 0, Arena.Point(30, 30));
        _arena.Town.Until(() => World.Get<Hands>(person) is { Weapon: Good.Sword, HasShield: true }, 90 * Second);
        Assert.Equal((0, 0), (_arena.Town.Stored(ground, Good.Sword), _arena.Town.Stored(ground, Good.Shield)));
        _arena.Town.Order(new EndDuty(person.Id));
        _arena.Town.Until(() => _arena.Town.Stored(ground, Good.Sword) == 1 && _arena.Town.Stored(ground, Good.Shield) == 1, 240 * Second);
        Assert.False(World.Has<Duty>(person));
    }

    [Fact]
    public void A_soldier_eats_and_then_goes_back()
    {
        _arena.Town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 20));
        var person = _arena.Person(60_000, 60_000);
        World.Set(person, Needs.Fresh with { Food = 160, Sleep = 1_000, Water = 1_000 });
        _arena.Duty(person, DutyKind.Defend, 0, Arena.Point(30, 30));
        _arena.Town.Until(() => World.Get<Needs>(person).Food > 300, 200 * Second);
        _arena.Town.Until(() => IsNear(person, SmallTown.At(30, 30)), 60 * Second);
        Assert.True(World.Has<Duty>(person));
    }

    [Fact]
    public void An_escort_goes_to_bed_far_away_and_comes_back()
    {
        var home = _arena.Town.Building(BuildingType.Hut, 4, 4);
        var store = _arena.Town.Building(BuildingType.Store, 54, 54);
        var person = _arena.Person(100_000, 100_000);
        World.Set(person, new Terra.Sim.Homes.Resident(home.Id));
        World.Set(person, Needs.Fresh with { Food = 1_000, Water = 1_000, Sleep = 200 });
        _arena.Duty(person, DutyKind.Escort, store.Id, new([]));
        _arena.Town.Until(() => World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep, 8_000);
        Assert.False(IsNear(person, World.Get<Position>(store), 60_000));
        _arena.Town.Run(60 * Second);
        Assert.True(World.Has<Duty>(person));
        _arena.Town.Until(() => IsNear(person, World.Get<Position>(store), 20_000), 8_000);
    }

    [Fact]
    public void A_soldier_with_a_load_drops_it_and_fights()
    {
        var (person, foe) = (_arena.Person(60_000, 60_000), _arena.Puppet(66_000, 60_000, _arena.Them));
        World.Set(person, new Hands(Good.Wood, 1, Good.None));
        _arena.Duty(person, DutyKind.Attack, foe.Id, new([]));
        _arena.Town.Until(() => _arena.Health(foe) < 1_000, 200);
        Assert.Equal(1, _arena.Town.Total(Good.Wood));
    }

    [Fact]
    public void A_slinger_goes_around_a_house()
    {
        _arena.Town.Building(BuildingType.Hut, 30, 29);
        var (person, foe) = (_arena.Person(56_000, 61_000, weapon: Good.Sling), _arena.Puppet(70_000, 61_000, _arena.Them));
        _arena.Duty(person, DutyKind.Attack, foe.Id, new([]));
        _arena.Town.Until(() => _arena.Health(foe) < 1_000, 60 * Second);
    }

    [Theory]
    [InlineData(DutyKind.Defend)]
    [InlineData(DutyKind.Patrol)]
    public void Nobody_lures_a_soldier_away(DutyKind kind)
    {
        var person = _arena.Person(20_000, 20_000, weapon: Good.Spear);
        var foe = _arena.Puppet(30_000, 20_000, _arena.Them);
        _arena.Duty(person, kind, 0, kind == DutyKind.Patrol ? new([new(6, 6), new(10, 10)]) : Arena.Point(10, 10));
        for (var x = 30_000; x < 110_000; x += 250)
        {
            World.Set(foe, new Position(x, 20_000));
            World.Tick();
        }
        Assert.True(IsNear(person, SmallTown.At(10, 10), 25_000));
    }

    [Fact]
    public void Two_enemies_in_one_spot_can_still_fight()
    {
        var (person, foe) = (_arena.Person(60_000, 60_000), _arena.Puppet(60_000, 60_000, _arena.Them));
        _arena.Duty(person, DutyKind.Attack, foe.Id, new([]));
        _arena.Town.Until(() => _arena.Health(foe) < 1_000, 200);
    }

    [Fact]
    public void Orders_that_break_a_rule_are_refused()
    {
        var (person, friend, child) = (_arena.Person(20_000, 20_000), _arena.Person(24_000, 20_000), _arena.Person(26_000, 20_000, age: 8));
        var foe = _arena.Person(60_000, 60_000, _arena.Them);
        var hut = _arena.Town.Building(BuildingType.Hut, 40, 40);
        var puppet = _arena.Puppet(28_000, 20_000);
        Refusal Try(Order order)
        {
            var before = World.All<RefusedOrder>() is [.., var old] ? old.Entity.Id : 0;
            _arena.Town.Order(order);
            World.Tick();
            return World.All<RefusedOrder>() is [.., var last] && last.Entity.Id != before ? last.Component.Reason : Refusal.None;
        }
        Assert.Equal(Refusal.WrongPlace, Try(new StartDuty(person.Id, DutyKind.Attack, friend.Id, new([]))));
        Assert.Equal(Refusal.WrongPlace, Try(new StartDuty(person.Id, DutyKind.Attack, hut.Id, new([]))));
        Assert.Equal(Refusal.TooYoung, Try(new StartDuty(child.Id, DutyKind.Defend, 0, Arena.Point(3, 3))));
        Assert.Equal(Refusal.UnderControl, Try(new StartDuty(puppet.Id, DutyKind.Defend, 0, Arena.Point(3, 3))));
        Assert.Equal(Refusal.NoJobs, Try(new EndDuty(person.Id)));
        Try(new StartDuty(foe.Id, DutyKind.Defend, 0, Arena.Point(3, 3)));
        Assert.Empty(World.All<Duty>());
    }

    [Fact]
    public void The_job_ends_with_a_new_job_or_with_direct_control()
    {
        var store = _arena.Town.Building(BuildingType.WoodCamp, 40, 40);
        var (one, two) = (_arena.Person(20_000, 20_000), _arena.Person(24_000, 20_000));
        World.Set(one, new Job(store.Id, true));
        _arena.Duty(one, DutyKind.Defend, 0, Arena.Point(10, 10));
        _arena.Duty(two, DutyKind.Defend, 0, Arena.Point(10, 10));
        Assert.False(World.Has<Job>(one));
        _arena.Town.Order(new AssignJob(one.Id, store.Id));
        _arena.Town.Order(new TakeControl(two.Id));
        World.Tick();
        Assert.Empty(World.All<Duty>());
    }

    [Fact]
    public void People_practice_in_the_training_ground_and_get_better()
    {
        var ground = _arena.Ground();
        var places = World.Get<Building>(ground).Kind.Drill!.Places;
        var people = Enumerable.Range(0, places + 1).Select(i => _arena.Puppet(21_000 + (i * 700), 21_000)).ToArray();
        var before = Fighting.Level(World, people[0]);
        Assert.All(people[..places], person => Assert.Equal(Refusal.None, _arena.Start(person, new Act(Deed.Train, ground.Id))));
        Assert.Equal(Refusal.NotReady, _arena.Start(people[^1], new Act(Deed.Train, ground.Id)));
        _arena.Town.Run(Drills.Ticks + 1);
        Assert.True(Fighting.Level(World, people[0]) > before);
        Assert.Equal(1_000, _arena.Health(people[0]));
    }

    [Fact]
    public void Workers_of_the_training_ground_practice_until_they_are_good()
    {
        var ground = _arena.Ground();
        var (fresh, old) = (_arena.Person(30_000, 30_000), _arena.Person(32_000, 30_000, practice: 100_000));
        World.Set(fresh, new Job(ground.Id, true));
        World.Set(old, new Job(ground.Id, true));
        _arena.Town.Run(60 * Second);
        Assert.True(World.Get<Skills>(fresh).Practice(Skill.Fighting) > 0);
        Assert.Equal(100_000, World.Get<Skills>(old).Practice(Skill.Fighting));
    }
}
