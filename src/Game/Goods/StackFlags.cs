using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Diplomacy;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Goods;

/// <summary>
/// A small flag of a neighbor beside each stack in our square that waits for them. So the player sees why nobody else takes these goods.
/// </summary>
internal sealed partial class StackFlags : Node3D
{
    private const float High = 1.5f;
    private const float Size = 0.62f;

    // From the goods to the stick, and from one stick to the next one.
    private const float Beside = 0.1f;
    private const float Apart = 0.42f;
    private static readonly Color Wood = new("7a5836");
    private static ArrayMesh? _stick;

    private readonly SimWorld _world = null!;
    private readonly CityView _city = null!;
    private readonly Paints _paints = null!;
    private readonly List<Banners> _cloths = [];
    private (long, long, long) _seen = (-1, -1, -1);
    private string _shape = "";
    private float _shown = 1;

    public StackFlags()
    {
    }

    public StackFlags(SimWorld world, CityView city, Paints paints) => (_world, _city, _paints) = (world, city, paints);

    public void Follow()
    {
        var now = (_world.Revision<Stock>(), _world.Revision<Deal>(), _world.Revision<Building>());
        if (now == _seen)
        {
            return;
        }
        _seen = now;
        var stacks = Stacked().ToArray();
        var shape = string.Join('|', stacks);
        if (shape == _shape)
        {
            return;
        }
        _shape = shape;
        _cloths.Clear();
        foreach (var child in GetChildren())
        {
            child.QueueFree();
        }
        foreach (var (square, good, neighbor, number, all) in stacks)
        {
            var view = _city.Views[square];
            var place = Foot(view, good, number - ((all - 1) / 2f));
            var flag = new Node3D { Position = place, Rotation = view.Rotation };
            flag.AddChild(new MeshInstance3D { Mesh = _stick ??= Stick(), MaterialOverride = _paints.Solid });
            var cloth = new Banners(NeighborNews.FlagOf(_world, neighbor), new(new Dictionary<string, Transform3D> { [$"{Banners.Place}1"] = Transform3D.Identity }, Transform3D.Identity), _paints)
            {
                Position = new(0, High - 0.05f, 0.05f),
                Scale = Vector3.One * Size,
            };
            cloth.Show(_shown);
            _cloths.Add(cloth);
            flag.AddChild(cloth);
            AddChild(flag);
        }
    }

    /// <summary>The cloth goes away softly far from the camera, with the goods.</summary>
    public void Show(float shown)
    {
        _shown = shown;
        foreach (var cloth in _cloths)
        {
            cloth.Show(shown);
        }
    }

    // Two neighbors can wait for the same good. Then two flags stand side by side.
    private IEnumerable<(int Square, Good Good, int Neighbor, int Number, int All)> Stacked()
    {
        foreach (var goods in Squares.Bundles(_world, Ownership.FirstCity).Where(bundle => bundle.Held > 0).GroupBy(bundle => bundle.Good))
        {
            int[] neighbors = [.. goods.Select(bundle => bundle.Neighbor).Distinct().Order()];
            foreach (var square in Squares.Of(_world, Ownership.FirstCity).Where(square => Storage.Held(_world, square, goods.Key) > 0 && _city.Views.ContainsKey(square.Id)))
            {
                foreach (var (neighbor, number) in neighbors.Select((neighbor, number) => (neighbor, number)))
                {
                    yield return (square.Id, goods.Key, neighbor, number, neighbors.Length);
                }
            }
        }
    }

    // The flag stands at the side of the stack that looks at the middle of the square, where the people pass.
    private static Vector3 Foot(BuildingView view, Good good, float along)
    {
        var shelf = view.Model.Stock.Of(good, false);
        var half = Stacks.Half(GoodLooks.Of(good, Civilization.Rome), shelf.Form);
        var sides = ((float[])[1, -1]).Select(side => shelf.Place * new Vector3(along * Apart, 0, side * (half.Y + Beside)));
        return view.Transform * (sides.MinBy(at => new Vector2(at.X, at.Z).Length()) with { Y = 0 });
    }

    private static ArrayMesh Stick()
    {
        var sculpt = new Sculpt();
        sculpt.Tube(new(0, -0.3f, 0), new(0.015f, High, 0), 0.026f, 0.018f, 6, Wood, Wood.Lightened(0.1f));
        return sculpt.Build();
    }
}
