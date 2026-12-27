using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Graves;

/// <summary>Draws the graves. A new one comes softly, and then it is one of the many copies of its graveyard.</summary>
internal sealed partial class GraveView(SimWorld world, LandView land, Paints paints) : Node3D
{
    // The time in which a new grave comes, in ticks: three seconds.
    private const int Coming = 3 * SimWorld.TicksPerSecond;

    // The distances of the simple shape and of nothing, in metres. A stone is smaller than a pixel then.
    private const float Near = 45;
    private const float Farthest = 900;

    private const float Half = 0.62f;
    private const float MostSunk = 0.2f;

    private readonly Dictionary<(int Yard, Civilization Builders), (int Mark, Node3D Node)> _yards = [];
    private readonly Dictionary<int, Node3D> _coming = [];
    private long _seen = -1;

    /// <summary>The grass and the flowers leave this ground.</summary>
    public event Action<Vector2[]>? Covered;

    public void Follow()
    {
        if (_seen == world.Revision<Grave>() && _coming.Count == 0)
        {
            return;
        }
        _seen = world.Revision<Grave>();
        var graves = world.All<Grave>().Where(item => item.Component.IsLaid && world.Has<Position>(item.Entity)).ToList();
        foreach (var yard in graves.Where(item => !IsComing(item.Component)).GroupBy(item => (item.Component.Yard, item.Component.Builders)))
        {
            Show(yard.Key, [.. yard.Select(item => item.Entity)]);
        }
        foreach (var (entity, grave) in graves)
        {
            Come(entity, grave);
        }
    }

    private bool IsComing(Grave grave) => world.Now - grave.Laid < Coming;

    private void Show((int, Civilization Builders) key, Entity[] graves)
    {
        var mark = graves.Aggregate(0, (sum, grave) => HashCode.Combine(sum, grave.Id));
        if (_yards.TryGetValue(key, out var old))
        {
            if (old.Mark == mark)
            {
                return;
            }
            old.Node.QueueFree();
        }
        var model = GraveModel.Of(key.Builders);
        DetailShape Shape(Mesh mesh, bool hasShadow) =>
            new(mesh, paints.Solid, Shadow: hasShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
        var node = new DetailCopies(
            land.Watch, [.. graves.Select(grave => new Copy(PlaceOf(grave), 0, Vector3.One, Colors.White))],
            [[Shape(model.Mound, false), Shape(model.Stone, true)], [Shape(model.Far, true)], []], [Near, Farthest], model.Far);
        AddChild(node);
        _yards[key] = (mark, node);
        foreach (var grave in graves)
        {
            Clear(PlaceOf(grave));
        }
    }

    private void Come(Entity entity, Grave grave)
    {
        if (!IsComing(grave))
        {
            if (_coming.Remove(entity.Id, out var done))
            {
                done.QueueFree();
            }
            return;
        }
        if (!_coming.TryGetValue(entity.Id, out var node))
        {
            var model = GraveModel.Of(grave.Builders);
            _coming[entity.Id] = node = new Node3D { Position = PlaceOf(entity) };
            foreach (var mesh in (Mesh[])[model.Mound, model.Stone])
            {
                node.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paints.Fading });
            }
            AddChild(node);
            Clear(node.Position);
        }
        foreach (var part in node.GetChildren().OfType<MeshInstance3D>())
        {
            part.SetInstanceShaderParameter("shown", (world.Now - grave.Laid + 1f) / Coming);
        }
    }

    // A stone stands upright on a slope too, so the grave goes down until no corner is in the air.
    private Vector3 PlaceOf(Entity grave)
    {
        var at = world.Get<Position>(grave);
        var (x, z) = (at.X / 1000f, at.Z / 1000f);
        var middle = land.HeightAt(x, z);
        var lowest = Mathf.Min(
            Mathf.Min(land.HeightAt(x - Half, z - Half), land.HeightAt(x + Half, z - Half)),
            Mathf.Min(land.HeightAt(x - Half, z + Half), land.HeightAt(x + Half, z + Half)));
        return new(x, Mathf.Max(Mathf.Min(middle, lowest + 0.08f), middle - MostSunk), z);
    }

    private void Clear(Vector3 place)
    {
        var (x, z) = (place.X, place.Z);
        Covered?.Invoke([new(x - Half, z - Half), new(x + Half, z - Half), new(x + Half, z + Half), new(x - Half, z + Half)]);
    }
}
