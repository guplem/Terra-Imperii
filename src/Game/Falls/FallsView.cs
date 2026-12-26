using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Moments;
using Terra.Game.World;
using Terra.Play.Falls;
using Terra.Play.Time;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using SimTree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Falls;

/// <summary>
/// Shows each tree that falls. The rules say when and to which side, so the picture follows the clock of the game: it stops
/// in a pause, and it is the same on each computer.
/// </summary>
internal sealed partial class FallsView(GameClock clock, LandView land, WildLife life, Paints paints) : Node3D
{
    private const int Most = 24;

    // Nobody sees a leaf from farther away.
    private const float Near = 90;
    private const int MostDetail = 3;
    private const int LeavesOfTree = 90;

    private readonly Dictionary<int, Shown> _shown = [];
    private readonly Dictionary<TreeShape, (Mesh Butt, CrownForm Crown)> _forms = [];
    private readonly RandomNumberGenerator _random = new();
    private FallDebris _debris = null!;
    private ShaderMaterial _logs = null!;

    public FallsView()
        : this(null!, null!, null!, null!)
    {
    }

    /// <summary>Makes the forms of the wood. Another thread does it before the view is in the scene.</summary>
    public FallsView Prepare()
    {
        AddChild(_debris = new FallDebris());
        foreach (var shape in Enum.GetValues<TreeShape>())
        {
            _forms[shape] = (StumpMeshes.Butt(shape), CrownForm.Of(shape));
        }
        var paint = land.Paint("res://Falls/falling_tree.gdshader");
        _logs = paints.Make("res://Falls/trunk_log.gdshader");
        AddChild(new WarmUp(
            Scatter.Make(_forms[TreeShape.Oak].Butt, paint, [new(Vector3.Zero, 0, Vector3.One, Colors.White)], GeometryInstance3D.ShadowCastingSetting.On),
            new MeshInstance3D { Mesh = GoodLooks.Wood.Mesh, MaterialOverride = _logs }));
        return this;
    }

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        foreach (var (entity, falling) in world.All<Falling>())
        {
            if (!_shown.ContainsKey(entity.Id) && _shown.Count < Most)
            {
                Begin(entity, world.Get<Stump>(entity), falling);
            }
        }
        var ticks = clock.Before.Now + ((world.Now - clock.Before.Now) * (double)clock.Blend);
        foreach (var (id, shown) in _shown.ToList())
        {
            var now = (float)((ticks - shown.Since) / Terra.Sim.Core.World.TicksPerSecond);
            if (now >= TreeFall.Ends)
            {
                shown.Tree.QueueFree();
                shown.Logs.QueueFree();
                _shown.Remove(id);
                continue;
            }
            shown.Tree.Show(now, land.Winter());
            if (now >= TreeFall.Bare && !shown.Logs.HasPlaces)
            {
                var (places, isOnOthers) = PlacesOf(new(id));
                shown.Logs.GoTo(places, isOnOthers);
            }
            shown.Logs.Show(now);
            Follow(shown, now);
        }
        _debris.Move(clock.IsPaused ? 0 : (float)delta * Math.Min(clock.Speed, 3));
    }

    private void Begin(Entity entity, Stump stump, Falling falling)
    {
        var tree = PlantedTrees.Of(clock.Shown, entity, new SimTree(stump.Kind, stump.SizePermille, stump.Turn));
        var place = new Vector3(tree.X, land.HeightAt(tree.X, tree.Z), tree.Z);
        var far = GetViewport().GetCamera3D()?.GlobalPosition.DistanceTo(place) ?? 0;
        var (butt, crown) = _forms[tree.Shape];
        var node = new FallingTree(tree, new(falling.AlongX, falling.AlongZ), land, Math.Min(land.Forest.DetailOf(tree, far), MostDetail), butt, crown, Fells.Lengths(Fells.Logs(stump)));
        AddChild(node);
        var logs = new TrunkLogs(node, Fells.Logs(stump), land, _logs);
        AddChild(logs);
        _shown[entity.Id] = new(node, logs, stump.Since) { IsNear = far < Near };
        if (clock.Shown.Now - stump.Since < Terra.Sim.Core.World.TicksPerSecond)
        {
            Moments.Moments.Show(Moment.TreeFalls, place);
        }
    }

    private void Follow(Shown shown, float now)
    {
        var tree = shown.Tree;
        if (!shown.IsBroken && now >= TreeFall.Breaks)
        {
            shown.IsBroken = true;
            life.Frighten(tree.Position);
        }
        if (shown.IsNear && now is > 0.4f and < TreeFall.Lands)
        {
            // The crown shakes while the wood cracks, and the air takes more leaves in the fall.
            shown.Loose += (now < TreeFall.Breaks ? 5 * now / TreeFall.Breaks : 26) * (now - shown.Last);
            for (; shown.Loose >= 1; shown.Loose--)
            {
                Leaf(tree, Vector3.Zero, 0.4f);
            }
        }
        if (!shown.IsDown && now >= TreeFall.Lands)
        {
            shown.IsDown = true;

            // A loaded game can begin when the tree already lies.
            if (now < TreeFall.Lands + 1)
            {
                Moments.Moments.Show(Moment.TreeLands, tree.At((tree.Low + tree.High) / 2, Vector3.Zero));
                if (shown.IsNear)
                {
                    Land(tree);
                }
            }
        }
        if (shown.IsNear && now is > TreeFall.BranchesGo and < TreeFall.Bare)
        {
            // Leaves fly up from the branches that people cut.
            shown.Loose += 34 * (now - shown.Last);
            for (; shown.Loose >= 1; shown.Loose--)
            {
                Leaf(tree, Vector3.Up * _random.RandfRange(0.2f, 1.2f), 0.9f);
            }
        }
        foreach (var place in shown.IsNear ? shown.Logs.Arrived(shown.Last, now) : [])
        {
            // The ground answers a little to each log, low and along its whole length.
            Sounds.PlayAt(Sound.LogDown, place.Origin, -5);
            for (var i = 0; i < 5; i++)
            {
                var side = (place.Basis.X with { Y = 0 }).Normalized().Cross(i % 2 == 0 ? Vector3.Up : Vector3.Down);
                var at = (place * new Vector3(_random.RandfRange(-0.95f, 0.95f), 0, 0)) + (side * 0.12f);
                _debris.Puff(at, side * _random.RandfRange(0.3f, 0.7f), _random.RandfRange(0.4f, 0.75f), 0.2f, 0.7f);
            }
        }
        shown.Last = now;
    }

    // The crown throws its leaves up, and the dust goes away to both sides of the trunk.
    private void Land(FallingTree tree)
    {
        for (var i = 0; i < LeavesOfTree; i++)
        {
            Leaf(tree, Vector3.Up * _random.RandfRange(0.8f, 3.6f), 2.2f);
        }
        const int clouds = 18;
        var side = new Vector3(-tree.Along.Y, 0, tree.Along.X);
        for (var i = 0; i < clouds; i++)
        {
            var share = (i + _random.Randf()) / clouds;
            var at = tree.At(Mathf.Lerp(1.5f, tree.High, share), Vector3.Zero);
            var way = side * (i % 2 == 0 ? 1 : -1) * _random.RandfRange(0.9f, 2.4f);
            var isCrown = share * tree.High > tree.Low;
            at += way.Normalized() * (isCrown ? tree.Wide * 0.5f : 0.4f);
            at.Y = land.HeightAt(at.X, at.Z) + 0.35f;
            _debris.Puff(at, way + (new Vector3(tree.Along.X, 0, tree.Along.Y) * share), isCrown ? 3.4f : 2, isCrown ? 0.5f : 0.38f);
        }
    }

    // The places that the logs get in the pile of the rules. They can also join an older pile.
    private (Transform3D[] Places, bool IsOnOthers) PlacesOf(Entity entity)
    {
        var world = clock.Shown;
        if (!world.TryGet<Falling>(entity, out var falling))
        {
            // The game went on so fast that the pile already lies there.
            return ([], false);
        }
        var at = Fells.PilePlace(world, entity);
        var (laid, before) = ((Laid?)new Laid(falling.AlongX, falling.AlongZ), 0);
        if (Piles.Find(world, at, Good.Wood, falling.City) is { } old)
        {
            (at, before, laid) = (world.Get<Position>(old), world.Get<Pile>(old).Amount, world.Has<Laid>(old) ? world.Get<Laid>(old) : null);
        }
        return ([.. LoosePiles.Units(GoodLooks.Wood, before + Fells.Logs(world.Get<Stump>(entity)), at, laid, land.FloorAt).Skip(before)], before > 0);
    }

    private void Leaf(FallingTree tree, Vector3 up, float wide)
    {
        var winter = land.Winter();
        var isBare = BareTrees.Is(tree.Tree.Shape);
        if (isBare && _random.Randf() < winter * 1.2f)
        {
            return;
        }
        var turn = _random.RandfRange(0, Mathf.Tau);
        var out1 = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
        var share = _random.Randf();
        var place = tree.At(Mathf.Lerp(tree.Low, tree.High, share), out1 * tree.Wide * _random.RandfRange(0.3f, 0.9f) * (1 - (share * 0.5f)));
        var ground = land.HeightAt(place.X, place.Z);
        place.Y = Mathf.Max(place.Y, ground + 0.2f);
        _debris.Drop(place, up + (out1 * _random.RandfRange(0.1f, wide)), ground, ColorOf(tree.Tree.Shape, isBare ? land.Gilded() : 0));
    }

    private static Color ColorOf(TreeShape shape, float gold) => shape switch
    {
        TreeShape.Olive => new Color("8b9c68"),
        TreeShape.Fir or TreeShape.Cypress => new Color("3f6236"),
        TreeShape.StonePine => new Color("55803c"),
        TreeShape.Oak => new Color("5f8436"),
        _ => new Color("77993f"),
    } is var green ? green.Lerp(new Color("d9973a"), gold) : default;

    private sealed class Shown(FallingTree tree, TrunkLogs logs, long since)
    {
        public FallingTree Tree { get; } = tree;

        public TrunkLogs Logs { get; } = logs;

        public long Since { get; } = since;

        public bool IsNear { get; init; }

        public bool IsBroken { get; set; }

        public bool IsDown { get; set; }

        public float Last { get; set; }

        public float Loose { get; set; }
    }
}
