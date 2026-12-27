using Terra.Net.Messages;
using Terra.Net.Wire;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Net.Sharing;

/// <summary>Both worlds of one tick that should be equal, as saves for the developers.</summary>
public sealed record Difference(long Tick, byte[] Mine, byte[] Host);

/// <summary>A computer that plays in the city of another one.</summary>
public sealed class Guest : Party
{
    // The turn of a tick arrives when the host is two ticks before it. More turns than these mean that we are late.
    private const int MostReserve = Delay + 2;
    private const int MostTurns = 20_000;

    private readonly Line _line;
    private readonly Dictionary<long, Turn> _turns = [];
    private readonly Snapshots _snapshots = new();
    private CityStart? _start;
    private MemoryStream? _parts;
    private byte[]? _city;
    private (Snapshot Mine, byte[] Host)? _difference;
    private int[] _late = [];
    private long _nextTurn;
    private bool _isPlaying;

    public Guest(IWire wire, string name, string version, TimeProvider? time = null)
        : base(version, time)
    {
        _line = new(wire, Time);
        _line.Send(new Hello(MessageFormat.Version, version, PlayerNames.Clean(name)));
    }

    public override bool IsHost => false;

    /// <summary>The host let us in.</summary>
    public bool IsWelcome => Me > 0;

    /// <summary>The part of the city that is here, from 0 to 1.</summary>
    public float Progress
    {
        get
        {
            lock (Gate)
            {
                return _start is { Size: > 0 } start ? (float)(_parts?.Length ?? start.Size) / start.Size : 0;
            }
        }
    }

    /// <summary>The worlds were different, and the city of the host is on its way.</summary>
    public bool IsRepairing => _start is { IsAgain: true } && !_isPlaying;

    /// <summary>The two worlds after a difference, once.</summary>
    public Difference? TakeDifference()
    {
        (Snapshot Mine, byte[] Host)? last;
        lock (Gate)
        {
            (last, _difference) = (_difference, null);
        }
        try
        {
            return last is var (mine, host) ? new(mine.Tick, CityFile.Write(mine.World, Version), host) : null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // A broken world cannot always be written. The repair is more important than the proof.
            return null;
        }
    }

    /// <summary>The save of the city that must open now, once. It comes again after a difference.</summary>
    public byte[]? TakeCity()
    {
        lock (Gate)
        {
            (var city, _city) = (_city, null);
            return city;
        }
    }

    // The host sends the names only when it waits for a guest. When it is silent itself, we wait for the host.
    private protected override IReadOnlyList<int> Late => _late.Length > 0 ? _late : [0];

    /// <summary>The world of <see cref="TakeCity"/> begins to run.</summary>
    public override void Begin(World rules)
    {
        lock (Gate)
        {
            _isPlaying = _start is { } start && _parts is null && rules.Now == start.Tick;
        }
    }

    public override bool IsBehind(World rules)
    {
        lock (Gate)
        {
            return _isPlaying && _nextTurn - rules.Now > MostReserve;
        }
    }

    public override void Ran(World rules)
    {
        Snapshot snapshot;
        int city;
        lock (Gate)
        {
            if (!_isPlaying)
            {
                return;
            }
            city = _start!.City;
            _line.Send(new Reached(city, rules.Now));
            if (rules.Now % TicksBetweenHashes != 0 || IsBehind(rules))
            {
                return;
            }
            snapshot = _snapshots.Keep(rules, []);
        }
        DoBeside(() =>
        {
            var hash = snapshot.World.StateHash();
            return () =>
            {
                if (Ended is null && _isPlaying)
                {
                    _line.Send(new HashOf(city, snapshot.Tick, hash));
                }
            };
        });
    }

    private protected override bool Pass(Order order)
    {
        if (!_isPlaying || Ended is not null)
        {
            return false;
        }
        _line.Send(new Wish(order));
        return true;
    }

    private protected override Turn? Next(World rules) =>
        _isPlaying && Ended is null && _turns.Remove(rules.Now, out var turn) ? turn : null;

    private protected override void Leave()
    {
        if (Ended is null)
        {
            End(Reason.Left);
        }
    }

    private protected override void Work()
    {
        if (Ended is not null)
        {
            return;
        }
        try
        {
            while (Ended is null && _line.Next() is { } message)
            {
                Hear(message);
            }
        }
        catch (DamagedException)
        {
            End(Reason.Damaged);
        }
        if (Ended is not null)
        {
            return;
        }
        if (!_line.IsOpen || _line.Silence > MostSilence)
        {
            End(Reason.Lost);
            return;
        }
        _line.KeepAlive();
    }

    private void End(Reason reason)
    {
        Ended = reason;
        _line.Close(reason, Version);
    }

    private void Hear(Message message)
    {
        switch (message)
        {
            case Closed closed:
                (Ended, OtherVersion) = (closed.Reason, closed.Version);
                _line.Dispose();
                break;
            case Welcome welcome when Me == 0 && welcome.Player > 0:
                Me = welcome.Player;
                break;
            case PlayerList list:
                Greet(list.Players);
                break;
            case CityStart start when IsWelcome:
                Prepare(start);
                break;
            case CityPart part when _start is { } start && _parts is { } parts && part.Bytes.Length > 0 && parts.Length + part.Bytes.Length <= start.Size:
                parts.Write(part.Bytes);
                if (parts.Length == start.Size)
                {
                    Complete(start, parts.ToArray());
                }
                break;
            case Turn turn when _start is not null && _parts is null && turn.Tick == _nextTurn && _turns.Count < MostTurns:
                _turns[_nextTurn++] = turn;
                break;
            case WaitFor wait:
                _late = [.. wait.Players];
                break;
            case Ping:
                break;
            default:
                throw new DamagedException($"A host cannot say {message.GetType().Name} now.");
        }
    }

    private void Greet(IReadOnlyList<Player> players)
    {
        if (Players.Count > 0)
        {
            foreach (var player in players.Where(player => Players.All(other => other.Id != player.Id)))
            {
                Tell(NewsKind.Joined, player.Name);
            }
            foreach (var player in Players.Where(player => players.All(other => other.Id != player.Id)))
            {
                Tell(NewsKind.Left, player.Name);
            }
        }
        Players = players;
    }

    // The old city stops here. Its clock finds no turn any more.
    private void Prepare(CityStart start)
    {
        if (start.Size == 0)
        {
            throw new DamagedException("The city is empty.");
        }
        (_start, _parts, _city, _isPlaying, _nextTurn) = (start, new(), null, false, start.Tick);
        _turns.Clear();
        ForgetOrders();
        Leaders = start.Leaders;
    }

    private void Complete(CityStart start, byte[] city)
    {
        (_parts, _city) = (null, city);
        if (start.IsAgain && _snapshots.At(start.Tick) is { } mine)
        {
            _difference = (mine, city);
        }
        _snapshots.Clear();
    }
}
