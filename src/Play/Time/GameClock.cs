using System.Collections.Concurrent;
using System.Diagnostics;
using Terra.Play.Sight;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Time;

/// <summary>
/// Runs the rules at a steady speed beside the picture. The rules have their own world and their own thread. After each
/// tick, the picture gets a copy. It shows the time between the last two copies, so people move smoothly.
/// </summary>
public sealed class GameClock : IDisposable
{
    /// <summary>The ticks of a second at each speed, as a multiple of the normal one.</summary>
    public static readonly IReadOnlyList<int> Speeds = [1, 2, 4];

    // The picture stays this far behind the rules, in ticks. It hides a tick that comes a little late.
    private const double Behind = 1.2;
    private const double MostSecondsLate = 0.5;
    private const int MostTimes = 2_000;
    private const int MillisecondsBetweenTries = 4;

    private readonly World _rules;
    private readonly bool _hasThread;
    private readonly ITurns? _turns;
    private readonly Veil? _veil;
    private World _whole;
    private readonly ConcurrentQueue<Order> _orders = new();
    private readonly ConcurrentQueue<(World Whole, World Shown)> _copies = new();
    private readonly ConcurrentQueue<double> _times = new();
    private readonly AutoResetEvent _call = new(false);
    private readonly Thread? _thread;
    private volatile bool _closing;
    private volatile bool _paused;
    private volatile bool _isHeld;
    private volatile int _speed = 1;
    private volatile Exception? _failure;
    private long _newest;
    private double _shownAt;
    private double _waiting;

    /// <param name="shown">The world of the picture. The clock changes it only in <see cref="Update"/>.</param>
    /// <param name="systems">The rules.</param>
    /// <param name="hasThread">False runs the ticks inside <see cref="Update"/>, for a video or a test.</param>
    /// <param name="speed">The first speed. With 0, the game starts paused, and not one tick runs.</param>
    /// <param name="turns">The other computers of a shared city, or null. Then the speed is always normal, with no pause.</param>
    /// <param name="veil">What the city sees, or null when it sees all. It made the first <paramref name="shown"/>.</param>
    /// <param name="isHeld">The city is not on the screen yet: no tick runs until <see cref="Release"/>. A shared city does not wait, because the others play.</param>
    public GameClock(World shown, IReadOnlyList<ISystem> systems, bool hasThread = true, int speed = 1, ITurns? turns = null, Veil? veil = null, bool isHeld = false)
    {
        (_turns, _veil, _whole) = (turns, veil, veil?.Whole ?? shown);
        (_speed, _paused) = turns is null ? (Math.Max(1, speed), speed == 0) : (1, false);
        (Shown, Before, _hasThread, _isHeld) = (shown, shown.Copy([]), hasThread, isHeld && turns is null);
        _rules = _whole.Copy(systems);
        turns?.Begin(_rules);
        _newest = shown.Now;
        _shownAt = shown.Now;
        if (hasThread)
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "Rules" };
            _thread.Start();
        }
    }

    /// <summary>The state that the picture moves to. It holds only what the city of the player sees or remembers.</summary>
    public World Shown { get; }

    /// <summary>
    /// The whole state of the same moment, also what the city does not see. It is for a save and for the relation with a
    /// neighbor. A view, a sound or a notice reads <see cref="Shown"/>.
    /// </summary>
    public World Whole => _veil is null ? Shown : _whole;

    /// <summary>The state one tick earlier.</summary>
    public World Before { get; private set; }

    /// <summary>The place of the picture between the two states, from 0 to 1.</summary>
    public float Blend =>
        Shown.Now == Before.Now ? 1 : (float)Math.Clamp((_shownAt - Before.Now) / (Shown.Now - Before.Now), 0, 1);

    /// <summary>The error that stopped the rules, or null. The picture stays as it was.</summary>
    public Exception? Failure => _failure;

    /// <summary>Other computers play in the same city, so nobody stops the time or changes its speed.</summary>
    public bool IsShared => _turns is not null;

    /// <summary>The connection to the other computers, or null.</summary>
    public ITurns? Turns => _turns;

    /// <summary>The orders that the player gave and that <see cref="Shown"/> did not run yet: in a pause, or over a network.</summary>
    public IReadOnlyList<Order> Waiting =>
        [.. Build.Waiting.Orders(Shown), .. _turns?.OnTheWay(Shown.Now) ?? []];

    public bool IsPaused
    {
        get => _paused;
        set
        {
            if (IsShared)
            {
                return;
            }
            _paused = value;
            _call.Set();
        }
    }

    public int Speed
    {
        get => _speed;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            if (IsShared)
            {
                return;
            }
            _speed = value;
            _call.Set();
        }
    }

    /// <summary>No tick runs yet.</summary>
    public bool IsHeld => _isHeld;

    /// <summary>The player sees the city now, so its time begins.</summary>
    public void Release()
    {
        _isHeld = false;
        _call.Set();
    }

    /// <summary>Hears each order of the player at the moment of the click.</summary>
    public Action<Order>? Heard { get; set; }

    public void Give(Order order)
    {
        Heard?.Invoke(order);
        if (_turns is not null)
        {
            _turns.Give(order);
            return;
        }
        _orders.Enqueue(order);
        _call.Set();
    }

    /// <summary>Moves the picture forward. It is true when the picture has a new state.</summary>
    public bool Update(double seconds)
    {
        if (_failure is not null)
        {
            return false;
        }
        if (!_hasThread)
        {
            RunHere(seconds);
        }
        var newest = Interlocked.Read(ref _newest);
        if (_paused)
        {
            // It goes to the end of the last tick, so that an order during a pause appears at once.
            _shownAt = Math.Min(newest, _shownAt + (seconds * World.TicksPerSecond * 2));
        }
        else
        {
            var rate = 1 + Math.Clamp((newest - _shownAt - Behind) * 0.1, -0.1, 0.25);
            _shownAt = Math.Min(newest, _shownAt + (seconds * World.TicksPerSecond * _speed * rate));
            _shownAt = Math.Max(_shownAt, newest - (MostSecondsLate * World.TicksPerSecond * _speed) - 2);
        }
        var isNew = false;
        while (_copies.TryPeek(out var next) && (Shown.Now < _shownAt || next.Shown.Now == Shown.Now))
        {
            _copies.TryDequeue(out _);
            if (next.Shown.Now != Shown.Now)
            {
                var before = new World(0, []);
                before.Become(Shown);
                Before = before;
            }
            Shown.Become(next.Shown);
            _whole = next.Whole;
            isNew = true;
        }
        return isNew;
    }

    public void Dispose()
    {
        _closing = true;
        _call.Set();
        _thread?.Join();
        _call.Dispose();
    }

    private void RunHere(double seconds)
    {
        try
        {
            TakeOrders();
            _waiting += _paused || _isHeld ? 0 : seconds * World.TicksPerSecond * _speed;
            for (; _waiting >= 1 || IsBehind; _waiting = Math.Max(0, _waiting - 1))
            {
                if (!TakeTurn())
                {
                    _waiting = Math.Min(_waiting, 1);
                    break;
                }
                Tick();
            }
        }
        catch (Exception error)
        {
            _failure = error;
        }
    }

    private void Run()
    {
        var watch = Stopwatch.StartNew();
        var next = 0.0;
        try
        {
            while (!_closing)
            {
                TakeOrders();
                var now = watch.Elapsed.TotalSeconds;
                if (_paused || _isHeld)
                {
                    next = now;
                    _call.WaitOne();
                    continue;
                }
                if (now < next && !IsBehind)
                {
                    _call.WaitOne(TimeSpan.FromSeconds(next - now));
                    continue;
                }
                if (!TakeTurn())
                {
                    // The lost time stays lost. Else the clock would run without any reserve afterwards.
                    next = now;
                    _call.WaitOne(MillisecondsBetweenTries);
                    continue;
                }
                Tick();

                // After a very slow tick, the game goes on from here. It does not run after the lost time.
                next = Math.Clamp(next, now - MostSecondsLate, now) + (1.0 / (World.TicksPerSecond * _speed));
            }
        }
        catch (Exception error)
        {
            _failure = error;
        }
    }

    /// <summary>The seconds of each tick since the last call, for the benchmark.</summary>
    public IReadOnlyList<double> TakeTimes()
    {
        List<double> times = [];
        while (_times.TryDequeue(out var time))
        {
            times.Add(time);
        }
        return times;
    }

    private bool IsBehind => _turns?.IsBehind(_rules) == true;

    // The orders of a shared city come directly before their tick, in the same sequence on each computer.
    private bool TakeTurn()
    {
        if (_turns is null)
        {
            return true;
        }
        if (_turns.Take(_rules) is not { } orders)
        {
            return false;
        }
        foreach (var order in orders)
        {
            OrderSystem.Give(_rules, order);
        }
        return true;
    }

    /// <summary>How long the rules needed for their last tick.</summary>
    public double LastTickSeconds { get; private set; }

    private void Tick()
    {
        var start = Stopwatch.GetTimestamp();
        _rules.Tick();
        _turns?.Ran(_rules);
        LastTickSeconds = Stopwatch.GetElapsedTime(start).TotalSeconds;
        _times.Enqueue(LastTickSeconds);
        if (_times.Count > MostTimes)
        {
            _times.TryDequeue(out _);
        }
        Show();
    }

    private void TakeOrders()
    {
        var isNew = false;
        while (_orders.TryDequeue(out var order))
        {
            OrderSystem.Give(_rules, order);
            isNew = true;
        }
        if (isNew && _paused)
        {
            Show();
        }
    }

    private void Show()
    {
        var whole = _rules.Copy([]);
        _copies.Enqueue((whole, _veil?.Cover(whole) ?? whole));
        Interlocked.Exchange(ref _newest, _rules.Now);
    }
}
