using System.Numerics;
using Terra.Play.Fights;
using Terra.Sim.Actions;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Tests.Combat;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Fights;

// What the screen shows of a fight. Each test plays the real rules and looks at many pictures between the ticks.
public sealed class FightPosesTests
{
    private const int Pictures = 6;
    private readonly Arena _arena = new();
    private readonly FightPoses _poses;

    public FightPosesTests() => _poses = new(_arena.World);

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private FightPose? Now(Entity person, double part = 1) =>
        _poses.Of(person, _arena.World.Now - 1 + part, Metres(_arena.World.Get<Position>(person)), Vector2.Zero);

    // All pictures of some ticks.
    private List<FightPose?> Film(Entity person, int ticks)
    {
        List<FightPose?> all = [];
        for (var i = 0; i < ticks; i++)
        {
            _arena.World.Tick();
            all.AddRange(Enumerable.Range(1, Pictures).Select(part => Now(person, part / (double)Pictures)));
        }
        return all;
    }

    [Theory]
    [InlineData(Good.Sword, Attack.CutDown, 1_200)]
    [InlineData(Good.Sword, Attack.Thrust, 1_300)]
    [InlineData(Good.Spear, Attack.ThrustSpear, 1_500)]
    public void A_weapon_that_meets_a_body_stops_there_and_goes_back_on_the_same_way(Good weapon, Attack attack, int apart)
    {
        var (me, foe) = (_arena.Puppet(60_000, 60_000, 0, weapon), _arena.Puppet(60_000 + apart, 60_000, _arena.Them));
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Strike(attack, _arena.World.Get<Position>(foe), foe)));
        var times = AttackTimes.Of(attack);
        var film = Film(me, times.Total / 100).Select(pose => pose!.Value).ToArray();
        Assert.True(_arena.Health(foe) < 1_000);
        Assert.All(film, pose => Assert.Equal(new Vector2(1, 0), Vector2.Normalize(pose.Face!.Value)));
        var farthest = film.Max(pose => pose.Progress!.Value);
        // The weapon of the animation touches the body a moment after the wind-up, and never goes on.
        Assert.InRange(farthest * times.Total, times.WindUp, times.WindUp + 120);
        Assert.InRange(film[^1].Progress!.Value, 0, 0.1f);
        for (var i = 1; i < film.Length; i++)
        {
            Assert.True(Math.Abs(film[i].Progress!.Value - film[i - 1].Progress!.Value) < 0.06f);
            Assert.True(Math.Abs(film[i].Lean - film[i - 1].Lean) < 0.05f);
            Assert.True(Math.Abs(film[i].Slip - film[i - 1].Slip) < 0.15f);
        }
        // At the hit, the way of the arm, the step and the hands on the shaft is the way to the body.
        var hit = film.MaxBy(pose => pose.Progress!.Value);
        Assert.Equal(apart, AttackTimes.Contact(Weapons.Of(_arena.World.Get<Sim.Citizens.Hands>(me)), attack) + ((hit.Lean - hit.Slip) * 1000), 30f);
    }

    [Fact]
    public void A_blow_in_the_air_goes_to_its_end_and_a_shield_throws_it_back()
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Strike(Attack.CutRight, new(62_000, 60_000))));
        Assert.All(Film(me, 11), pose => Assert.Equal(FightMove.CutRight, pose!.Value.Move));
        Assert.True(Now(me)!.Value.Progress > 0.9f);
        _arena.Town.Run(5);
        var foe = _arena.Puppet(61_200, 60_000, _arena.Them, Good.Sword, Good.Shield);
        _arena.Start(me, Act.Strike(Attack.CutDown, _arena.World.Get<Position>(foe), foe));
        _arena.Start(foe, Act.Guard(_arena.World.Get<Position>(me), 30));
        var (mine, theirs) = (new List<FightMove>(), new List<FightMove>());
        for (var i = 0; i < 16; i++)
        {
            _arena.World.Tick();
            for (var part = 1; part <= Pictures; part++)
            {
                mine.Add(Now(me, part / (double)Pictures)?.Move ?? default);
                theirs.Add(Now(foe, part / (double)Pictures)?.Move ?? default);
            }
        }
        Assert.Equal(1_000, _arena.Health(foe));
        Assert.Equal([FightMove.CutDown, FightMove.Blocked, FightMove.Ready], mine.Distinct());
        Assert.Equal([FightMove.RaiseShield, FightMove.HoldShield, FightMove.ShieldHit], theirs.Distinct());
    }

    [Fact]
    public void A_shield_that_stays_up_goes_up_only_one_time_and_then_down()
    {
        _arena.Puppet(63_000, 60_000, _arena.Them, Good.Sword);
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword, Good.Shield);
        List<FightMove> moves = [];
        for (var i = 0; i < 5; i++)
        {
            _arena.World.Remove<Doing>(me);
            _arena.Start(me, Act.Guard(new(65_000, 60_000), 6));
            moves.AddRange(Film(me, 6).Select(pose => pose!.Value.Move));
        }
        moves.AddRange(Film(me, 8).Select(pose => pose!.Value.Move));
        var changes = moves.Where((move, i) => i == 0 || moves[i - 1] != move);
        Assert.Equal([FightMove.RaiseShield, FightMove.HoldShield, FightMove.LowerShield, FightMove.Ready], changes);
    }

    [Fact]
    public void A_dodge_looks_at_the_enemy_and_the_name_says_the_side()
    {
        var foe = _arena.Puppet(63_000, 60_000, _arena.Them, Good.Sword);
        foreach (var (x, z, move) in ((int, int, FightMove)[])
            [(-5_000, 0, FightMove.DodgeBack), (5_000, 0, FightMove.DodgeFront), (0, 5_000, FightMove.DodgeRight), (0, -5_000, FightMove.DodgeLeft)])
        {
            var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
            Assert.Equal(Refusal.None, _arena.Start(me, Act.Dodge(new(60_000 + x, 60_000 + z))));
            _arena.World.Tick();
            Assert.Equal(move, Now(me)!.Value.Move);
            Assert.True(Now(me)!.Value.Face!.Value.X > 0);
            _arena.World.Destroy(me);
        }
        Assert.True(_arena.World.Has<Needs>(foe));
        _poses.Forget();
    }

    [Fact]
    public void A_wound_shakes_the_body_and_somebody_afraid_runs()
    {
        var me = _arena.Person(60_000, 60_000);
        var foe = _arena.Puppet(61_200, 60_000, _arena.Them, Good.Sword, practice: 20_000);
        Assert.Equal(Refusal.None, _arena.Start(me, Act.Wait(100)));
        _arena.Hit(foe, me, Attack.CutDown);
        Assert.True(_arena.World.Has<Flight>(me));
        Assert.Equal(FightMove.Run, _poses.Of(me, _arena.World.Now, Vector2.Zero, new(2, 0))!.Value.Move);
        var hurt = _arena.Puppet(66_000, 60_000);
        _arena.World.Set(hurt, new Wound(_arena.World.Now));
        _arena.World.Tick();
        Assert.Contains(FightMove.LightWound, Film(hurt, 3).Select(pose => pose?.Move ?? default));
    }

    [Theory]
    [InlineData(Deed.Sleep)]
    [InlineData(Deed.Eat)]
    [InlineData(Deed.Grind)]
    public void A_hurt_person_who_rests_or_works_does_not_stand_up_for_an_enemy_outside(Deed deed)
    {
        var me = _arena.Person(60_000, 60_000);
        _arena.Puppet(68_000, 60_000, _arena.Them, Good.Sword);
        _arena.World.Set(me, new Wound(-500));
        _arena.World.Set(me, new Doing(new Act(deed), 0, 100));
        Assert.Null(Now(me));
        _arena.World.Set(me, new Duty(DutyKind.Defend, 0, Arena.Point(30, 30), 0, 0, 0));
        Assert.Null(Now(me));
        _arena.World.Remove<Doing>(me);
        Assert.Equal(FightMove.Ready, Now(me)!.Value.Move);
    }

    [Theory]
    [InlineData(1_000, true, -0.2f)]
    [InlineData(1_300, true, 0f)]
    [InlineData(1_000, false, 0f)]
    public void Between_two_blows_the_sword_is_not_inside_the_shield_of_the_other_one(int apart, bool isUp, float lean)
    {
        var me = _arena.Puppet(60_000, 60_000, 0, Good.Sword);
        var foe = _arena.Puppet(60_000 + apart, 60_000, _arena.Them, Good.Sword, Good.Shield);
        if (isUp)
        {
            _arena.Start(foe, Act.Guard(_arena.World.Get<Position>(me), 30));
        }
        var pose = Now(me)!.Value;
        Assert.Equal(FightMove.Ready, pose.Move);
        Assert.Equal(lean, pose.Lean, 0.01f);
    }

    [Fact]
    public void Somebody_far_from_every_fight_has_no_movement_of_a_fight()
    {
        var me = _arena.Person(20_000, 20_000);
        _arena.World.Tick();
        Assert.Null(Now(me));
        _arena.Puppet(110_000, 110_000, _arena.Them, Good.Sword);
        _arena.Duty(me, DutyKind.Defend, 0, Arena.Point(10, 10));
        Assert.Null(Now(me));
    }

    [Theory]
    [InlineData(2f, 0f, FightMove.Run)]
    [InlineData(0.8f, 0f, FightMove.StepFront)]
    [InlineData(-2f, 0f, FightMove.StepBack)]
    [InlineData(0f, 2f, FightMove.StepRight)]
    [InlineData(0f, -2f, FightMove.StepLeft)]
    public void A_soldier_near_an_enemy_goes_to_the_side_with_the_eyes_on_the_enemy(float x, float z, FightMove move)
    {
        var me = _arena.Person(60_000, 60_000, 0, Good.Sword);
        _arena.World.Set(me, new Duty(DutyKind.Defend, 0, Arena.Point(30, 30), 0, 0, 0));
        _arena.Puppet(66_000, 60_000, _arena.Them, Good.Sword);
        Assert.Equal(move, _poses.Of(me, 1, new(60, 60), new(x, z))!.Value.Move);
        Assert.Equal(FightMove.Ready, _poses.Of(me, 1, new(60, 60), Vector2.Zero)!.Value.Move);
    }

    // A spear needs longer for a blow than a sword of wood, so the pause and the blow take 45 ticks and not 41.
    [Theory]
    [InlineData(Good.None)]
    [InlineData(Good.HardenedSpear)]
    public void Practice_shows_one_blow_after_another(Good weapon)
    {
        var me = _arena.Puppet(60_000, 60_000, 0, weapon);
        _arena.World.Set(me, new Doing(new Act(Deed.Train, 1), 0, 0));
        var moves = Enumerable.Range(0, 80).Select(i => _poses.Of(me, i, Vector2.Zero, Vector2.Zero)!.Value.Move).Distinct();
        Assert.Equal(5, moves.Count());
    }
}
