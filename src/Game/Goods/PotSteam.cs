using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Goods;

/// <summary>Steam over each pot with a hot supper. The whole city is one draw call, and only an open room shows it.</summary>
internal sealed partial class PotSteam : MultiMeshInstance3D
{
    private const int Puffs = 6;
    private const int TicksBetweenLooks = 10;

    // From the feet of the pot to the stew in it.
    private const float Rim = 0.58f;

    private readonly SimWorld _world;
    private readonly CityView _city;
    private int[] _homes = [];
    private long _lookedAt = -TicksBetweenLooks;

    public PotSteam()
        : this(null!, null!)
    {
    }

    public PotSteam(SimWorld world, CityView city)
    {
        (_world, _city) = (world, city);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One },
        };
        MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Goods/steam.gdshader") };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
    }

    public void Follow(HashSet<int> pots)
    {
        if (_world.Now - _lookedAt < TicksBetweenLooks)
        {
            return;
        }
        _lookedAt = _world.Now;
        int[] homes = [.. _world.All<Supper>().Where(item => Supper.IsHot(_world, item.Entity)).Select(item => item.Entity.Id).Concat(pots).Distinct().Where(_city.Views.ContainsKey).Order()];
        if (homes.SequenceEqual(_homes))
        {
            return;
        }
        _homes = homes;
        Multimesh.InstanceCount = homes.Length * Puffs;
        for (var i = 0; i < homes.Length * Puffs; i++)
        {
            var view = _city.Views[homes[i / Puffs]];
            Multimesh.SetInstanceTransform(i, new(Basis.Identity, view.Transform * (view.Model.Stock.Of(Good.Stew, false).Place.Origin + (Vector3.Up * Rim))));
            Multimesh.SetInstanceCustomData(i, new((i % Puffs) / (float)Puffs, view.Transform.Origin.X * 0.37f % 1, 0, 0));
        }
    }
}
