using System.Globalization;
using System.Runtime.CompilerServices;
using Terra.Net.Sharing;
using Terra.Net.Wire;
using Terra.Play.Time;
using Terra.Sim;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Net.Tests;

/// <summary>The time of a test. It moves only when the test says so.</summary>
internal sealed class HandTime : TimeProvider
{
    public double Seconds { get; set; }

    public override long TimestampFrequency => 1_000_000;

    public override long GetTimestamp() => (long)(Seconds * TimestampFrequency);
}

/// <summary>
/// The work beside the rules, such as a save. It runs on other threads, as in the game. Its result comes at a fixed second
/// of the test, so the test is the same on a fast and on a busy computer.
/// </summary>
internal sealed class SideWork(HandTime time)
{
    /// <summary>The work takes so long in the time of the test.</summary>
    public const double Seconds = 0.2;

    // Real time. Only work that hangs needs this long, also on a very busy computer.
    private static readonly TimeSpan Most = TimeSpan.FromMinutes(3);
    private readonly Queue<(double At, Task<Action> Work)> _all = [];

    /// <summary>Makes each work slow in real time, as a busy computer does.</summary>
    public int MillisecondsMore { get; set; }

    public void Start(Func<Action> work)
    {
        var more = MillisecondsMore;
        _all.Enqueue((time.Seconds + Seconds, Task.Run(() =>
        {
            Thread.Sleep(more);
            return work();
        })));
    }

    /// <summary>Waits for the work that must be ready now, and takes its result.</summary>
    public void Finish()
    {
        while (_all.TryPeek(out var next) && next.At <= time.Seconds)
        {
            _all.Dequeue();
            Assert.True(next.Work.Wait(Most), $"The work beside the rules, such as a save, hangs. It did not end in {Most.TotalMinutes} real minutes.");
            next.Work.Result();
        }
    }
}

/// <summary>One computer: its party, its clock and its world. It writes down the hash of its world.</summary>
internal sealed class Computer(Party party) : ITurns, IDisposable
{
    public const int TicksBetweenLooks = 50;

    public Party Party => party;

    public GameClock? Clock { get; private set; }

    /// <summary>What the host tells about its city.</summary>
    public SaveHeader? Header { get; private set; }

    public Dictionary<long, ulong> Hashes { get; } = [];

    /// <summary>A computer that hangs for a moment.</summary>
    public bool IsStuck { get; set; }

    /// <summary>Changes the world behind the back of the rules.</summary>
    public Action<World>? Break { get; set; }

    public World World => Clock!.Shown;

    public void Open(World world)
    {
        Clock?.Dispose();
        Clock = new GameClock(world, GameRules.Systems(), false, turns: this);
    }

    public void Step(double seconds)
    {
        if (IsStuck)
        {
            return;
        }
        if (party is Guest guest && guest.TakeCity() is { } city)
        {
            using var file = new MemoryStream(city);
            Header = SaveFile.ReadHeader(file).Header;
            Open(SaveFile.Read(city, []));
        }
        Clock?.Update(seconds);
        Assert.Null(Clock?.Failure);
    }

    public void Begin(World rules) => party.Begin(rules);

    public void Give(Order order) => party.Give(order);

    public IReadOnlyList<Order> OnTheWay(long shown) => party.OnTheWay(shown);

    public IReadOnlyList<Order>? Take(World rules) => party.Take(rules);

    public void Ran(World rules)
    {
        Break?.Invoke(rules);
        Break = null;
        if (rules.Now % TicksBetweenLooks == 0)
        {
            Hashes[rules.Now] = rules.StateHash();
        }
        party.Ran(rules);
    }

    public bool IsBehind(World rules) => party.IsBehind(rules);

    public void Dispose()
    {
        Clock?.Dispose();
        Clock = null;
        party.Dispose();
    }
}

/// <summary>A host with its guests, in one thread.</summary>
internal sealed class Table : IDisposable
{
    public const string Version = "1.2.3";
    public const long City = 81_726_354;
    public const string Imperium = "Imperium Aurelium";
    private const double Step = 0.05;

    public Table(World? world = null)
    {
        Work = new(Time);
        Door = new(() => Time.Seconds);
        Host = new Host(Door, "Livia", Version, Time, City, Imperium) { Beside = Work.Start };
        HostComputer = new(Host);
        HostComputer.Open(world ?? NewGame.Create(GameChoices.Land(12), []));
    }

    public HandTime Time { get; } = new();

    public SideWork Work { get; }

    public MemoryDoor Door { get; }

    public Host Host { get; }

    public Computer HostComputer { get; }

    public List<Computer> Guests { get; } = [];

    /// <summary>The wires of the last guest: its own end, and the end of the host.</summary>
    public (MemoryWire Guest, MemoryWire Host) Wires { get; private set; }

    public Guest Join(string name = "Marcus", string version = Version)
    {
        var wire = Door.Knock();
        Wires = (wire, Door.Inside!);
        var guest = new Guest(wire, name, version, Time) { Beside = Work.Start };
        Guests.Add(new(guest));
        return guest;
    }

    /// <summary>Joins, and waits until the city runs.</summary>
    public Computer Sit(string name = "Marcus")
    {
        Join(name);
        var guest = Guests[^1];
        Until(() => guest.Clock is not null && guest.Clock.Shown.Now > 0 && HostComputer.World.Now - guest.World.Now < 6);
        return guest;
    }

    public void Move()
    {
        Time.Seconds += Step;
        Work.Finish();
        Host.Pump();
        HostComputer.Step(Step);
        foreach (var guest in Guests)
        {
            guest.Party.Pump();
            guest.Step(Step);
        }
    }

    public void Run(double seconds)
    {
        for (var end = Time.Seconds + seconds; Time.Seconds < end;)
        {
            Move();
        }
    }

    /// <summary>Moves until something is true. The limit counts the seconds of the test, never the real ones.</summary>
    public void Until(Func<bool> isTrue, double most = 60, [CallerArgumentExpression(nameof(isTrue))] string what = "")
    {
        for (var end = Time.Seconds + most; !isTrue();)
        {
            if (Time.Seconds >= end)
            {
                Assert.Fail($"This did not become true in {most} seconds of the test: {what}. {Tell()}");
            }
            Move();
        }
    }

    private string Tell() => string.Join(' ', Guests.Select(guest =>
            $"{guest.Party.Players.FirstOrDefault(player => player.Id == guest.Party.Me)?.Name ?? "A guest"} is at tick {guest.Clock?.Shown.Now.ToString(CultureInfo.InvariantCulture) ?? "none"}, and its end is {guest.Party.Ended?.ToString() ?? "none"}.")
        .Prepend($"The host is at tick {HostComputer.World.Now}."));

    public void Dispose()
    {
        foreach (var guest in Guests)
        {
            guest.Dispose();
        }
        HostComputer.Dispose();
    }

    /// <summary>Both computers looked at the same ticks and saw the same worlds.</summary>
    public static int CountEqual(Computer one, Computer other)
    {
        var both = one.Hashes.Keys.Intersect(other.Hashes.Keys).ToArray();
        Assert.All(both, tick => Assert.True(one.Hashes[tick] == other.Hashes[tick], $"The worlds are different at tick {tick}."));
        return both.Length;
    }
}
