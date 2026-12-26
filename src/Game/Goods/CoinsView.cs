using Godot;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Money;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Goods;

/// <summary>The coins that move near the camera: one rises over a person who gets the pay, and one lies for a moment where a buyer put it.</summary>
internal sealed partial class CoinsView(SimWorld world, LandView land, Crowd crowd) : MultiMeshInstance3D
{
    private const int Most = 48;

    // In metres and in seconds. The coins are larger than real ones, or nobody would see them.
    private const float Reach = 70;
    private const float High = 2.1f;
    private const float Rise = 0.9f;
    private const float RiseSeconds = 1.6f;
    private const float Table = 0.95f;
    private const float BeforeBuyer = 0.55f;
    private const float LieSeconds = 3;
    private const float RiseSize = 1.5f;

    private readonly List<(Vector3 Place, bool IsPay, float Age)> _coins = [];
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

    /// <summary>Looks for new coins after each tick.</summary>
    public void Follow()
    {
        var eye = GetViewport().GetCamera3D().GlobalPosition;
        foreach (var (person, pay) in world.All<Pay>())
        {
            if (pay.At <= _last || _coins.Count >= Most || crowd.PlaceOf(person.Id) is not { } place || place.DistanceTo(eye) > Reach)
            {
                continue;
            }
            _coins.Add((pay.Coins > 0 ? place + (Vector3.Up * High) : OnTable(person, place), pay.Coins > 0, 0));
        }
        _last = world.Now;
    }

    public override void _Process(double delta)
    {
        for (var i = _coins.Count - 1; i >= 0; i--)
        {
            var coin = _coins[i] with { Age = _coins[i].Age + (float)delta };
            if (coin.Age > (coin.IsPay ? RiseSeconds : LieSeconds))
            {
                _coins.RemoveAt(i);
                continue;
            }
            _coins[i] = coin;
        }
        for (var i = 0; i < _coins.Count; i++)
        {
            Multimesh.SetInstanceTransform(i, At(_coins[i]));
        }
        Multimesh.VisibleInstanceCount = _coins.Count;
    }

    // A pay stands on its edge, turns and gets small at the end. A coin on a table lies still.
    private static Transform3D At((Vector3 Place, bool IsPay, float Age) coin)
    {
        if (!coin.IsPay)
        {
            return new(Basis.Identity, coin.Place);
        }
        var share = coin.Age / RiseSeconds;
        var size = RiseSize * Mathf.Min(1, Mathf.Min(share, 1 - share) * 6);
        var turned = new Basis(Vector3.Up, coin.Age * 5) * new Basis(Vector3.Right, Mathf.Pi / 2);
        return new(turned.Scaled(Vector3.One * Mathf.Max(0.01f, size)), coin.Place + (Vector3.Up * Rise * share));
    }

    // Between the buyer and the shelf.
    private Vector3 OnTable(Entity person, Vector3 place)
    {
        var ahead = Vector2.Zero;
        if (world.TryGet<Errand>(person, out var errand) && world.TryGet<Building>(new(errand.From != 0 ? errand.From : errand.To), out var shop))
        {
            var middle = shop.Middle;
            ahead = new Vector2((middle.X / 1000f) - place.X, (middle.Z / 1000f) - place.Z).Normalized() * BeforeBuyer;
        }
        return new(place.X + ahead.X, land.FloorAt(place.X, place.Z) + Table, place.Z + ahead.Y);
    }
}
