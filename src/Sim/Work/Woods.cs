using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>The trees that the people of a wood camp can cut.</summary>
internal sealed class Woods(Ways ways)
{
    /// <summary>A woodcutter goes this far from the camp, in the cost of the way: 10 for each cell.</summary>
    public const int Farthest = 500;

    private readonly TreeMap _trees = new();
    private readonly KnownBorders _borders = new();

    /// <summary>For each camp, a tree that was near enough. It changes only the time of an answer, and never the answer.</summary>
    private readonly Dictionary<int, Entity> _known = [];

    /// <summary>A tree is still near enough. A new tree needs years, so a camp without one needs another place.</summary>
    public bool HasTree(World world, Entity camp)
    {
        var door = world.Get<Building>(camp).Entrance;
        var isFree = FreeFor(world, camp, _borders);
        bool IsNear(Cell cell) => MayReach(cell, door) && isFree(cell) && ways.Distance(world, cell, door) <= Farthest;
        if (_known.TryGetValue(camp.Id, out var known) && world.Has<Tree>(known) && IsNear(Reach.Goal(world, known)))
        {
            return true;
        }
        var found = _trees.Read(world).FirstOrDefault(tree => IsNear(tree.Cell)).Tree;
        _known[camp.Id] = found;
        return found != default;
    }

    /// <summary>The land where the camp may cut. The trees of a neighbor stay, unless the camp itself stands on that land.</summary>
    public static Func<Cell, bool> FreeFor(World world, Entity camp, KnownBorders borders) =>
        FreeFor(world, Ownership.Of(world, camp), Cell.Of(world.Get<Building>(camp).Middle), borders);

    /// <summary>The same for the plan of a camp of this city.</summary>
    public static Func<Cell, bool> FreeFor(World world, int own, Cell middle, KnownBorders borders)
    {
        var territory = borders.For(world, own);
        var host = territory.At(world, middle);
        return cell => territory.At(world, cell) is not { } holder || holder == own || holder == host;
    }

    public bool CanWalk(World world, Cell from, Cell to) => ways.CanReach(world, from, to);

    /// <summary>The cost of the walk, or <see cref="FlowField.NoWay"/>.</summary>
    public int Way(World world, Cell from, Cell to) => ways.Distance(world, from, to);

    /// <summary>Says of the door of a camp if its people can walk to one of these trees.</summary>
    public Func<Cell, bool> InReach(World world, IEnumerable<Entity> trees) => ways.Around(world, trees.Select(tree => Reach.Goal(world, tree)), Farthest);

    /// <summary>A fast look before the real way: no way is shorter than the straight line.</summary>
    public static bool MayReach(Cell tree, Cell door) =>
        10 * Math.Max(Math.Abs(tree.C - door.C), Math.Abs(tree.R - door.R)) <= Farthest;
}
