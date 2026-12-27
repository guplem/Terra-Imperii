using System.Diagnostics;
using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Rivals;

/// <summary>
/// The time that the decisions of the first city and of its neighbors need. One system leads all cities, but it asks who leads a city just before
/// that city decides. So the time until the next question belongs to that city.
/// </summary>
internal sealed class DecisionClock(Mayor? first, Mayor second)
{
    private readonly long[] _all = new long[2];
    private readonly long[] _slowest = new long[2];
    private long _ticks;
    private long _start;
    private int _place = -1;

    public Mayor? Leader(int city)
    {
        Stop();
        Start(city == Ownership.FirstCity ? 0 : 1);
        return _place == 0 ? first : second;
    }

    public ISystem Of(ISystem system) => system switch
    {
        MayorSystem => new Timed(world =>
        {
            system.Tick(world);
            Stop();
            _ticks++;
        }),
        // Only a neighbor thinks about the other city.
        Terra.Sim.Diplomacy.DiplomacySystem => new Timed(world =>
        {
            Start(1);
            system.Tick(world);
            Stop();
        }),
        _ => system,
    };

    /// <summary>In milliseconds: the mean of all ticks, and the slowest decision.</summary>
    public (double Mean, double Slowest) Tell(int place) =>
        (_all[place] * 1_000.0 / Stopwatch.Frequency / Math.Max(1, _ticks), _slowest[place] * 1_000.0 / Stopwatch.Frequency);

    private void Start(int place) => (_place, _start) = (place, Stopwatch.GetTimestamp());

    private void Stop()
    {
        if (_place >= 0)
        {
            var time = Stopwatch.GetTimestamp() - _start;
            _all[_place] += time;
            _slowest[_place] = Math.Max(_slowest[_place], time);
            _place = -1;
        }
    }

    private sealed class Timed(Action<World> tick) : ISystem
    {
        public void Tick(World world) => tick(world);
    }
}
