using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>The ground over the land, below the buildings. It finds the few buildings of a place at once, because each foot asks.</summary>
internal sealed class RaisedGround
{
    private const float Cell = SimLand.CellSize / 1000f;

    private readonly Dictionary<Cell, List<(object Owner, Func<float, float, float?> HeightAt)>> _grounds = [];
    private readonly Dictionary<object, Cell[]> _cells = [];
    private readonly HashSet<object> _leaving = [];

    /// <summary>Another number after each change, because a thing can lie on this ground.</summary>
    public int Changes { get; private set; }

    /// <param name="owner">The building.</param>
    /// <param name="cells">The cells that a part of its ground can cover.</param>
    /// <param name="heightAt">The height at a place in metres, or null beside it.</param>
    public void Add(object owner, IEnumerable<Cell> cells, Func<float, float, float?> heightAt)
    {
        Remove(owner);
        Changes++;
        foreach (var cell in _cells[owner] = [.. cells])
        {
            if (!_grounds.TryGetValue(cell, out var here))
            {
                _grounds[cell] = here = [];
            }
            here.Add((owner, heightAt));
        }
    }

    /// <summary>People took the building down. Feet still stand on its ground while the player sees it, but nothing new lies there.</summary>
    public void Leave(object owner)
    {
        if (_cells.ContainsKey(owner) && _leaving.Add(owner))
        {
            Changes++;
        }
    }

    public void Remove(object owner)
    {
        if (_cells.Remove(owner, out var cells))
        {
            Changes++;
            _leaving.Remove(owner);
            foreach (var cell in cells)
            {
                _grounds[cell].RemoveAll(ground => ground.Owner.Equals(owner));
            }
        }
    }

    /// <summary>The highest ground at a place, or null where there is only the land.</summary>
    /// <param name="x">Metres to the east.</param>
    /// <param name="z">Metres to the south.</param>
    /// <param name="lasting">Without the ground that goes away now.</param>
    public float? HeightAt(float x, float z, bool lasting = false)
    {
        float? highest = null;
        if (_grounds.TryGetValue(new((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell)), out var here))
        {
            foreach (var (owner, heightAt) in here)
            {
                highest = !(lasting && _leaving.Contains(owner)) && heightAt(x, z) is { } height && !(height < highest) ? height : highest;
            }
        }
        return highest;
    }
}
