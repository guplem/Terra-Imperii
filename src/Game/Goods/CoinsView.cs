using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Goods;

/// <summary>The coins that move near the camera: one rises over a person who gets the pay, and one lies for a moment where a buyer put it.</summary>
internal sealed partial class CoinsView(SimWorld world, CityView city, Crowd crowd) : MultiMeshInstance3D
{
    private const int Most = 48;

    // In metres and in seconds. The coins are larger than real ones, or nobody would see them.
    private const float Reach = 70;
    private const float High = 2.1f;
    private const float Rise = 0.9f;
    private const float RiseSeconds = 2.2f;
    private const float OverTable = 0.03f;
    private const float BeforeBread = 0.36f;
    private const float LieSeconds = 3;
    private const float RiseSize = 2.2f;

    private readonly List<(int Person, Vector3 Place, bool IsPay, float Age)> _coins = [];
    private long _last = world?.Now ?? 0;

    public CoinsView()
        : this(null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.11f, Height = 0.025f, RadialSegments = 20, Rings = 0 },
            InstanceCount = Most,
            VisibleInstanceCount = 0,
        };
        MaterialOverride = new StandardMaterial3D { AlbedoColor = new("d9a441"), Metallic = 0.35f, Roughness = 0.4f, EmissionEnabled = true, Emission = new("6b4a12") };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
    }

    /// <summary>A coin moves on the screen now: a pay, or what a buyer put on a table.</summary>
    public bool Shows(bool isPay) => _coins.Any(coin => coin.IsPay == isPay && coin.Age < 0.5f && GetViewport().GetCamera3D().IsPositionInFrustum(coin.Place));

    /// <summary>Looks for new coins after each tick.</summary>
    public void Follow()
    {
        if (world.All<Pay>().Count == 0 || GetViewport().GetCamera3D() is not { } camera)
        {
            _last = world.Now;
            return;
        }
        var eye = camera.GlobalPosition;
        foreach (var (person, pay) in world.All<Pay>())
        {
            // The clock goes on after the rules, so a pay of this tick has the number of the last look.
            if (pay.At < _last || pay.Coins == 0 || _coins.Count >= Most || crowd.PlaceOf(person.Id) is not { } place || place.DistanceTo(eye) > Reach)
            {
                continue;
            }
            if ((pay.Coins > 0 ? place + (Vector3.Up * High) : OnTable(person)) is { } at)
            {
                _coins.Add((person.Id, at, pay.Coins > 0, 0));
            }
        }
        _last = world.Now;
    }

    public override void _Process(double delta)
    {
        if ((_coins.Count == 0 && Multimesh.VisibleInstanceCount == 0) || GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        for (var i = _coins.Count - 1; i >= 0; i--)
        {
            var coin = _coins[i] with { Age = _coins[i].Age + (float)delta };
            if (coin.Age > (coin.IsPay ? RiseSeconds : LieSeconds))
            {
                _coins.RemoveAt(i);
                continue;
            }
            // A pay goes with its person.
            _coins[i] = coin.IsPay && crowd.PlaceOf(coin.Person) is { } now ? coin with { Place = now + (Vector3.Up * High) } : coin;
        }
        var eye = camera.GlobalBasis;
        for (var i = 0; i < _coins.Count; i++)
        {
            Multimesh.SetInstanceTransform(i, At(_coins[i], eye));
        }
        Multimesh.VisibleInstanceCount = _coins.Count;
    }

    // A pay shows its face to the camera, swings a little and gets small at the end. A coin on a table lies still.
    private static Transform3D At((int Person, Vector3 Place, bool IsPay, float Age) coin, Basis eye)
    {
        if (!coin.IsPay)
        {
            return new(Basis.Identity, coin.Place);
        }
        var share = coin.Age / RiseSeconds;
        var size = RiseSize * Mathf.Min(1, Mathf.Min(share, 1 - share) * 6);
        var turned = eye * new Basis(Vector3.Up, 0.7f * Mathf.Sin(coin.Age * 5)) * new Basis(Vector3.Right, Mathf.Pi / 2);
        return new(turned.Scaled(Vector3.One * Mathf.Max(0.01f, size)), coin.Place + (Vector3.Up * Rise * share));
    }

    // Before the bread on the stall, or null for a place that has no table, such as a store.
    private Vector3? OnTable(Entity person)
    {
        if (!world.TryGet<Errand>(person, out var errand)
            || !city.Views.TryGetValue(errand.From != 0 ? errand.From : errand.To, out var shop) || shop.Building.Kind.Counter == 0 || !shop.Model.Stock.Has(Good.Bread))
        {
            return null;
        }
        var bread = (shop.Transform * shop.Model.Stock.Of(Good.Bread, false).Place).Origin;
        var middle = shop.Building.Middle;
        var front = (new Vector3(middle.X / 1000f, 0, middle.Z / 1000f) - bread) with { Y = 0 };
        return bread + (front.Normalized() * BeforeBread) + (Vector3.Up * OverTable);
    }
}
