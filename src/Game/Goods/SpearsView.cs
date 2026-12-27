using Godot;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Time;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;
using Terra.Sim.Work;

namespace Terra.Game.Goods;

/// <summary>
/// The spears that hunters threw: on their way, and in the grass until somebody fetches them. One that hits nothing stands in
/// the ground. One that hits falls beside the animal.
/// </summary>
internal sealed partial class SpearsView(GameClock clock, LandView land, Paints paints) : Node3D
{
    private const int Most = 48;

    // In metres: the hand at the throw, half a spear, and how deep the point goes into the ground.
    private const float Hand = 1.62f;
    private const float Half = 0.92f;
    private const float Deep = 0.13f;

    /// <summary>The way of the spear is so much higher in its middle, as a part of its length.</summary>
    private const float Arc = 0.075f;

    /// <summary>After a hit, it falls to the ground in so many ticks.</summary>
    private const float Drop = 6;

    /// <summary>A stone that fits in the hand, in metres.</summary>
    private const float Pebble = 0.045f;

    private readonly Dictionary<Good, MultiMesh> _many = [];
    private readonly MultiMesh _stones = new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        Mesh = new SphereMesh { Radius = Pebble, Height = Pebble * 1.6f, RadialSegments = 7, Rings = 4, Material = new StandardMaterial3D { AlbedoColor = new("8f887c"), Roughness = 1 } },
        InstanceCount = Most,
        VisibleInstanceCount = 0,
    };

    /// <summary>The spears whose throw the player heard, and those that landed.</summary>
    private readonly HashSet<int> _thrown = [];
    private readonly HashSet<int> _landed = [];

    public SpearsView()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        AddChild(new MultiMeshInstance3D { Multimesh = _stones, CustomAabb = new(Vector3.One * -5000, Vector3.One * 10000) });
        foreach (var good in GoodKinds.All.Where(good => ToolRules.UseOf(good) == ToolUse.Spear))
        {
            _many[good] = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = GoodLooks.Of(good, Civilization.Rome).Mesh, InstanceCount = Most, VisibleInstanceCount = 0 };
            AddChild(new MultiMeshInstance3D { Multimesh = _many[good], MaterialOverride = paints.Solid, CustomAabb = new(Vector3.One * -5000, Vector3.One * 10000) });
        }
    }

    public override void _ExitTree() => _stones.Dispose();

    public override void _Process(double delta)
    {
        Stones();
        var (world, counts) = (clock.Shown, _many.Keys.ToDictionary(good => good, _ => 0));
        foreach (var (entity, spear) in world.All<FlyingSpear>())
        {
            if (world.TryGet<Pile>(entity, out var pile) && counts.TryGetValue(pile.Good, out var count) && count < Most)
            {
                _many[pile.Good].SetInstanceTransform(count, At(entity, spear, world.Now + clock.Blend));
                counts[pile.Good] = count + 1;
            }
            Hear(entity.Id, spear, world.Now + clock.Blend);
        }
        _thrown.RemoveWhere(id => !world.Has<FlyingSpear>(new(id)) && !world.Has<FlyingStone>(new(id)));
        _landed.RemoveWhere(id => !world.Has<FlyingSpear>(new(id)));
        foreach (var (good, count) in counts)
        {
            _many[good].VisibleInstanceCount = count;
        }
    }

    private void Stones()
    {
        var (world, count) = (clock.Shown, 0);
        foreach (var (entity, stone) in world.All<FlyingStone>())
        {
            if (count == Most)
            {
                break;
            }
            var (from, goal) = (Metres(stone.From), Metres(world.Get<Position>(entity)));
            var share = Mathf.Clamp((float)(world.Now + clock.Blend - stone.Since) / Mathf.Max(1, stone.Lands - stone.Since), 0, 1);
            var rise = Vector3.Up * Arc * from.DistanceTo(goal) * 4 * share * (1 - share);
            _stones.SetInstanceTransform(count++, new(Basis.Identity, (Ground(from) + (Vector3.Up * Hand)).Lerp(Ground(goal) + (Vector3.Up * Pebble), share) + rise));
            if (_thrown.Add(entity.Id) && share < 1)
            {
                Sounds.PlayAt(Sound.Swing, Ground(from) + (Vector3.Up * Hand));
            }
        }
        _stones.VisibleInstanceCount = count;
    }

    // An old spear of a saved game is silent.
    private void Hear(int id, FlyingSpear spear, double now)
    {
        const int late = 8;
        if (_thrown.Add(id) && now < spear.Lands)
        {
            Sounds.PlayAt(Sound.Swing, Ground(Metres(spear.From)) + (Vector3.Up * Hand));
        }
        if (now >= spear.Lands && _landed.Add(id) && now < spear.Lands + late)
        {
            Sounds.PlayAt(spear.IsHit ? Sound.SackDown : Sound.Tool, Ground(Metres(clock.Shown.Get<Position>(new(id)))));
        }
    }

    private Transform3D At(Entity entity, FlyingSpear spear, double now)
    {
        var world = clock.Shown;
        var (lies, from) = (Metres(world.Get<Position>(entity)), Metres(spear.From));
        var prey = spear.IsHit ? world.All<Prey>().Where(item => item.Component.By == spear.By && item.Component.Falls == spear.Lands).Select(item => ((Vector2, float)?)(Metres(world.Get<Position>(item.Entity)), Sim.Herding.HerdKinds.Of(item.Component.Type).Wild!.IsSmall ? 0.1f : 0.65f)).FirstOrDefault() : null;
        var (goal, high) = prey ?? (lies, -Deep);
        var way = goal - from;
        var (length, ahead) = (Mathf.Max(way.Length(), 0.1f), way.Normalized());
        var start = Ground(from + (ahead * 1.3f)) + (Vector3.Up * Hand);
        var end = Ground(goal) + (Vector3.Up * high);
        var share = Mathf.Clamp((float)(now - spear.Since) / Mathf.Max(1, spear.Lands - spear.Since), 0, 1);

        // The point goes on an arc, and the pole follows it.
        var rise = Arc * length * 4;
        var point = start.Lerp(end, share) + (Vector3.Up * rise * share * (1 - share));
        var nose = ((end - start) + (Vector3.Up * rise * (1 - (2 * share)))).Normalized();
        var flying = Along(point - (nose * Half), nose);
        var since = (float)(now - spear.Lands) / Drop;
        if (!spear.IsHit || since <= 0)
        {
            return flying;
        }
        var beside = ahead.Rotated(0.6f);
        var (tail, tip) = (Ground(lies - (beside * Half)), Ground(lies + (beside * Half)));
        var lying = Along((tail + tip) / 2, (tip - tail).Normalized());
        return flying.InterpolateWith(lying, Mathf.SmoothStep(0, 1, Mathf.Min(1, since)));
    }

    // The mesh lies along X with its point at the end.
    private static Transform3D Along(Vector3 middle, Vector3 nose)
    {
        var side = nose.Cross(Vector3.Up).Normalized();
        return new(new Basis(nose, side.Cross(nose), side), middle);
    }

    private Vector3 Ground(Vector2 at) => new(at.X, land.FloorAt(at.X, at.Y), at.Y);

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
