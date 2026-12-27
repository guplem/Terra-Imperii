using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Tree = Terra.Sim.Terrain.Tree;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// The trees of the rules, and what is different since the last look. One tree falls every few seconds in a large city,
/// and then nobody must make the other 25,000 again.
/// </summary>
internal sealed class TreeChanges
{
    private readonly Dictionary<int, Known> _known = [];
    private long _look;

    /// <summary>All trees at the last look.</summary>
    public List<PlantedTree> Trees { get; private set; } = [];

    /// <summary>Finds the trees that went away and the ones that came. A tree with another size is in both lists.</summary>
    public (List<PlantedTree> Gone, List<PlantedTree> New) Look(SimWorld world)
    {
        List<PlantedTree> all = new(Trees.Count), gone = [], added = [];
        _look++;
        foreach (var (entity, tree) in world.All<Tree>())
        {
            var isKnown = _known.TryGetValue(entity.Id, out var known);
            if (!isKnown || known!.Tree != tree)
            {
                if (isKnown)
                {
                    gone.Add(known!.Planted);
                }
                _known[entity.Id] = known = new(tree, PlantedTrees.Of(world, entity, tree));
                added.Add(known.Planted);
            }
            known!.Look = _look;
            all.Add(known.Planted);
        }
        if (all.Count - added.Count + gone.Count < Trees.Count)
        {
            foreach (var tree in Trees.Where(tree => _known[tree.Id].Look != _look))
            {
                gone.Add(tree);
                _known.Remove(tree.Id);
            }
        }
        Trees = all;
        return (gone, added);
    }

    private sealed class Known(Tree tree, PlantedTree planted)
    {
        public Tree Tree { get; } = tree;

        public PlantedTree Planted { get; } = planted;

        public long Look { get; set; }
    }
}
