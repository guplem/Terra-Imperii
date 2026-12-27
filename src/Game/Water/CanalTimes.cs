using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Game.Water;

/// <summary>
/// When people were ready with each cell, and when its water came. The rules fill a canal in one tick. The eye sees the
/// water go from the river to the field, cell by cell.
/// </summary>
internal sealed class CanalTimes
{
    /// <summary>Nothing changes for a longer time after its moment. The shaders have shorter times.</summary>
    public const float LongestChange = 10;

    private const float SecondsForCell = 0.35f;

    // Water does not come into a hole that is still going down.
    private const float DigFirst = 1;
    private const float Long = -100;
    private const float Never = 1e6f;

    private readonly Dictionary<Cell, ChannelTimes> _known = [];
    private bool _isFirst = true;

    /// <summary>The clock of the canals, in seconds. It runs only while something changes.</summary>
    public float Now { get; private set; }

    /// <summary>The moment when the last change is over.</summary>
    public float Until { get; private set; }

    public bool Runs => Now < Until;

    public void Pass(float seconds) => Now = Runs ? Now + seconds : Now;

    /// <summary>A cell of the river was always there.</summary>
    public ChannelTimes Of(Cell cell) => _known.TryGetValue(cell, out var times) ? times : new(Long, Long);

    /// <param name="ready">The ready canals of now.</param>
    /// <param name="order">How far a cell is from the river, in cells.</param>
    /// <returns>True when a time changed.</returns>
    public bool Follow(IReadOnlyDictionary<Cell, Channel> ready, Func<Cell, int> order)
    {
        var before = _known.ToDictionary();
        foreach (var gone in _known.Keys.Where(cell => !ready.ContainsKey(cell)).ToList())
        {
            _known.Remove(gone);
        }
        foreach (var cell in ready.Keys.Where(cell => !_known.ContainsKey(cell)))
        {
            _known[cell] = new(Begin(0), Never);
        }
        foreach (var dry in ready.Where(item => !item.Value.HasWater).Select(item => item.Key))
        {
            _known[dry] = _known[dry] with { Wet = Never };
        }
        var place = 0;
        foreach (var cell in ready.Keys.Where(cell => ready[cell].HasWater && _known[cell].Wet == Never).OrderBy(order))
        {
            _known[cell] = _known[cell] with { Wet = Begin(DigFirst + (place++ * SecondsForCell)) };
        }
        _isFirst = false;
        return before.Count != _known.Count || before.Any(item => !_known.TryGetValue(item.Key, out var times) || times != item.Value);
    }

    // The canals of the first picture are old.
    private double Begin(float wait)
    {
        if (_isFirst)
        {
            return Long;
        }
        Until = Math.Max(Until, Now + wait + LongestChange);
        return Now + wait;
    }
}
