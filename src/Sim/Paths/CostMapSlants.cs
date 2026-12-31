using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>
/// The buildings that stand aslant. Their walls cut through cells, so a walker keeps off the wall itself, and a body that
/// the player leads comes to it also in a cell that is closed for the search.
/// </summary>
internal sealed partial class CostMap
{
    private readonly List<Building> _slanted = [];

    // The slanted buildings whose wall can be near to a body in this cell.
    private readonly Dictionary<int, Building[]> _walls = [];

    // The closed cells of a slanted building whose ground is good. Only its true walls stop a body there.
    private const byte Soft = 1;

    /// <summary>The cell has a slanted wall near.</summary>
    private const byte Walled = 2;

    // For each cell. Each walker asks here in each tick, and almost all of them walk far from such a wall.
    private byte[] _marks = [];

    // The cells that a person passes on the straight step between a slanted entrance and its door, with that door.
    private readonly Dictionary<int, int> _sills = [];

    public bool HasSlants => _slanted.Count > 0;

    /// <summary>The buildings whose slanted walls can be near to a place in this cell.</summary>
    public ReadOnlySpan<Building> Walls(int cell) => HasSlants && (_marks[cell] & Walled) != 0 ? _walls[cell] : [];

    public bool IsSoft(int cell) => HasSlants && (_marks[cell] & Soft) != 0;

    // A building closes this cell, and its ground is good.
    private bool IsRoom(int cell) => _cost[cell] == 0 && _land[cell] > 0 && (_exits.ContainsKey(cell) || IsSoft(cell));

    /// <summary>
    /// A body that the player leads can go from one cell to a cell beside it, when one of them is in a building. Else it is
    /// null.
    /// </summary>
    public bool? LetsLed(int from, int to, bool swims) => IsRoom(to) ? Joins(_cost[from], _cost[to], from, to)
        : IsRoom(from) ? Joins(_cost[from], _cost[to], from, to) && (_cost[to] > 0 || (swims && IsDeep(to)))
        : null;

    /// <summary>The open cell that is nearest to a closed one, or the cell itself when there is none.</summary>
    public int NearestOpen(int cell) => Nearest(cell, At(cell).Center);

    /// <summary>The open cell that is nearest to a place in this cell.</summary>
    public int Nearest(int cell, Position place)
    {
        const int far = 3;
        var middle = At(cell);
        var (best, least) = (cell, long.MaxValue);
        for (var i = 0; i < ((2 * far) + 1) * ((2 * far) + 1); i++)
        {
            var other = new Cell(middle.C + (i % ((2 * far) + 1)) - far, middle.R + (i / ((2 * far) + 1)) - far);
            if (other.C < 0 || other.R < 0 || other.C >= Width - (2 * Ring) || other.R >= Height - (2 * Ring) || _cost[Index(other)] == 0)
            {
                continue;
            }
            var (x, z) = ((long)other.Center.X - place.X, (long)other.Center.Z - place.Z);
            if ((x * x) + (z * z) is var apart && apart < least)
            {
                (best, least) = (Index(other), apart);
            }
        }
        return best;
    }

    private void StartSlants()
    {
        if (_slanted.Count > 0)
        {
            _slanted.Clear();
            _walls.Clear();
            Array.Clear(_marks);
            _sills.Clear();
        }
    }

    // After all other buildings, because a wall can cut a cell in which another house stands.
    private void CloseSlants(byte[] next)
    {
        if (_slanted.Count > 0 && _marks.Length == 0)
        {
            _marks = new byte[next.Length];
        }
        foreach (var building in _slanted)
        {
            var ground = TurnedGround.Of(building);
            var (door, entrance) = (Index(ground.Door), Index(ground.Entrance));
            foreach (var (cell, isSill, isInside) in ground.Grounds)
            {
                var index = Index(cell);
                if (_exits.ContainsKey(index))
                {
                    continue;
                }
                if (next[index] > 0)
                {
                    _marks[index] |= Soft;
                }
                next[index] = 0;
                if (_travel != Travel.Feet)
                {
                    continue;
                }
                if (isSill)
                {
                    (_exits[index], _sills[index]) = (entrance, door);
                }
                else if (isInside)
                {
                    _exits[index] = door;
                }
            }
            foreach (var cell in ground.Rim)
            {
                var index = Index(cell);
                _walls[index] = (_marks[index] & Walled) != 0 ? [.. _walls[index], building] : ground.Alone;
                _marks[index] |= Walled;
            }
        }
    }
}
