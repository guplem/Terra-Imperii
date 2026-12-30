using Terra.Net.Messages;
using Terra.Net.Wire;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Net.Sharing;

/// <summary>
/// The computer with the city. It chooses the tick of each order and sends all orders of a tick to everybody. When a guest
/// leaves or breaks, only that guest is gone.
/// </summary>
public sealed class Host : Party
{
    /// <summary>The players of a city, with the host.</summary>
    public const int MostPlayers = MessageFormat.MostPlayers;

    /// <summary>The host waits when a guest is this many ticks behind.</summary>
    internal const int MostBehind = World.TicksPerSecond;

    private const int MostLines = 12;
    private const int MostNewLines = 4;
    private const int MostRepairs = 3;
    private const int NearEnough = 5;
    private const int MostWaitingHashes = 20;

    private readonly IDoor _door;
    private readonly long _city;
    private readonly string _imperium;
    private readonly List<Peer> _peers = [];
    private readonly OrderQueue _orders = new();
    private readonly TurnBook _turns = new();
    private readonly Snapshots _snapshots = new();
    private int[] _late = [];
    private int[] _toldLate = [];
    private long _next;
    private int _ids;
    private long _pumped;

    /// <param name="city">The number of the city in its saves. The guests need it for their saves.</param>
    /// <param name="imperium">The name that the player gave to the imperium.</param>
    public Host(IDoor door, string name, string version, TimeProvider? time = null, long city = 1, string imperium = "")
        : base(version, time)
    {
        (_door, _city, _imperium) = (door, city, imperium);
        Players = [new(0, PlayerNames.Clean(name))];
        _pumped = Time.GetTimestamp();
    }

    public override bool IsHost => true;

    /// <summary>The turns in the memory, for a test.</summary>
    internal int KeptTurns => _turns.Count;

    private protected override IReadOnlyList<int> Late => _late;

    public override void Begin(World rules)
    {
        lock (Gate)
        {
            _next = rules.Now;
            _turns.Begin(_next);
            for (var tick = _next; tick < _next + Delay; tick++)
            {
                _turns.Add(new(tick, []));
            }
        }
    }

    public override bool IsBehind(World rules) => false;

    public override void Ran(World rules)
    {
        Snapshot snapshot;
        lock (Gate)
        {
            if (rules.Now % TicksBetweenHashes != 0 || !HasGuests)
            {
                return;
            }
            snapshot = _snapshots.Keep(rules, Leaders);
        }
        DoBeside(() =>
        {
            var hash = snapshot.World.StateHash();
            return () =>
            {
                snapshot.Hash = hash;
                foreach (var peer in _peers.ToArray())
                {
                    Compare(peer, snapshot);
                }
            };
        });
    }

    private protected override bool Pass(Order order)
    {
        // The row of this player is never full in real play: a turn takes thousands of orders.
        return _orders.Add(0, order);
    }

    private protected override Turn? Next(World rules)
    {
        if (rules.Now != _next)
        {
            return null;
        }
        GiveCity(rules);
        _late = [.. _peers.Where(peer => peer.Stage == PeerStage.Playing && _next - peer.Reached >= MostBehind).Select(peer => peer.Id)];
        TellLate();
        if (_late.Length > 0)
        {
            return null;
        }
        _turns.Add(new(_next + Delay, _orders.Take()));
        var turn = _turns.At(_next++);
        Forget();
        foreach (var peer in _peers)
        {
            peer.Feed(_turns);
        }
        return turn;
    }

    private protected override void Work()
    {
        // The rules wait for this work, so a crowd at the door comes in a few at a time.
        for (var i = 0; i < MostNewLines && _door.Accept() is { } wire; i++)
        {
            var line = new Line(wire, Time);
            if (_peers.Count >= MostLines)
            {
                line.Close(Reason.Full, Version);
                continue;
            }
            _peers.Add(new(line, Time.GetTimestamp()));
        }
        // After a sleep of this computer, the time that passed is nobody's fault.
        var seconds = Math.Min(1, Time.GetElapsedTime(_pumped).TotalSeconds);
        _pumped = Time.GetTimestamp();
        foreach (var peer in _peers.ToArray())
        {
            Listen(peer, seconds);
        }
    }

    private protected override void Leave()
    {
        foreach (var peer in _peers)
        {
            peer.Line.Close(Reason.Left, Version);
        }
        _peers.Clear();
        _door.Dispose();
    }

    private void Listen(Peer peer, double seconds)
    {
        try
        {
            while (peer.Line.Next() is { } message)
            {
                if (!peer.Allows(Time.GetElapsedTime(peer.Came).TotalSeconds))
                {
                    throw new DamagedException("Too many messages.");
                }
                Hear(peer, message);
                if (!_peers.Contains(peer))
                {
                    return;
                }
            }
        }
        catch (DamagedException)
        {
            Remove(peer, Reason.Damaged);
            return;
        }
        if (!peer.Line.IsOpen)
        {
            Remove(peer, Reason.Left);
            return;
        }
        var isLost = peer.Line.Silence > MostSilence;
        if (isLost || peer.IsTooSlow(_late.Contains(peer.Id), seconds, Time))
        {
            Remove(peer, isLost ? Reason.Lost : Reason.TooSlow);
            return;
        }
        peer.Feed(_turns);
        if (peer.Stage != PeerStage.Greeting)
        {
            peer.Line.KeepAlive();
        }
    }

    // Somebody who never says hello is not a guest.
    private bool HasGuests => _peers.Exists(peer => peer.Id > 0);

    private void Hear(Peer peer, Message message)
    {
        switch (message)
        {
            case Closed:
                Remove(peer, Reason.Left);
                break;
            case Hello hello when peer.Stage == PeerStage.Greeting:
                Welcome(peer, hello);
                break;
            case Ping when peer.Stage != PeerStage.Greeting:
                break;
            case Wish wish when peer.Stage != PeerStage.Greeting:
                if (!peer.HasCity && PersonOf(wish.Order) is not null)
                {
                    // The guest led this body in a city that is gone.
                    break;
                }
                if (!_orders.Add(peer.Id, wish.Order))
                {
                    throw new DamagedException("Too many orders wait.");
                }
                break;
            case Reached reached when peer.Stage != PeerStage.Greeting:
                Follow(peer, reached);
                break;
            case HashOf hash when peer.Stage != PeerStage.Greeting:
                if (hash.City == peer.City && peer.Hashes.Count < MostWaitingHashes)
                {
                    peer.Hashes[hash.Tick] = hash.Value;
                    if (_snapshots.At(hash.Tick) is { } snapshot)
                    {
                        Compare(peer, snapshot);
                    }
                    else if (hash.Tick < _next)
                    {
                        // The copy is gone already.
                        peer.Hashes.Remove(hash.Tick);
                    }
                }
                break;
            default:
                throw new DamagedException($"A guest cannot say {message.GetType().Name} now.");
        }
    }

    private void Welcome(Peer peer, Hello hello)
    {
        if (hello.Format != MessageFormat.Version || hello.Version != Version)
        {
            Remove(peer, Reason.OtherVersion);
            return;
        }
        if (Players.Count >= MostPlayers)
        {
            Remove(peer, Reason.Full);
            return;
        }
        (peer.Id, peer.Name) = (++_ids, PlayerNames.Free(hello.Name, [.. Players.Select(player => player.Name)]));
        peer.Line.Send(new Welcome(peer.Id));
        Players = [.. Players, new(peer.Id, peer.Name)];
        TellPlayers();
        Tell(NewsKind.Joined, peer.Name);
        (peer.Stage, peer.Since) = (PeerStage.NeedsCity, Time.GetTimestamp());
    }

    private void Follow(Peer peer, Reached reached)
    {
        if (reached.City != peer.City || peer.Bytes is null)
        {
            return;
        }
        if (reached.Tick > peer.NextTurn || reached.Tick < peer.Reached)
        {
            throw new DamagedException("A guest ran a tick that it does not have.");
        }
        peer.HasCity = true;
        peer.GoOn(reached.Tick - peer.Reached);
        peer.Reached = reached.Tick;
        if (peer.Stage == PeerStage.Loading && _next - peer.Reached <= NearEnough)
        {
            peer.Stage = PeerStage.Playing;
        }
    }

    // The copy is from the moment between two ticks. So the guest needs exactly the turns from here on.
    private void GiveCity(World rules)
    {
        Snapshot? now = null;
        foreach (var peer in _peers.Where(peer => peer.Stage == PeerStage.NeedsCity))
        {
            Pack(peer, now ??= new(rules.Copy([]), Leaders), false);
        }
    }

    private void Pack(Peer peer, Snapshot snapshot, bool isAgain)
    {
        var city = ++peer.City;
        (peer.Stage, peer.Since, peer.Bytes, peer.BytesSent) = (PeerStage.Loading, Time.GetTimestamp(), null, 0);
        (peer.NextTurn, peer.Reached) = (snapshot.Tick, snapshot.Tick);
        peer.HasCity = false;
        peer.Hashes.Clear();
        if (isAgain)
        {
            // The new screen of the guest leads nobody.
            _orders.FreeBody(peer.Id, false);
        }
        DoBeside(() =>
        {
            byte[] bytes;
            try
            {
                bytes = CityFile.Write(snapshot.World, Version, _city, _imperium);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                // The city of the host goes on, and only this guest cannot come.
                return () => Remove(peer, Reason.Damaged);
            }
            return () =>
            {
                if (peer.City == city && _peers.Contains(peer))
                {
                    peer.Bytes = bytes;
                    peer.Line.Send(new CityStart(city, snapshot.Tick, bytes.Length, isAgain, snapshot.Leaders));
                }
            };
        });
    }

    private void Compare(Peer peer, Snapshot snapshot)
    {
        if (snapshot.Hash is not { } right || !peer.Hashes.Remove(snapshot.Tick, out var other) || other == right || snapshot.Tick < _turns.Oldest)
        {
            return;
        }
        if (++peer.Repairs > MostRepairs)
        {
            Remove(peer, Reason.Different);
            return;
        }
        Pack(peer, snapshot, true);
    }

    // A loading guest and the way back after a difference still need old turns.
    private void Forget() =>
        _turns.Forget(_peers.Where(peer => peer.City > 0).Select(peer => peer.NextTurn).Append(_snapshots.Oldest ?? _next).Append(_next).Min());

    private void TellLate()
    {
        var told = WaitingFor.Count > 0 ? _late : [];
        if (!told.SequenceEqual(_toldLate))
        {
            _toldLate = told;
            ToAll(new WaitFor(told));
        }
    }

    private void TellPlayers() => ToAll(new PlayerList(Players));

    private void ToAll(Message message)
    {
        foreach (var peer in _peers.Where(peer => peer.Id > 0))
        {
            peer.Line.Send(message);
        }
    }

    private void Remove(Peer peer, Reason reason)
    {
        if (!_peers.Remove(peer))
        {
            return;
        }
        peer.Line.Close(reason, Version);
        if (peer.Id == 0)
        {
            return;
        }
        Players = [.. Players.Where(player => player.Id != peer.Id)];
        Tell(reason == Reason.Left ? NewsKind.Left : NewsKind.Lost, peer.Name);
        TellPlayers();
        _orders.FreeBody(peer.Id, true);
        if (!HasGuests)
        {
            _snapshots.Clear();
        }
    }
}
