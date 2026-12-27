using Godot;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Draws the bushes, the high grass and the small stones that people gather. It shows how much each one still gives: a part
/// goes away with each unit, and the next harvest grows slowly.
/// </summary>
internal sealed partial class WildView(SimWorld world, Relief relief, ForestView forest, DetailWatch watch, Material plants, Material nearTree, Material stone) : Node3D
{
    /// <summary>The green ground around a source where no other plant stands, in metres.</summary>
    public const float Room = 1.1f;

    // Metres to the end of each detail.
    private const float SmallEnd = 80;
    private const float BerryChange = 45;
    private const float BerryEnd = 140;
    private const float BushEnd = 220;

    // What grows is too slow for the eye, so it does not need each tick.
    private const int TicksBetweenLooks = 20;

    // The seconds until the picture of a full source is empty.
    private const float Seconds = 1.6f;

    // A small oak looks like a wild apple tree: a round crown that gets golden in autumn.
    private const TreeShape FruitShape = TreeShape.Oak;

    private static readonly Color Unripe = new("b9c96a", 0);
    private static readonly Color Berry = new("c42645", 0);
    private static readonly Color Apple = new("d8432c", 0);

    private readonly Dictionary<WildType, (DetailShape[][] Shapes, float[] Limits)[]> _shapes = [];
    private readonly Dictionary<WildType, Group> _groups = [];
    private (long, long) _seen = (-1, -1);

    public WildView()
        : this(null!, null!, null!, null!, null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        DetailShape[][] Large(Mesh mesh) => [[new(mesh, plants, Shadow: GeometryInstance3D.ShadowCastingSetting.On)], []];

        // The shadow of thin stalks is hard to see from far, and it costs as much as the stalks.
        DetailShape[][] Stalks(Mesh mesh) => [Large(mesh)[0], [new(mesh, plants)], []];
        DetailShape[][] Small(Mesh mesh, Material paint) => [[new(mesh, paint)], []];
        DetailShape[][] Fruit(Mesh near, Mesh far, Material paint) => [[new(near, paint)], [new(far, plants)], []];
        (DetailShape[][], float[])[] Parts(WildType type, Func<int, int, DetailShape[][]> make, params float[] limits) =>
            [.. Enumerable.Range(0, WildMeshes.Parts(type)).Select(part => (make(part, WildMeshes.Parts(type)), limits))];

        var bush = WildMeshes.Bush();
        var tree = (ArrayMesh)forest.ShapesOf(FruitShape, 0)[0].Mesh;
        _shapes[WildType.BerryBush] = [([[new(WildMeshes.LeafyBush(), plants, Shadow: GeometryInstance3D.ShadowCastingSetting.On)], .. Large(bush.Build())], [BerryChange, BushEnd]),
            .. Parts(WildType.BerryBush, (part, parts) => Fruit(WildMeshes.Berries(bush, part, parts, false), WildMeshes.Berries(bush, part, parts, true), plants), BerryChange, BerryEnd)];
        _shapes[WildType.FruitTree] = Parts(WildType.FruitTree, (part, parts) => Fruit(WildMeshes.Apples(tree, part, parts, false), WildMeshes.Apples(tree, part, parts, true), nearTree), BerryChange, BerryEnd);
        _shapes[WildType.Greens] = [(Small(WildMeshes.Nest(), plants), [SmallEnd]), .. Parts(WildType.Greens, (part, parts) => Small(WildMeshes.Greens(part, parts), plants), SmallEnd)];
        _shapes[WildType.HighGrass] = [(Small(WildMeshes.Stubble(false), plants), [SmallEnd]), .. Parts(WildType.HighGrass, (part, parts) => Stalks(WildMeshes.Grass(part, parts)), BerryChange, BerryEnd)];
        _shapes[WildType.Reeds] = [(Small(WildMeshes.Stubble(true), plants), [SmallEnd]), .. Parts(WildType.Reeds, (part, parts) => Stalks(WildMeshes.Reeds(part, parts)), BerryChange, BerryEnd)];
        _shapes[WildType.LooseStones] = Parts(WildType.LooseStones, (part, parts) => Small(WildMeshes.Stones(part, parts), stone), BerryEnd);
    }

    public override void _Process(double delta)
    {
        var now = (world.Revision<Wild>(), world.Now / TicksBetweenLooks);
        if (now != _seen)
        {
            var isFirst = _seen.Item1 < 0;
            _seen = now;
            Look(isFirst);
        }
        foreach (var (type, group) in _groups)
        {
            for (var i = 0; i < group.Ids.Length; i++)
            {
                if (group.Shown[i] != group.Goal[i])
                {
                    group.Shown[i] = Mathf.MoveToward(group.Shown[i], group.Goal[i], (float)delta / Seconds);
                    Change(type, group, i);
                }
            }
        }
    }

    // A source that somebody emptied for ever keeps its last stones for a moment in no picture: the hands have them.
    private void Look(bool isFirst)
    {
        var now = world.All<Wild>().ToLookup(item => item.Component.Type);
        foreach (var type in _shapes.Keys)
        {
            var some = now[type].ToArray();
            var known = _groups.GetValueOrDefault(type);
            var isNew = known is null ? some.Length > 0 : !known.Ids.SequenceEqual(some.Select(item => item.Entity.Id));
            if (isNew)
            {
                known = Make(type, some, known);
            }
            for (var i = 0; i < some.Length; i++)
            {
                var (goal, isRipe) = (WildRules.Fullness(some[i].Component, world.Now) / 1000f, WildRules.Left(some[i].Component, world.Now) > 0);
                if (!isNew && goal == known!.Goal[i] && isRipe == known.IsRipe[i])
                {
                    // One pick changes one source. The others need no new upload to the card.
                    continue;
                }
                (known!.Goal[i], known.IsRipe[i]) = (goal, isRipe);
                if (isFirst || known.Shown[i] < 0)
                {
                    known.Shown[i] = known.Goal[i];
                }
                Change(type, known, i);
            }
        }
    }

    private Group? Make(WildType type, (Entity Entity, Wild Component)[] some, Group? old)
    {
        foreach (var part in old?.Parts ?? [])
        {
            part.QueueFree();
        }
        _groups.Remove(type);
        if (some.Length == 0)
        {
            return null;
        }
        Copy[] full = [.. some.Select(item => CopyOf(item.Entity, item.Component))];
        DetailCopies[] parts = [.. _shapes[type].Select(shape => new DetailCopies(watch, full, shape.Shapes, shape.Limits, shape.Shapes[0][0].Mesh))];
        for (var i = 0; i < parts.Length && old is not null; i++)
        {
            parts[i].Keep(old.Parts[i]);
        }
        if (type == WildType.FruitTree)
        {
            parts = [.. parts, .. forest.Copies(FruitShape, full)];
        }
        Array.ForEach(parts, part => AddChild(part));

        // The sources that stay go on as they are.
        var before = old?.Ids.Zip(old.Shown).ToDictionary(item => item.First, item => item.Second) ?? [];
        float[] shown = [.. some.Select(item => before.GetValueOrDefault(item.Entity.Id, -1))];
        return _groups[type] = new([.. some.Select(item => item.Entity.Id)], full, parts, shown, new float[some.Length], new bool[some.Length]);
    }

    private void Change(WildType type, Group group, int source)
    {
        var parts = WildMeshes.Parts(type);
        var (full, first) = (group.Full[source], _shapes[type].Length - parts);
        for (var part = 0; part < parts; part++)
        {
            // Fruits come at all places at once and get their color later. The hands take one part after the other.
            var isGrowing = !group.IsRipe[source] && group.Shown[source] <= group.Goal[source];
            var there = isGrowing ? group.Shown[source] : Mathf.Clamp((group.Shown[source] * parts) - part, 0, 1);
            group.Parts[first + part].Change(source, Of(type, full, there, isGrowing ? group.Shown[source] : 1));
        }
    }

    private static Copy Of(WildType type, Copy full, float there, float ripe) => type switch
    {
        // A small fruit is still between the leaves. It comes out of them while it grows.
        WildType.BerryBush => full with { Size = full.Size * (ripe < 1 ? Comes(ripe, 0.9f) : there), Tint = Unripe.Lerp(Berry, Mathf.SmoothStep(0.55f, 1, ripe)) },
        WildType.FruitTree => full with { Size = full.Size * (ripe < 1 ? Comes(ripe, 0.95f) : there), Tint = Unripe.Lerp(Apple, Mathf.SmoothStep(0.55f, 1, ripe)) },
        WildType.HighGrass or WildType.Reeds => full with { Size = new Vector3(Mathf.Lerp(0.7f, 1, there), there, Mathf.Lerp(0.7f, 1, there)) * full.Size * (there > 0 ? 1 : 0) },
        _ => full with { Size = full.Size * there },
    };

    private static float Comes(float ripe, float first) => ripe < 0.02f ? 0 : Mathf.Lerp(first, 1, ripe);

    private Copy CopyOf(Entity source, Wild wild)
    {
        var place = world.Get<Position>(source);
        var (x, z, size) = (place.X / 1000f, place.Z / 1000f, wild.SizePermille / 1000f);
        float Any(int layer) => SoftNoise.Hash(Mathf.FloorToInt(x * 5), Mathf.FloorToInt(z * 5), layer);
        if (wild.Type == WildType.FruitTree)
        {
            return forest.CopyOf(new(source.Id, x, z, FruitShape, size * 0.55f, Any(440) * Mathf.Tau));
        }
        var tint = wild.Type == WildType.LooseStones ? Colors.White : Undergrowth.Green(Any(441), Any(442), Any(443));
        return new(new(x, relief.HeightAt(x, z), z), Any(440) * Mathf.Tau, Vector3.One * size, tint);
    }

    /// <param name="Ids">The sources.</param>
    /// <param name="Full">Each one with all its goods.</param>
    /// <param name="Parts">What stays, and then the parts with the goods. A tree comes last.</param>
    /// <param name="Shown">How full the picture is, from 0 to 1. It is below 0 before the first picture.</param>
    /// <param name="Goal">How full the source is by the rules.</param>
    /// <param name="IsRipe">Somebody can take from it now.</param>
    private sealed record Group(int[] Ids, Copy[] Full, DetailCopies[] Parts, float[] Shown, float[] Goal, bool[] IsRipe);
}
