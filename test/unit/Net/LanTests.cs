using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using Terra.Net.Find;
using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Net.Wire;
using Terra.Play.Time;
using Terra.Sim;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Net.Tests;

// These use the real network of this computer, and the real threads.
public sealed class LanTests
{
    // Real time. A good run needs a second or two, and a very busy computer much more.
    private static readonly TimeSpan Most = TimeSpan.FromMinutes(2);

    private static async Task<T> Soon<T>(Func<T?> get, [CallerArgumentExpression(nameof(get))] string what = "")
        where T : class
    {
        for (var start = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(start) < Most;)
        {
            if (get() is { } found)
            {
                return found;
            }
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
        throw new TimeoutException($"This did not come in {Most.TotalMinutes} real minutes: {what}");
    }

    [Fact]
    public async Task Two_games_find_each_other_and_play_over_TCP()
    {
        using var probe = Beacon.Udp();
        probe.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)probe.LocalEndPoint!).Port;
        probe.Dispose();
        var door = new TcpDoor(0, IPAddress.Loopback);
        using var host = new Host(door, "Livia", "1");
        host.Start();
        using var beacon = new Beacon(host, "1", door.Port, port, IPAddress.Loopback);
        using var clock = new GameClock(NewGame.Create(GameChoices.Land(12), []), GameRules.Systems(), turns: host);
        using var finder = new Finder(port, only: IPAddress.Loopback);
        var game = await Soon(() => finder.Look() is [var only] ? only : null);
        Assert.Equal(("Livia", "1", 1, false), (game.Name, game.Version, game.Players, game.IsFull));

        using var guest = new Guest(await TcpWire.Connect(game.Address, TestContext.Current.CancellationToken), "Marcus", "1");
        guest.Start();
        var city = await Soon(guest.TakeCity);
        using var other = new GameClock(SaveFile.Read(city, []), GameRules.Systems(), turns: guest);
        var hut = LockstepTests.FreePlace(other.Shown);
        other.Give(hut);
        await Soon(() =>
        {
            clock.Update(0.02);
            other.Update(0.02);
            return clock.Shown.All<Sim.Buildings.Site>().Count > 0 && other.Shown.All<Sim.Buildings.Site>().Count > 0 ? guest : null;
        });
        host.Dispose();
        await Soon(() => guest.Ended is null ? null : guest);
        Assert.Equal(Reason.Left, guest.Ended);
    }

    [Fact]
    public async Task The_last_words_arrive_before_the_connection_closes()
    {
        var door = new TcpDoor(0, IPAddress.Loopback);
        using var host = new Host(door, "Livia", "2");
        host.Start();
        using var guest = new Guest(await TcpWire.Connect($"127.0.0.1:{door.Port}", TestContext.Current.CancellationToken), "Marcus", "1");
        guest.Start();
        await Soon(() => guest.Ended is null ? null : guest);
        Assert.Equal((Reason.OtherVersion, "2"), (guest.Ended, guest.OtherVersion));
    }

    [Fact]
    public async Task Many_bytes_still_arrive_after_the_end()
    {
        using var door = new TcpDoor(0, IPAddress.Loopback);
        using var one = await TcpWire.Connect($"127.0.0.1:{door.Port}", TestContext.Current.CancellationToken);
        using var other = await Soon(door.Accept);
        var sent = 0;
        for (; one.Waiting == 0; sent += 1_000_000)
        {
            // The system takes some bytes. The rest waits in the wire.
            one.Send(new byte[1_000_000]);
        }
        one.Finish();
        var (count, bytes) = (0, new byte[100_000]);
        await Soon(() =>
        {
            while (other.Read(bytes) is > 0 and var more)
            {
                count += more;
            }
            return other.IsOpen ? null : other;
        });
        Assert.Equal(sent, count);
    }

    [Fact]
    public async Task A_wrong_address_gives_a_clear_error()
    {
        using var door = new TcpDoor(0, IPAddress.Loopback);
        var port = door.Port;
        door.Dispose();
        foreach (var address in (string[])[$"127.0.0.1:{port}", "", "a:b:c"])
        {
            await Assert.ThrowsAsync<IOException>(() => TcpWire.Connect(address, TestContext.Current.CancellationToken));
        }
        Assert.Equal(("192.168.1.5", TcpWire.Port), TcpWire.Split(" 192.168.1.5 "));
    }

    [Fact]
    public void A_second_host_on_one_computer_takes_the_next_port()
    {
        using var any = new TcpDoor(0, IPAddress.Loopback);
        using var next = new TcpDoor(any.Port, IPAddress.Loopback);
        Assert.InRange(next.Port, any.Port + 1, any.Port + 9);
    }

    [Fact]
    public void A_search_ignores_strange_answers()
    {
        var good = FindFormat.Answer(7, "Livia", "1.0", 2, 47610);
        Assert.Equal(new(7, "Livia", "1.0", 2, "10.0.0.2:47610"), FindFormat.Read(good, IPAddress.Parse("10.0.0.2")));
        Assert.Null(FindFormat.Read(good[..^4], IPAddress.Loopback));
        Assert.Null(FindFormat.Read([1, 2, 3], IPAddress.Loopback));
        Assert.All(Finder.OwnAddresses(), address => Assert.Equal(AddressFamily.InterNetwork, IPAddress.Parse(address).AddressFamily));
    }
}
