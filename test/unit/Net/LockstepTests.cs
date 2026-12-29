using Terra.Net.Sharing;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Net.Tests;

[Collection("Lockstep")]
public sealed class LockstepTests
{
    // The orders of a busy player. Many of them are wrong, as from a person who tries things.
    private static Order Any(World world, Random random)
    {
        var start = Cell.Of(world.All<Land>()[0].Component.Start);
        var people = world.All<Citizen>();
        var person = people[random.Next(people.Count)].Entity.Id;
        var buildings = world.All<Building>();
        var building = buildings[random.Next(buildings.Count)].Entity.Id;
        int Near(int middle) => middle + random.Next(-22, 23);
        return random.Next(12) switch
        {
            0 or 1 => new PlaceBuilding((BuildingType)random.Next(12), Near(start.C), Near(start.R), random.Next(4)),
            2 => new PlaceRoad(new(Enumerable.Range(0, random.Next(1, 12)).Select(i => new Cell(start.C + i, start.R + 9)))),
            3 => new AssignJob(person, building),
            4 => new FixJob(person, random.Next(2) == 0),
            5 when random.Next(6) == 0 => new Demolish(building),
            6 => new Send(person, new(ErrandKind.Chop, world.All<Tree>()[random.Next(40)].Entity.Id)),
            7 => new TakeControl(person),
            8 => new ReleaseControl(person),
            9 => new Perform(person, Act.StrideTo(new(Near(start.C) * 2_000, Near(start.R) * 2_000))),
            10 when CanalRoute.Between(world, start, new(Near(start.C), Near(start.R))) is { } canal => new PlaceCanal(canal),
            _ => new Perform(person, Act.WalkTo(new Position(Near(start.C) * 2_000, Near(start.R) * 2_000))),
        };
    }

    [Fact]
    public void Ten_minutes_with_late_slow_and_cut_connections_give_equal_worlds()
    {
        var random = new Random(7);
        using var table = new Table();
        var first = table.Sit();
        var second = table.Sit("Gaius");
        double Slow() => random.Next(40) == 0 ? 1.8 : random.NextDouble() * 0.25;
        (table.Wires.Guest.Delay, table.Wires.Host.Delay) = (Slow, Slow);
        Computer? third = null;
        while (table.HostComputer.World.Now < 6_000)
        {
            table.Move();
            foreach (var computer in table.Guests.Append(table.HostComputer).Where(computer => computer.Clock is not null && random.Next(8) == 0))
            {
                computer.Clock!.Give(Any(computer.World, random));
            }
            if (table.HostComputer.World.Now > 2_500 && third is null)
            {
                // One cable breaks in the middle of the work, and that player comes back.
                table.Guests.Remove(first);
                first.Dispose();
                third = table.Sit();
            }
            first.IsStuck = random.Next(100) == 0;
        }
        Assert.InRange(Table.CountEqual(table.HostComputer, first), 45, 60);
        Assert.InRange(Table.CountEqual(table.HostComputer, second), 105, 130);
        Assert.InRange(Table.CountEqual(table.HostComputer, third!), 60, 75);
        Assert.True(table.HostComputer.World.All<Building>().Count > 12);
        Assert.All(table.Guests, guest => Assert.Null(((Guest)guest.Party).TakeDifference()));
    }

    // A guest who comes late gets the grids with the city, and then makes them alone.
    [Fact]
    public void Each_computer_has_the_same_view_of_each_city()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Rome], Vision = new(IsMapKnown: false, HasFog: true) }, []);
        using var table = new Table(world);
        table.Run(5);
        var guest = table.Sit();
        var person = guest.World.All<Citizen>()[0].Entity.Id;
        var start = guest.World.All<Land>()[0].Component.Start;
        guest.Clock!.Give(new Perform(person, Act.WalkTo(new Position(start.X + 60_000, start.Z))));
        var before = $"{guest.World.All<SightMap>()[0]}";
        table.Run(60);
        Assert.NotEqual(before, $"{guest.World.All<SightMap>()[0]}");
        // People on the way to the other city keep a story of their own.
        Assert.Equal(2, guest.World.All<SightMap>().Count(item => !guest.World.Has<Citizen>(item.Entity)));
        Assert.True(Table.CountEqual(table.HostComputer, guest) > 5);
    }

    [Fact]
    public void A_building_of_one_player_appears_for_the_other_after_a_moment()
    {
        using var table = new Table();
        var guest = table.Sit();
        var site = FreePlace(guest.World);
        guest.Clock!.Give(site);
        Assert.Equal([site], guest.Clock.Waiting);
        var sent = table.Time.Seconds;
        bool Has(World world) => world.All<Building>().Any(item => item.Component.Type == site.Type && item.Component.Column == site.Column && item.Component.Row == site.Row);
        table.Until(() => Has(table.HostComputer.World) && Has(guest.World));
        Assert.InRange(table.Time.Seconds - sent, 0.1, 1);
        Assert.Empty(guest.Clock.Waiting);
        Assert.True(guest.Party.IsOwn(site));
        Assert.False(table.Host.IsOwn(site));
    }

    [Fact]
    public void Everybody_waits_for_a_late_player_and_reads_the_name()
    {
        using var table = new Table();
        var slow = table.Sit("Marcus");
        var other = table.Sit("Gaius");
        slow.IsStuck = true;
        table.Run(4);
        var stopped = table.HostComputer.World.Now;
        table.Run(3);
        Assert.InRange(table.HostComputer.World.Now, stopped, stopped + 1);
        Assert.Equal(["Marcus"], table.Host.WaitingFor);
        Assert.Equal(["Marcus"], other.Party.WaitingFor);
        slow.IsStuck = false;
        table.Run(3);
        Assert.Empty(table.Host.WaitingFor);
        Assert.Empty(other.Party.WaitingFor);
        Assert.True(table.HostComputer.World.Now > stopped + 20);
    }

    [Fact]
    public void A_computer_that_never_goes_on_leaves_and_the_others_play()
    {
        using var table = new Table();
        table.Sit("Marcus").IsStuck = true;
        var other = table.Sit("Gaius");
        table.Run(Peer.SecondsStill + 5);
        Assert.Equal(["Livia", "Gaius"], table.Host.Players.Select(player => player.Name));
        Assert.Equal(Net.Messages.Reason.TooSlow, table.Guests[0].Party.Ended);
        Assert.Null(other.Party.Ended);
        var before = other.World.Now;
        table.Run(3);
        Assert.True(other.World.Now > before + 20);
    }

    [Fact]
    public void A_computer_that_almost_stands_still_cannot_hold_the_city()
    {
        using var table = new Table();
        var guest = table.Sit();
        guest.IsStuck = true;
        for (var i = 0; i < 12 && guest.Party.Ended is null; i++)
        {
            table.Run(15);
            guest.IsStuck = false;
            table.Move();
            table.Move();
            guest.IsStuck = true;
        }
        Assert.Equal(Net.Messages.Reason.TooSlow, guest.Party.Ended);
    }

    [Fact]
    public void A_different_world_comes_back_from_the_host_with_both_states_as_a_proof()
    {
        using var table = new Table();
        var guest = table.Sit();
        var party = (Guest)guest.Party;
        guest.Break = world => world.Set(world.Create(), new Position(1, 1));
        Difference? proof = null;
        table.Until(() => (proof ??= party.TakeDifference()) is not null);
        Assert.NotEqual(proof!.Mine, proof.Host);
        Assert.All((byte[][])[proof.Mine, proof.Host], file => Assert.Equal(proof.Tick, Sim.Saves.SaveFile.Read(file, []).Now));
        table.Run(5);
        Assert.Null(party.Ended);
        Assert.Null(party.TakeDifference());
        guest.Hashes.Clear();
        table.Run(20);
        Assert.InRange(Table.CountEqual(table.HostComputer, guest), 3, 5);
    }

    [Fact]
    public void A_repair_forgets_orders_and_gives_the_led_body_back()
    {
        using var table = new Table();
        var guest = table.Sit();
        var (person, _) = guest.World.All<Citizen>().First(item => Body.IsAdult(item.Component, guest.World.Now));
        table.Until(() => guest.World.Now % 10 == 1);
        guest.Break = world => world.Set(world.Create(), new Position(1, 1));

        // The copy for the repair can be from a tick before this order.
        guest.Clock!.Give(new TakeControl(person.Id));
        table.Until(() => guest.World.Now % 10 == 0);

        // The new city is here, but the screen did not open it yet.
        guest.IsStuck = true;
        table.Until(() => ((Guest)guest.Party).IsRepairing);

        // The city is on its way, so nobody can do this order. The screen must not promise it.
        guest.Clock!.Give(FreePlace(guest.World));
        Assert.Empty(guest.Clock.Waiting);
        guest.IsStuck = false;
        table.Until(() => !((Guest)guest.Party).IsRepairing);
        table.Run(2);
        Assert.False(table.HostComputer.World.Has<Controlled>(person));
        Assert.False(guest.World.Has<Controlled>(person));
        Assert.Null(table.Host.LedBy(person.Id));
    }

    [Fact]
    public void Nobody_stops_the_time_or_makes_it_fast()
    {
        using var table = new Table();
        var clock = table.HostComputer.Clock!;
        (clock.IsPaused, clock.Speed) = (true, 4);
        Assert.True(clock.IsShared);
        Assert.Equal((false, 1), (clock.IsPaused, clock.Speed));
        table.Run(5);
        Assert.InRange(clock.Shown.Now, 40, 51);
    }

    // The number of the pull request: what one minute of direct control costs.
    [Fact]
    public void A_minute_of_direct_control_needs_few_bytes()
    {
        using var table = new Table();
        var guest = table.Sit();
        var (person, _) = guest.World.All<Citizen>().First(item => Body.IsAdult(item.Component, guest.World.Now));
        guest.Clock!.Give(new TakeControl(person.Id));
        var (up, down) = (table.Wires.Guest.Sent, table.Wires.Host.Sent);
        for (var i = 0; i < 600; i++)
        {
            guest.Clock.Give(new Perform(person.Id, Act.StrideTo(new(410_000 + (i * 90), 400_000 - (i * 70)))));
            table.Run(0.1);
        }
        (up, down) = (table.Wires.Guest.Sent - up, table.Wires.Host.Sent - down);
        TestContext.Current.TestOutputHelper?.WriteLine($"One minute: {up} bytes from the guest, {down} bytes to it.");
        Assert.InRange(up, 1_000, 40_000);
        Assert.InRange(down, 1_000, 40_000);
    }

    internal static PlaceBuilding FreePlace(World world)
    {
        var start = Cell.Of(world.All<Land>()[0].Component.Start);
        return (from r in Enumerable.Range(-20, 40)
                from c in Enumerable.Range(-20, 40)
                let hut = new PlaceBuilding(BuildingType.Hut, start.C + c, start.R + r, 0)
                where Placement.Check(world, new(hut.Type, hut.Column, hut.Row, hut.Turn), Ownership.FirstCity) == Refusal.None
                select hut).First();
    }
}
