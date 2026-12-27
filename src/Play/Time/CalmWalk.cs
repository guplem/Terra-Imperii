using System.Numerics;
using Terra.Sim.Core;

namespace Terra.Play.Time;

/// <summary>
/// The walks of the people while the rules stand still, such as behind the start menu. A copy of the rules says once where
/// each walker goes in the next seconds. The picture shows this way slowly, there and back, so nothing of the city changes.
/// When the play begins, the same rules walk the same way. So a person waits for them at the place of that moment, and nobody
/// jumps.
/// </summary>
public sealed class CalmWalk
{
    private const int MostTicks = 40;
    private const int LeastTicks = 4;
    private const double Slowness = 0.6;

    // A longer way in one tick is a jump, and not a step.
    private const float LongestStep = 0.6f;
    private const float ShortestStep = 0.01f;
    private const float OffTheWay = 0.3f;

    private readonly Dictionary<int, List<Vector2>> _ways = [];
    private double _passed;
    private bool _hasEnded;

    /// <summary>Finds the walks. It needs some ticks of the rules, so call it in another thread.</summary>
    /// <param name="world">The city. It does not change.</param>
    /// <param name="systems">The rules.</param>
    public CalmWalk(World world, IReadOnlyList<ISystem> systems)
    {
        var copy = world.Copy(systems);
        foreach (var (entity, at) in copy.All<Position>())
        {
            _ways[entity.Id] = [Metres(at)];
        }
        var goes = _ways.Keys.ToHashSet();
        for (var i = 0; i < MostTicks && goes.Count > 0; i++)
        {
            copy.Tick();
            foreach (var id in goes.ToArray())
            {
                var way = _ways[id];
                if (copy.TryGet<Position>(new(id), out var at) && Vector2.Distance(way[^1], Metres(at)) is >= ShortestStep and <= LongestStep)
                {
                    way.Add(Metres(at));
                }
                else
                {
                    goes.Remove(id);
                }
            }
        }
        foreach (var (id, _) in _ways.Where(way => way.Value.Count <= LeastTicks).ToArray())
        {
            _ways.Remove(id);
        }
    }

    /// <summary>The time of the picture goes on.</summary>
    public void Pass(double seconds) => _passed += _hasEnded ? 0 : seconds * World.TicksPerSecond * Slowness;

    /// <summary>The play begins, so the rules lead the people again.</summary>
    public void End() => _hasEnded = true;

    /// <summary>Where the person is, in metres, or null when only the rules know it.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="ticks">How far the picture is after the moment at which the rules stood still.</param>
    /// <param name="rules">Where the rules have the person now. After an order, that is no more on the way.</param>
    public Vector2? Of(int person, double ticks, Vector2? rules = null)
    {
        if (!_ways.TryGetValue(person, out var way))
        {
            return null;
        }
        var last = way.Count - 1;
        var turn = _passed % (2 * last);
        var at = turn <= last ? turn : (2 * last) - turn;
        if (_hasEnded && (ticks >= at || (rules is { } there && Vector2.Distance(there, Place(way, ticks)) > OffTheWay)))
        {
            _ways.Remove(person);
            return null;
        }
        return Place(way, at);
    }

    private static Vector2 Place(List<Vector2> way, double at)
    {
        var from = Math.Min((int)at, way.Count - 2);
        return Vector2.Lerp(way[from], way[from + 1], (float)(at - from));
    }

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
