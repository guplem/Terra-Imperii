using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// One blow at a time, with two bodies that only the test leads.
public sealed class BlowTests
{
    private readonly Arena _arena = new();

    private World World => _arena.World;

    // Two bodies in one place show a shield from the inside.
    [Fact]
    public void A_dodge_stops_before_the_body_of_an_enemy()
    {
        var (me, foe) = (_arena.Puppet(60_000, 60_000), _arena.Puppet(61_200, 60_000, _arena.Them));
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Dodge(new(90_000, 60_000))));
        _arena.Town.Run(8);
        Assert.InRange(Aim.Apart(World.Get<Position>(me), World.Get<Position>(foe)), 500, 1_000);
        Assert.True(World.Get<Position>(me).X < 61_200);
    }

    // Else a new weapon would hit like a fist.
    [Fact]
    public void Each_weapon_has_its_own_row() =>
        Assert.Equal(GoodKinds.Weapons.Length, GoodKinds.Weapons.Select(arm => Weapons.Of(Hands.Empty.With(arm, 1))).Append(Weapons.Of(Hands.Empty)).Distinct().Count() - 1);

    [Fact]
    public void A_blow_hurts_at_its_moment_and_nobody_can_stop_in_the_middle_of_it()
    {
        var (me, foe) = (_arena.Puppet(60_000, 60_000, 0, Good.Sword), _arena.Puppet(61_500, 60_000, _arena.Them));
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Strike(Attack.CutRight, World.Get<Position>(foe))));
        _arena.Town.Run(5);
        Assert.Equal(1_000, _arena.Health(foe));
        Assert.Equal(Refusal.NotReady, _arena.Start(me, Act.Wait(5)));
        _arena.Town.Run(1);
        Assert.InRange(_arena.Health(foe), 700, 950);
        Assert.Equal(Refusal.NotReady, _arena.Start(me, Act.Strike(Attack.CutLeft, World.Get<Position>(foe))));
        _arena.Town.Run(7);
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Strike(Attack.CutLeft, World.Get<Position>(foe))));
    }

    [Theory]
    [InlineData(Good.Spear, Attack.ThrustSpear, 2_200, true)]
    [InlineData(Good.Spear, Attack.ThrustSpear, 2_500, false)]
    [InlineData(Good.Sword, Attack.Thrust, 2_200, false)]
    [InlineData(Good.None, Attack.CutLeft, 1_000, true)]
    [InlineData(Good.None, Attack.CutLeft, 1_500, false)]
    public void Each_weapon_has_its_reach(Good weapon, Attack attack, int apart, bool hits)
    {
        var (me, foe) = (_arena.Puppet(60_000, 60_000, 0, weapon), _arena.Puppet(60_000 + apart, 60_000, _arena.Them));
        Assert.Equal(hits, _arena.Hit(me, foe, attack) > 0);
    }

    [Fact]
    public void A_blow_goes_where_the_person_looks_and_not_through_a_wall()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        var foe = _arena.Puppet(61_500, 60_000, _arena.Them);
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Strike(Attack.CutRight, new(60_000, 70_000))));
        _arena.Town.Run(14);
        Assert.Equal(1_000, _arena.Health(foe));

        // The hut covers the cells 34 to 36, and the foe is inside.
        _arena.Town.Building(BuildingType.Hut, 34, 34);
        World.Set(me, new Position(67_500, 71_000));
        World.Set(foe, new Position(68_500, 71_000));
        Assert.Equal(0, _arena.Hit(me, foe));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void A_shield_stops_a_blow_only_from_the_front(int side, int isHurt)
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        var foe = _arena.Puppet(61_500, 60_000, _arena.Them, aside: Good.Shield);
        Assert.Equal(Refusal.None, _arena.Start(foe, Act.Guard(new(61_500 - (side * 5_000), 60_000), 50)));
        Assert.Equal(isHurt, Math.Sign(_arena.Hit(me, foe)));
        Assert.Equal(isHurt == 0, Fighting.Breath(World, foe) < 1_000);
    }

    [Fact]
    public void A_shield_that_comes_too_late_or_an_arm_with_no_breath_does_not_help()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        var foe = _arena.Puppet(61_500, 60_000, _arena.Them, aside: Good.Shield);
        _arena.Start(me, Act.Strike(Attack.CutRight, World.Get<Position>(foe)));
        _arena.Town.Run(4);
        _arena.Start(foe, Act.Guard(World.Get<Position>(me), 20));
        _arena.Town.Run(10);
        var full = 1_000 - _arena.Health(foe);
        Assert.True(full > 0);

        World.Set(foe, Needs.Fresh with { Health = 1_000 });
        World.Set(foe, new Fighter(0, World.Now + 4, 0));
        _arena.Start(foe, Act.Guard(World.Get<Position>(me), 50));
        Assert.InRange(_arena.Hit(me, foe), 1, full - 10);
        Assert.Equal(Refusal.HandsEmpty, _arena.Start(me, Act.Guard(World.Get<Position>(foe), 5)));
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(6, false)]
    [InlineData(7, true)]
    [InlineData(0, true)]
    public void A_dodge_helps_only_at_the_right_moment(int after, bool isHurt)
    {
        // The dodge goes along the spear, so only the moment counts and not the way. The spear arrives in tick 7.
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Spear);
        var foe = _arena.Puppet(62_200, 60_000, _arena.Them);
        _arena.Start(me, Act.Strike(Attack.ThrustSpear, World.Get<Position>(foe)));
        _arena.Town.Run(after);
        Assert.Equal(Refusal.None, _arena.Start(foe, Act.Dodge(new(50_000, 60_000))));
        _arena.Town.Run(12);
        Assert.Equal(isHurt, _arena.Health(foe) < 1_000);
    }

    [Fact]
    public void A_dodge_is_a_short_step_and_costs_breath()
    {
        var me = _arena.Puppet(60_000, 60_000);
        for (var i = 1; i <= 4; i++)
        {
            Assert.Equal(Refusal.None, _arena.Start(me, Act.Dodge(new(90_000, 60_000))));
            _arena.Town.Run(7);
            Assert.Equal(new Position(60_000 + (i * AttackTimes.DodgeMillimetres), 60_000), World.Get<Position>(me));
        }
        World.Set(me, new Fighter(100, World.Now, 0));
        Assert.Equal(Refusal.OutOfBreath, _arena.Start(me, Act.Dodge(new(90_000, 60_000))));
        _arena.Town.Run(40);
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Dodge(new(90_000, 60_000))));
    }

    [Fact]
    public void Breath_practice_strength_age_and_sleep_change_the_force()
    {
        int Power(int practice = 0, int strength = 50, int age = 25, int breath = 1_000, int sleep = 1_000)
        {
            var person = _arena.Person(20_000, 20_000, 0, Good.Sword, practice: practice, age: age);
            World.Set(person, World.Get<Citizen>(person) with { Strength = strength });
            World.Set(person, World.Get<Needs>(person) with { Sleep = sleep });
            World.Set(person, new Fighter(breath, World.Now, 0));
            return Fighting.Power(World, person);
        }
        var normal = Power();
        Assert.True(Power(practice: 12_000) > normal * 5 / 4);
        Assert.True(Power(strength: 80) > normal * 6 / 5);
        Assert.True(Power(age: 65) < normal * 4 / 5);
        Assert.True(Power(breath: 100) < normal * 2 / 3);
        Assert.True(Power(sleep: 0) < normal);
        var fit = _arena.Person(20_000, 20_000);
        World.Set(fit, World.Get<Citizen>(fit) with { Fitness = 90 });
        var weak = _arena.Person(20_000, 20_000);
        World.Set(weak, World.Get<Citizen>(weak) with { Fitness = 10 });
        World.Set(fit, new Fighter(0, World.Now - 20, 0));
        World.Set(weak, new Fighter(0, World.Now - 20, 0));
        Assert.True(Fighting.Breath(World, fit) > Fighting.Breath(World, weak));
    }

    [Fact]
    public void Two_people_can_hit_each_other_in_the_same_tick()
    {
        var (a, b) = (_arena.Puppet(60_000, 60_000, 0, Good.Sword), _arena.Puppet(61_500, 60_000, _arena.Them, Good.Sword));
        foreach (var person in new[] { a, b })
        {
            World.Set(person, World.Get<Needs>(person) with { Health = 10 });
        }
        _arena.Start(a, Act.Strike(Attack.CutRight, World.Get<Position>(b)));
        _arena.Start(b, Act.Strike(Attack.CutRight, World.Get<Position>(a)));
        _arena.Town.Run(7);
        Assert.False(World.Has<Citizen>(a) || World.Has<Citizen>(b));
    }

    [Fact]
    public void A_stone_of_a_sling_needs_time_and_a_wall_stops_it()
    {
        var me = _arena.Puppet(40_000, 61_000, 0, Good.Sling, practice: 60_000);
        var foe = _arena.Puppet(52_000, 61_000, _arena.Them);
        _arena.Start(me, Act.Strike(Attack.Sling, World.Get<Position>(foe)));
        _arena.Town.Run(11);
        Assert.Single(World.All<Shot>());
        Assert.Equal(1_000, _arena.Health(foe));
        _arena.Town.Run(15);
        Assert.Empty(World.All<Shot>());

        var hits = 0;
        for (var i = 0; i < 20; i++)
        {
            World.Set(foe, Needs.Fresh with { Health = 1_000 });
            hits += _arena.Hit(me, foe, Attack.Sling) > 0 ? 1 : 0;
        }
        Assert.InRange(hits, 6, 20);
        _arena.Town.Building(BuildingType.Hut, 22, 29);
        World.Set(foe, Needs.Fresh with { Health = 1_000 });
        Assert.Equal(0, Enumerable.Range(0, 10).Sum(_ => _arena.Hit(me, foe, Attack.Sling)));
        Assert.Empty(World.All<Shot>());
    }

    [Fact]
    public void A_stone_ends_at_the_edge_of_the_map()
    {
        var me = _arena.Puppet(60_000, 3_000, 0, Good.Sling);
        _arena.Start(me, Act.Strike(Attack.Sling, new(60_000, 1_000)));
        for (var i = 0; i < 20; i++)
        {
            World.Tick();
            Assert.All(World.All<Shot>(), stone => Assert.True(World.Get<Position>(stone.Entity).Z >= 0));
        }
        Assert.Empty(World.All<Shot>());
    }

    [Fact]
    public void No_child_fights_and_nobody_hurts_a_child_or_an_own_person()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        var child = _arena.Person(61_000, 60_000, _arena.Them, age: 8);
        var friend = _arena.Puppet(61_000, 60_300);
        Assert.Equal(Refusal.TooYoung, _arena.Start(me, Act.Strike(Attack.CutRight, new(61_000, 60_000), child)));
        Assert.Equal(Refusal.WrongPlace, _arena.Start(me, Act.Strike(Attack.CutRight, new(61_000, 60_000), friend)));
        Assert.Equal(Refusal.TooYoung, _arena.Start(child, Act.Strike(Attack.CutRight, new(60_000, 60_000))));
        World.Set(child, new Doing(Act.Wait(500), World.Now, World.Now + 500));
        Assert.Equal((0, 1_000), (_arena.Hit(me, child), _arena.Health(friend)));
    }

    [Fact]
    public void A_sword_and_a_log_do_not_fit_in_the_same_hands()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword, Good.Shield);
        Assert.Equal((0, 0), (World.Get<Hands>(me).Room(Good.Wood, 60), World.Get<Hands>(me).Room(Good.Bread, 60)));
        World.Set(me, new Hands(Good.Wood, 1, Good.None));
        Assert.Equal(Refusal.HandsFull, _arena.Start(me, Act.Strike(Attack.CutRight, new(62_000, 60_000))));
        Assert.Equal(Refusal.HandsFull, _arena.Start(me, Act.Dodge(new(62_000, 60_000))));
    }

    [Fact]
    public void A_dead_person_leaves_the_weapons_and_the_family_is_sad()
    {
        var me = _arena.Puppet(60_000, 60_000, _arena.Them, Good.Sword);
        var foe = _arena.Puppet(61_500, 60_000, 0, Good.Spear, Good.Shield);
        var wife = _arena.Person(20_000, 20_000);
        World.Set(foe, new Family(wife.Id, 0, 0));
        World.Set(wife, new Family(foe.Id, 0, 0));
        World.Set(foe, World.Get<Needs>(foe) with { Health = 5 });
        _arena.Hit(me, foe);
        Assert.False(World.Has<Position>(foe));
        Assert.Equal((1, 1), (_arena.Town.Total(Good.Spear), _arena.Town.Total(Good.Shield)));
        Assert.True(World.Has<Grief>(wife));
        Assert.Equal(1, CityLog.Of(World).DiedInCombat);
        Assert.Contains(World.All<Notice>(), item => item.Component.Kind == NoticeKind.DiedInCombat);
    }

    [Fact]
    public void A_wound_heals_in_some_days_with_food_and_a_bed_and_not_without_food()
    {
        var home = _arena.Town.Building(BuildingType.Hut, 20, 20);
        var (hurt, outside, hungry) = (_arena.Puppet(41_000, 41_000), _arena.Puppet(60_000, 60_000), _arena.Puppet(62_000, 60_000));
        World.Set(hurt, new Terra.Sim.Homes.Resident(home.Id));
        void Feed(int health)
        {
            foreach (var person in new[] { hurt, outside, hungry })
            {
                World.Set(person, new Needs(person == hungry ? 100 : 900, 900, 900, 900, health == 0 ? _arena.Health(person) : health, Good.Bread));
                World.Set(person, new Wound(0));
            }
        }
        Feed(400);
        for (var i = 0; i < 12; i++)
        {
            Feed(0);
            _arena.Town.Run(Calendar.TicksPerDay / 12);
        }
        Assert.InRange(_arena.Health(hurt), 700, 900);
        Assert.InRange(_arena.Health(outside), 500, 600);
        Assert.Equal(400, _arena.Health(hungry));
        for (var i = 0; i < 12; i++)
        {
            Feed(0);
            _arena.Town.Run(Calendar.TicksPerDay / 6);
        }
        World.Set(hurt, World.Get<Needs>(hurt) with { Health = 1_000 });
        _arena.Town.Run(NeedSystem.Interval);
        Assert.False(World.Has<Wound>(hurt));
    }
}
