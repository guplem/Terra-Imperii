using System.Numerics;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;

namespace Terra.Play.Pets;

/// <summary>
/// Where a pet can go on the land: not through a house, a field, a tree or water. It can go near a wall, because the
/// walls are smaller than the squares of their building.
/// </summary>
/// <param name="isWall">A building has a wall or a thing at this place. The picture knows it from the model.</param>
public sealed class PetGround(Func<int, Vector2, bool> isWall)
{
    private const float CellMetres = Land.CellSize / 1000f;
    private const float Trunk = 0.6f;

    private readonly Dictionary<Cell, int> _buildings = [];
    private readonly HashSet<Cell> _fields = [];
    private readonly HashSet<Cell> _decks = [];
    private readonly Dictionary<Cell, Vector2> _trees = [];
    private (long, long, long, long) _seen = (-1, -1, -1, -1);
    private Land? _land;

    /// <summary>It changes when something is new on the land.</summary>
    public long Revision { get; private set; }

    public void Follow(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Field>(), world.Revision<Tree>(), world.Revision<StageReached>());
        if (now == _seen)
        {
            return;
        }
        Revision += now.Item1 != _seen.Item1 ? 1 : 0;
        _seen = now;
        _land = world.All<Land>()[0].Component;
        _buildings.Clear();
        foreach (var (entity, building) in world.All<Building>().Where(item => !item.Component.Kind.Open))
        {
            foreach (var cell in building.Cells())
            {
                _buildings[cell] = entity.Id;
            }
        }
        _decks.Clear();
        _decks.UnionWith(world.All<Building>().Where(item => item.Component.Kind.Deck is not null).SelectMany(item => item.Component.Cells()));
        _fields.Clear();
        foreach (var (_, field) in world.All<Field>())
        {
            _fields.UnionWith(field.Cells);
        }

        // An animal keeps away from the flames of a feast too.
        _fields.UnionWith(StageFeast.Fires(world).Select(Cell.Of));
        _trees.Clear();
        foreach (var (tree, _) in world.All<Tree>())
        {
            var at = world.Get<Position>(tree);
            _trees[Cell.Of(at)] = new Vector2(at.X, at.Z) / 1000;
        }
    }

    /// <summary>The building over this place, or 0.</summary>
    public int BuildingAt(Vector2 at) => _buildings.GetValueOrDefault(CellOf(at));

    public bool IsFree(Vector2 at)
    {
        var cell = CellOf(at);
        return _land is { } land && cell.C >= 0 && cell.R >= 0 && cell.C < land.Columns && cell.R < land.Rows
            && !_fields.Contains(cell)
            && (!_trees.TryGetValue(cell, out var tree) || Vector2.Distance(at, tree) >= Trunk)
            && !(_buildings.TryGetValue(cell, out var building) && isWall(building, at))
            && land.GroundAt((int)(at.X * 1000), (int)(at.Y * 1000)) is not (Ground.River or Ground.Sea);
    }

    /// <summary>A person swims here, when no bridge is over it.</summary>
    public bool IsDeep(Vector2 at) => _land is { } land && CellOf(at) is var cell && land.IsDeep(cell.C, cell.R) && !_decks.Contains(cell);

    private static Cell CellOf(Vector2 at) => new((int)MathF.Floor(at.X / CellMetres), (int)MathF.Floor(at.Y / CellMetres));
}
