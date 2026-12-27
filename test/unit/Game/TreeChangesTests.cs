using Terra.Game.Land;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>One tree that falls must not make the whole wood again.</summary>
public sealed class TreeChangesTests
{
    private readonly SimWorld _world = new(1, []);
    private readonly TreeChanges _changes = new();

    private Entity Plant(int x, int size = 1000)
    {
        var tree = _world.Create();
        _world.Set(tree, new Position(x * 1000, 0));
        _world.Set(tree, new Tree(TreeKind.Broadleaf, size, 0));
        return tree;
    }

    private (int[] Gone, int[] New) Look()
    {
        var (gone, added) = _changes.Look(_world);
        return ([.. gone.Select(tree => tree.Id)], [.. added.Select(tree => tree.Id)]);
    }

    [Fact]
    public void AllTreesAreNewAtFirstAndNoneLater()
    {
        var (one, two) = (Plant(1), Plant(2));

        Assert.Equal([one.Id, two.Id], Look().New);
        Assert.Equal(([], []), Look());
        Assert.Equal([one.Id, two.Id], _changes.Trees.Select(tree => tree.Id));
    }

    [Fact]
    public void OnlyTheTreeThatFellIsGone()
    {
        var (one, two, three) = (Plant(1), Plant(2), Plant(3));
        Look();

        _world.Remove<Tree>(two);

        var (gone, added) = Look();
        Assert.Equal([two.Id], gone);
        Assert.Empty(added);
        Assert.Equal([one.Id, three.Id], _changes.Trees.Select(tree => tree.Id));
    }

    [Fact]
    public void ATreeWithAnotherSizeIsGoneAndNew()
    {
        var tree = Plant(1);
        Look();

        _world.Set(tree, new Tree(TreeKind.Broadleaf, 700, 0));

        var (gone, added) = Look();
        Assert.Equal([tree.Id], gone);
        Assert.Equal([tree.Id], added);
        Assert.Equal(0.7f, _changes.Trees[0].Size);
    }
}
