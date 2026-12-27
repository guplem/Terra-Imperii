using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// An attack without a war is not the start of a war. It has a price, and the player can pay it.
public sealed class IncidentTests
{
    private readonly SmallTown _town;
    private readonly int _city;
    private readonly Entity _me;

    public IncidentTests()
    {
        (_town, _city, _, _) = Neighbors.Two([(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)], [(Good.Bread, 60)]);
        _town.Meet(_city);
        _me = _town.Puppet(80, 62);
        World.Set(_me, Needs.Fresh with { Food = 1_000, Water = 1_000 });
    }

    private World World => _town.World;

    private Entity Victim => World.All<Needs>().Last(item => item.Entity != _me && Ownership.Of(World, item.Entity) == _city).Entity;

    private Refusal Strike(Entity victim)
    {
        var at = World.Get<Position>(victim);
        World.Remove<Doing>(_me);
        World.Remove<Fighter>(_me);
        World.Set(_me, new Position(at.X - 900, at.Z));
        // Only the order to attack begins a fight in peace, and it ends when the other one runs away.
        World.Remove<Flight>(victim);
        World.Set(_me, new Duty(DutyKind.Attack, victim.Id, new([]), 0, World.Now, 0));
        var refusal = ActionRules.Start(World, _me, Act.Strike(Attack.CutLeft, at, victim));
        for (var i = 0; i < 6; i++)
        {
            World.Set(victim, at);
            World.Tick();
        }
        World.Remove<Duty>(_me);
        return refusal;
    }

    [Fact]
    public void A_messenger_complains_and_an_apology_or_a_payment_ends_it()
    {
        var victim = Victim;
        Assert.Equal(Refusal.None, Strike(victim));
        var wrong = Assert.Single(Grievances.Of(World, _city, 0)).Grievance;
        Assert.Equal(GrievanceCause.Violence, wrong.Cause);
        Assert.True(_town.Feels(_city).Points(RelationCause.Attacked) < 0);
        Assert.Equal(Stance.Open, _town.Feels(_city).Stance);
        Assert.False(Wars.IsOn(World, 0, _city));
        Assert.True(World.Has<Flight>(victim));

        _town.Answer(Purpose.ComplainOfViolence, Choice.Pay);
        Assert.DoesNotContain(Grievances.Of(World, _city, 0), item => Grievances.IsOpen(World, item.Grievance));
    }

    [Fact]
    public void The_second_attack_closes_the_doors_and_presents_open_them_again()
    {
        // Many blows in one minute are one attack, also from a friend.
        var victim = Victim;
        Strike(victim);
        // The people of the city come to help. Far away, nobody hurts the attacker.
        World.Set(_me, SmallTown.At(20, 20));
        _town.Run(450);
        World.Set(victim, World.Get<Needs>(victim) with { Health = 1_000 });
        Strike(victim);
        Assert.Equal(Stance.Open, _town.Feels(_city).Stance);
        Assert.InRange(Assert.Single(Grievances.Of(World, _city, 0)).Grievance.Points, 10, 12);
        World.Set(_me, SmallTown.At(20, 20));
        _town.Run(Aggressor.Lasts + 1);
        Assert.False(World.Has<Aggressor>(_me));

        // An old anger is small, but nobody paid.
        var (wrong, before) = Grievances.Of(World, _city, 0)[0];
        World.Set(wrong, before with { Points = 5 });
        World.Set(victim, World.Get<Needs>(victim) with { Health = 1_000 });
        Strike(victim);
        Assert.Equal(Stance.Closed, _town.Feels(_city).Stance);
        Assert.True(Amends.GiftsLeft(World, _city, 0) > 0);
    }

    [Fact]
    public void A_death_closes_the_doors_at_once()
    {
        var victim = Victim;
        World.Set(victim, World.Get<Needs>(victim) with { Health = 5 });
        Strike(victim);
        Assert.False(World.Has<Citizen>(victim));
        Assert.Equal(Stance.Closed, _town.Feels(_city).Stance);
        Assert.True(_town.Feels(_city).Points(RelationCause.Killed) < 0);
    }

    [Fact]
    public void In_a_war_and_against_an_attacker_nobody_blames_a_blow()
    {
        Wars.Begin(World, 0, _city);
        Strike(Victim);
        Assert.Empty(Grievances.Of(World, _city, 0));
        Assert.Equal(0, _town.Feels(_city).Points(RelationCause.Attacked));
        Wars.End(World, _city, 0);
        Assert.False(Wars.IsOn(World, 0, _city));

        var victim = Victim;
        World.Set(victim, new Aggressor(0, World.Now));
        Strike(victim);
        Assert.Empty(Grievances.Of(World, _city, 0));
        World.Set(victim, new Aggressor(0, World.Now - Aggressor.Lasts - 1));
        Strike(victim);
        Assert.Single(Grievances.Of(World, _city, 0));
    }

    [Fact]
    public void A_new_attack_after_the_payment_begins_again_with_a_messenger()
    {
        Strike(Victim);
        var (entity, wrong) = Assert.Single(Grievances.Of(World, _city, 0));
        World.Set(entity, wrong with { Points = 9, Talks = Talks.Settled });
        World.Remove<Aggressor>(_me);
        Strike(Victim);
        Assert.Equal((Stance.Open, 12), (_town.Feels(_city).Stance, Assert.Single(Grievances.Of(World, _city, 0)).Grievance.Points));
    }

    [Fact]
    public void The_attack_goes_on_when_the_first_attacker_is_dead()
    {
        Strike(Victim);
        World.Remove<Aggressor>(_me);
        Strike(Victim);
        Assert.Equal(Stance.Open, _town.Feels(_city).Stance);
    }

    [Fact]
    public void In_a_war_soldiers_spare_a_messenger()
    {
        Wars.Begin(World, 0, _city);
        var victim = Victim;
        Assert.True(Targets.IsEnemy(World, 0, victim));
        World.Set(victim, new Journey(0, Purpose.OfferPeace, 0, Stage.Go, World.Now, Load.None, Load.None));
        Assert.False(Targets.IsEnemy(World, 0, victim));
    }

    [Fact]
    public void A_group_makes_one_attack_and_not_one_for_each_person()
    {
        World.Set(_town.Puppet(82, 64), new Aggressor(_city, World.Now));
        Strike(Victim);
        Assert.Empty(Grievances.Of(World, _city, 0));
    }

    [Fact]
    public void Soldiers_of_a_city_can_defend_it_from_the_attacker()
    {
        var soldier = Victim;
        OrderSystem.Give(World, new StartDuty(soldier.Id, DutyKind.Defend, 0, new([Cell.Of(World.Get<Position>(soldier))])), city: _city);
        World.Tick();
        World.Set(_me, World.Get<Position>(soldier) with { Z = World.Get<Position>(soldier).Z - 4_000 });
        _town.Run(100);
        Assert.Equal(1_000, World.Get<Needs>(_me).Health);
        World.Set(_me, new Aggressor(_city, World.Now));
        _town.Run(200);
        Assert.True(World.Get<Needs>(_me).Health < 1_000);
    }
}
