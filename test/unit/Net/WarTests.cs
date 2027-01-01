using System.Numerics;
using Terra.Net.Sharing;
using Terra.Play.Direct;
using Terra.Play.Fights;
using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Net.Tests;

// A raid of the neighbor in a city with two players: one gives orders, and the other one fights in a body.
// It takes a whole thread for some seconds. The other tests need theirs to send a city, so it waits for its turn.
[Collection("Lockstep")]
public sealed class WarTests
{
    [Fact]
    public void A_fight_is_equal_on_all_computers()
    {
        using var table = new Table(Raided());
        var guest = table.Sit();
        var random = new Random(3);
        double Slow() => random.NextDouble() * 0.3;
        (table.Wires.Guest.Delay, table.Wires.Host.Delay) = (Slow, Slow);
        var host = table.HostComputer;
        var ours = Ownership.All<Citizen>(host.World, Ownership.FirstCity).Where(item => Body.IsAdult(item.Component, 0)).Select(item => item.Entity).ToArray();
        foreach (var soldier in ours[1..5])
        {
            host.Clock!.Give(new StartDuty(soldier.Id, DutyKind.Defend, 0, new([Cell.Of(host.World.Get<Position>(ours[0]))])));
        }
        guest.Clock!.Give(new TakeControl(ours[0].Id));
        var (hits, moves) = (0, 0);
        while (host.World.Now < 3_600)
        {
            table.Move();
            if (host.World.All<Shot>().Count + host.World.All<Fighter>().Count > 0)
            {
                hits++;
            }
            if (++moves % 6 == 0 && guest.World.Has<Citizen>(ours[0]))
            {
                Fight(guest, ours[0]);
            }
            if (host.World.Now > 1_600 && random.Next(150) == 0 && host.World.All<Duty>().FirstOrDefault(item => Foes.IsFoe(host.World, item.Entity.Id)).Entity is { Id: > 0 } foe)
            {
                var soldier = ours[random.Next(1, 5)];
                host.Clock!.Give(new StartDuty(soldier.Id, DutyKind.Attack, foe.Id, new([])));
            }
        }
        Assert.True(hits > 100);
        Assert.Contains(host.World.All<Skills>(), item => item.Component.Practice(Skill.Fighting) > 0);
        Assert.NotEmpty(host.World.All<Wound>());
        Assert.InRange(Table.CountEqual(host, guest), 60, 75);
        Assert.Null(((Guest)guest.Party).TakeDifference());
    }

    // The body goes to the nearest enemy, strikes and holds the shield, as a player does.
    private static void Fight(Computer computer, Entity me)
    {
        var world = computer.World;
        var place = world.Get<Position>(me);
        var at = new Vector2(place.X, place.Z) / 1000;
        var hand = new FightHand(world, me.Id);
        if (hand.IsBusy || Foes.Nearest(world, me, at, 200) is not { } foe)
        {
            return;
        }
        var there = world.Get<Position>(foe);
        var way = (new Vector2(there.X, there.Z) / 1000) - at;
        var act = way.Length() > 2 ? Act.WalkTo(there)
            : world.Now % 3 == 0 ? hand.Guard(at, Vector2.Normalize(way))
            : hand.Strike(at, Vector2.Normalize(way)).Blow?.Act;
        if (act is not null)
        {
            computer.Clock!.Give(new Perform(me.Id, act));
        }
    }

    // Everybody has a spear and a shield. The soldiers of the neighbor gather at once.
    // Rome begins with too few adults for a fight.
    private static World Raided()
    {
        var world = NewGame.Create(new() { Number = 12, People = Civilization.Egypt, Neighbors = [Civilization.Egypt] }, []);
        var them = world.All<City>()[0].Entity.Id;
        foreach (var (person, _) in world.All<Citizen>())
        {
            world.Set(person, new Hands(Good.Spear, 1, Good.Shield));
        }
        var wrong = world.Create();
        world.Set(wrong, new Grievance(them, Ownership.FirstCity, GrievanceCause.Violence, Zone.Center, 0, Ownership.Middle(world, them), 60, Talks.Refused, 0));
        world.Set(world.Create(), new Relation(them, Ownership.FirstCity, RelationReasons.None, Stance.Closed));
        world.Set(world.Create(), new Raid(them, Ownership.FirstCity, wrong.Id, RaidStage.Plan, 0));
        return world;
    }
}
