using Terra.Net.Messages;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Net.Sharing;

public enum NewsKind : byte
{
    Joined,
    Left,

    /// <summary>The computer of the player was too slow, or it became silent.</summary>
    Lost,

    /// <summary>Another player already leads the person of an order.</summary>
    IsLed,
}

/// <summary>Something that the screen tells once.</summary>
public sealed record News(NewsKind Kind, string Name);

/// <summary>
/// The players of one city, as one computer sees them. The thread of the rules asks it for orders, the thread of the
/// network calls <see cref="Pump"/>, and the screen reads the rest.
/// </summary>
public abstract class Party : ITurns, IDisposable
{
    /// <summary>The ticks from an order to its effect: 200 ms.</summary>
    public const int Delay = 2;

    internal const double MostSilence = 15;
    internal const int TicksBetweenHashes = World.TicksPerSecond;
    private const double SecondsUntilWords = 0.7;
    private const int MostOwn = 2_000;
    private const int MillisecondsBetweenPumps = 4;

    private readonly Queue<Order> _ownInOrder = [];
    private readonly HashSet<Order> _own = [];
    private readonly Queue<News> _news = [];
    private readonly List<(Order Order, long? Tick)> _onTheWay = [];
    private readonly Dictionary<int, int> _leaders = [];
    private Thread? _thread;
    private volatile bool _isClosed;
    private long? _waitsSince;

    private protected Party(string version, TimeProvider? time) => (Version, Time) = (version, time ?? TimeProvider.System);

    /// <summary>Why the party is over for this computer, or null.</summary>
    public Reason? Ended { get; private protected set; }

    /// <summary>The version of the game at the other side, after <see cref="Reason.OtherVersion"/>.</summary>
    public string OtherVersion { get; private protected set; } = "";

    public abstract bool IsHost { get; }

    /// <summary>All players. The host is the first one.</summary>
    public IReadOnlyList<Player> Players { get; private protected set; } = [];

    /// <summary>The number of the player of this computer.</summary>
    public int Me { get; private protected set; }

    /// <summary>The names of the players for whom the city waits. A very short wait has none.</summary>
    public IReadOnlyList<string> WaitingFor
    {
        get
        {
            lock (Gate)
            {
                return _waitsSince is { } since && Time.GetElapsedTime(since).TotalSeconds >= SecondsUntilWords
                    ? [.. Late.Select(NameOf).Where(name => name.Length > 0)]
                    : [];
            }
        }
    }

    private protected string Version { get; }

    private protected TimeProvider Time { get; }

    private protected Lock Gate { get; } = new();

    /// <summary>
    /// Starts slow work beside the rules, such as a save, and then does the step that the work returns. A test chooses the
    /// moment of that step. Else a busy computer would change what happens in the test.
    /// </summary>
    internal Action<Func<Action>> Beside { get; init; } = work => _ = Task.Run(() => work()());

    /// <summary>The players who hold the time now.</summary>
    private protected abstract IReadOnlyList<int> Late { get; }

    /// <summary>Works for the network on its own thread until the end.</summary>
    public void Start()
    {
        _thread = new Thread(() =>
        {
            while (!_isClosed)
            {
                Pump();
                Thread.Sleep(MillisecondsBetweenPumps);
            }
        })
        { IsBackground = true, Name = "Network" };
        _thread.Start();
    }

    /// <summary>Reads and sends all messages of this moment. It never waits.</summary>
    public void Pump()
    {
        lock (Gate)
        {
            if (!_isClosed)
            {
                Work();
            }
        }
    }

    /// <summary>Does slow work outside the lock. The step that it returns runs inside the lock.</summary>
    private protected void DoBeside(Func<Action> work) => Beside(() =>
    {
        var finish = work();
        return () =>
        {
            lock (Gate)
            {
                finish();
            }
        };
    });

    /// <summary>The next thing to tell the player, or null.</summary>
    public News? TakeNews()
    {
        lock (Gate)
        {
            return _news.TryDequeue(out var news) ? news : null;
        }
    }

    /// <summary>The name of the player of this computer.</summary>
    public string Mine => NameOf(Me);

    /// <summary>The player of this computer gave this order. Only this player must hear why the rules refuse it.</summary>
    public bool IsOwn(Order order)
    {
        lock (Gate)
        {
            return _own.Contains(order);
        }
    }

    /// <summary>The name of another player who leads this person, or null.</summary>
    public string? LedBy(int person)
    {
        lock (Gate)
        {
            return _leaders.TryGetValue(person, out var player) && player != Me ? NameOf(player) : null;
        }
    }

    public abstract void Begin(World rules);

    public void Give(Order order)
    {
        lock (Gate)
        {
            if (PersonOf(order) is { } person && LedBy(person) is { } leader)
            {
                if (order is not ReleaseControl and not Perform { Act.Deed: Sim.Actions.Deed.Stride })
                {
                    Tell(NewsKind.IsLed, leader);
                }
                return;
            }
            if (_own.Add(order))
            {
                _ownInOrder.Enqueue(order);
                if (_ownInOrder.Count > MostOwn)
                {
                    _own.Remove(_ownInOrder.Dequeue());
                }
            }
            if (Pass(order) && PersonOf(order) is null)
            {
                _onTheWay.Add((order, null));
            }
        }
    }

    public IReadOnlyList<Order> OnTheWay(long shown)
    {
        lock (Gate)
        {
            // The world of the screen is a little behind. It has an order only after the tick of the order.
            _onTheWay.RemoveAll(item => item.Tick < shown);
            return [.. _onTheWay.Select(item => item.Order)];
        }
    }

    public IReadOnlyList<Order>? Take(World rules)
    {
        lock (Gate)
        {
            if (_isClosed || Next(rules) is not { } turn)
            {
                _waitsSince ??= Time.GetTimestamp();
                return null;
            }
            _waitsSince = null;
            foreach (var (player, order) in turn.Orders)
            {
                if (player == Me && _onTheWay.FindIndex(item => item.Tick is null && item.Order == order) is >= 0 and var at)
                {
                    _onTheWay[at] = (order, turn.Tick);
                }
                switch (order)
                {
                    case TakeControl take:
                        _leaders.TryAdd(take.Person, player);
                        break;
                    case ReleaseControl release:
                        _leaders.Remove(release.Person);
                        break;
                }
            }
            return [.. turn.Orders.Select(given => given.Order)];
        }
    }

    public abstract void Ran(World rules);

    public abstract bool IsBehind(World rules);

    /// <summary>Leaves, and tells the others.</summary>
    public void Dispose()
    {
        lock (Gate)
        {
            if (_isClosed)
            {
                return;
            }
            Leave();
            _isClosed = true;
        }
        GC.SuppressFinalize(this);
        if (_thread != Thread.CurrentThread)
        {
            _thread?.Join();
        }
    }

    // Everything below runs behind the gate.

    private protected abstract void Work();

    private protected abstract void Leave();

    /// <summary>Sends an order to the turns. It is false when no turn will have it.</summary>
    private protected abstract bool Pass(Order order);

    /// <summary>The turns of the old city are gone, and with them the way of its orders.</summary>
    private protected void ForgetOrders() => _onTheWay.Clear();

    private protected abstract Turn? Next(World rules);

    private protected IReadOnlyList<Leader> Leaders
    {
        get => [.. _leaders.Select(item => new Leader(item.Key, item.Value))];
        set
        {
            _leaders.Clear();
            foreach (var (person, player) in value)
            {
                _leaders[person] = player;
            }
        }
    }

    private protected void Tell(NewsKind kind, string name) => _news.Enqueue(new(kind, name));

    private protected string NameOf(int player) => Players.FirstOrDefault(other => other.Id == player)?.Name ?? "";

    /// <summary>The person whom only the leading player can move.</summary>
    internal static int? PersonOf(Order order) => order switch
    {
        TakeControl take => take.Person,
        ReleaseControl release => release.Person,
        Perform perform => perform.Person,
        _ => null,
    };
}
