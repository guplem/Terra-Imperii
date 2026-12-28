using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// The player can end a raid at any time. Then nobody goes on, and nobody pays two times.
public sealed class RaidPeaceTests : RaidTown
{
    // The player reads that nobody else gets hurt. So the own people must stop too, also in the middle of a blow.
    [Fact]
    public void Peace_stops_our_own_attack_and_there_is_no_new_wrong()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        var foe = Soldiers[0];
        // On an open field, so that no house stops the stones.
        var at = SmallTown.At(50, 80);
        World.Set(foe, at);
        World.Remove<Duty>(foe);
        // It stands there and does not run, so everybody can strike.
        World.Set(foe, new Controlled());
        Entity[] mine = [.. Enumerable.Range(0, 3).Select(i => Fighter(at with { X = at.X - 1_200, Z = at.Z + (i * 600) - 600 }, Good.Sword)), Fighter(at with { X = at.X - 9_000 }, Good.Sling)];
        foreach (var person in mine)
        {
            _town.Order(new StartDuty(person.Id, DutyKind.Attack, foe.Id, new([])));
        }
        _town.Until(() => World.All<Shot>().Count > 0, 600);
        _town.Order(new GiveIn(_city));
        _town.Run(1);
        Assert.Empty(World.All<Shot>());
        Assert.False(Wars.IsOn(World, 0, _city));
        var health = World.Get<Needs>(foe).Health;
        _town.Run(1_500);
        Assert.DoesNotContain(World.All<Grievance>(), item => item.Component.Cause == GrievanceCause.Violence);
        Assert.True(World.Get<Needs>(foe).Health >= health - 20);
        Assert.All(mine, person => Assert.Equal(DutyKind.Defend, World.Get<Duty>(person).Kind));

    }

    [Fact]
    public void Peace_stops_a_soldier_on_the_way_to_the_enemy()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        var foe = Target(SmallTown.At(70, 80));
        var me = Fighter(SmallTown.At(25, 80), Good.Sword);
        _town.Order(new StartDuty(me.Id, DutyKind.Attack, foe.Id, new([])));
        _town.Run(30);
        var start = World.Get<Position>(me);
        _town.Order(new GiveIn(_city));
        _town.Run(200);
        Assert.InRange(Aim.Apart(start, World.Get<Position>(me)), 0, 8_000);
    }

    [Fact]
    public void To_pay_while_the_soldiers_gather_also_stops_our_attack()
    {
        Refuse();
        _town.Until(() => Raid?.Stage == RaidStage.Gather, 4 * Day);
        var foe = Target(SmallTown.At(50, 80));
        var me = Fighter(SmallTown.At(40, 80), Good.Sword);
        _town.Order(new StartDuty(me.Id, DutyKind.Attack, foe.Id, new([])));
        _town.Run(5);
        _town.Order(new GiveIn(_city));
        _town.Run(400);
        Assert.Equal(DutyKind.Defend, World.Get<Duty>(me).Kind);
        Assert.DoesNotContain(World.All<Grievance>(), item => item.Component.Cause == GrievanceCause.Violence);
    }

    // The people of the neighbor remember who struck them. After the payment, that must not call them to arms.
    [Theory]
    [InlineData(200)]
    [InlineData(300)]
    public void After_the_payment_nobody_goes_on_with_a_fight_that_began(int gathered)
    {
        Refuse();
        _town.Until(() => Raid?.Stage == RaidStage.Gather, 4 * Day);
        _town.Run(gathered);
        var foe = Soldiers[0];
        var at = World.Get<Position>(foe);
        Entity[] mine = [.. Enumerable.Range(0, 3).Select(i => Fighter(at with { X = at.X - 3_000, Z = at.Z + (i * 900) }, Good.Sword))];
        foreach (var person in mine)
        {
            _town.Order(new StartDuty(person.Id, DutyKind.Attack, foe.Id, new([])));
        }
        _town.Until(() => mine.Any(World.Has<Aggressor>), 300);
        _town.Order(new GiveIn(_city));
        _town.Run(1);
        var health = mine.Select(person => World.Get<Needs>(person).Health).ToArray();
        _town.Run(700);
        Assert.Empty(World.All<Militia>());
        Assert.Equal(health, mine.Select(person => Math.Min(health[Array.IndexOf(mine, person)], World.Get<Needs>(person).Health)));
    }

    // The work at the post is over, and a night on the ground heals nobody.
    [Fact]
    public void After_the_peace_a_badly_hurt_soldier_goes_to_bed_and_comes_back()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        var home = _town.Building(BuildingType.Hut, 30, 70);
        var me = Fighter(SmallTown.At(35, 80), Good.Sword);
        World.Set(me, new Resident(home.Id));
        _town.Order(new StartDuty(me.Id, DutyKind.Defend, 0, new([new(35, 80)])));
        _town.Run(1);
        World.Set(me, World.Get<Needs>(me) with { Health = 450, Food = 1_000, Water = 1_000 });
        World.Set(me, new Wound(World.Now));
        _town.Run(100);
        Assert.False(Lies());
        _town.Order(new GiveIn(_city));
        _town.Until(Lies, 600);
        Assert.True(World.Has<Duty>(me));
        World.Set(me, World.Get<Needs>(me) with { Health = 900, Sleep = 1_000 });
        _town.Until(() => Reach.Near(World.Get<Position>(me), SmallTown.At(35, 80), 8_000) && !Lies(), 1_500);

        bool Lies() => World.TryGet<Errand>(me, out var errand) && errand.Kind == ErrandKind.Sleep;
    }

    // In a network game, a blow can arrive some ticks after the peace.
    [Fact]
    public void A_blow_by_hand_after_the_peace_hurts_nobody()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        var at = SmallTown.At(50, 80);
        var foe = Target(at);
        var me = Fighter(at with { X = at.X - 1_000 }, Good.Sword);
        World.Set(me, new Controlled());
        _town.Order(new GiveIn(_city));
        _town.Run(1);
        var health = World.Get<Needs>(foe).Health;
        World.Set(foe, new Controlled());
        World.Set(foe, at);
        _town.Order(new Perform(me.Id, Act.Strike(Attack.CutRight, at, foe)));
        for (var i = 0; i < 12; i++)
        {
            World.Set(foe, at);
            _town.Run(1);
        }
        Assert.Equal(health, World.Get<Needs>(foe).Health);
        Assert.DoesNotContain(World.All<Grievance>(), item => item.Component.Cause == GrievanceCause.Violence);
    }

    [Fact]
    public void Somebody_who_made_good_the_wrong_in_another_way_does_not_pay_again()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Talks = Talks.Settled, Points = 9 });
        _town.Order(new GiveIn(_city));
        _town.Run(1);
        Assert.DoesNotContain(World.All<Agreement>(), item => item.Component.Owed > 0);
        Assert.Null(Raid);
    }

    [Fact]
    public void A_wrong_that_is_solved_ends_the_march()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Talks = Talks.Settled, Points = 9 });
        _town.Run(40);
        Assert.False(Wars.IsOn(World, 0, _city));
    }

    // An army comes only behind closed doors. An old and small wrong has no price, so the present settles nothing.
    [Theory, Trait("Time", "Long")]
    [InlineData(RaidStage.Plan)]
    [InlineData(RaidStage.Gather)]
    [InlineData(RaidStage.March)]
    public void A_present_that_opens_the_doors_ends_the_raid(RaidStage stage)
    {
        Refuse();
        _town.Until(() => Raid?.Stage == stage, 4 * Day);
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Points = 9 });
        Amends.Give(World, _city, 0, new(Good.Bread, 12));
        Assert.Equal(Stance.Open, Relations.Of(World, _city, 0).Stance);
        _town.Run(40);
        Assert.Null(Raid);
        Assert.False(Wars.IsOn(World, 0, _city));
        Assert.Empty(Soldiers);
    }

    [Fact]
    public void To_pay_after_an_ultimatum_ends_everything()
    {
        Close();
        Ground();
        _town.Answer(Purpose.ThreatenForHarm, Choice.Pay);
        Assert.Null(Raid);
        Assert.Equal(Talks.Settled, World.Get<Grievance>(_wrong).Talks);
    }

    [Fact]
    public void To_give_in_ends_the_war_at_once_and_the_city_pays()
    {
        Refuse();
        _town.Until(() => Wars.IsOn(World, 0, _city), 4 * Day);
        _town.Order(new GiveIn(_city));
        _town.Run(2);
        Assert.Null(Raid);
        Assert.False(Wars.IsOn(World, 0, _city));
        Assert.Empty(Soldiers);
        Assert.Equal(Talks.Settled, World.Get<Grievance>(_wrong).Talks);
        Assert.Contains(World.All<Agreement>(), item => item.Component.Owed > 0 && item.Component.Reason == _wrong.Id);
        _town.Order(new GiveIn(_city));
        _town.Run(2);
        Assert.Contains(World.All<RefusedOrder>(), item => item.Component.Order is GiveIn);
    }

    [Fact]
    public void To_give_in_takes_a_building_away_when_it_is_the_wrong()
    {
        var hut = _town.Building(BuildingType.Hut, 78, 60);
        World.Set(_wrong, World.Get<Grievance>(_wrong) with { Cause = GrievanceCause.Building, Place = hut.Id, At = World.Get<Building>(hut).Middle });
        Close();
        Ground();
        _town.Answer(Purpose.Threaten, Choice.Refuse);
        _town.Until(() => Raid?.Stage == RaidStage.Gather, 4 * Day);
        _town.Order(new GiveIn(_city));
        _town.Run(2);
        Assert.Null(Raid);
        Assert.True(World.Has<Demolition>(hut));
        Assert.Equal(Talks.Promised, World.Get<Grievance>(_wrong).Talks);
    }
}
