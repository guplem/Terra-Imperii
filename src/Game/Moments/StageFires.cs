using Godot;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Pastimes;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Moments;

/// <summary>
/// The fires of the feasts of a new stage. The two logs from the store are cut in short pieces that lean on each other.
/// The fire grows, burns down with the wood, and leaves nothing. The wood is dry, so no smoke
/// hides the people. <see cref="Lamps.CityLamps"/> has its light.
/// </summary>
internal sealed partial class StageFires(SimWorld world, LandView land, Paints paints) : Node3D
{
    private const int Pieces = StageFeast.Logs * 3;

    // The shares of the wood that is burnt while the fire grows, and when it begins to go down.
    private const float Grown = 0.06f;
    private const float Sinks = 0.7f;

    private static readonly Lazy<ArrayMesh> Shape = new(Flames);
    private readonly Dictionary<int, (Node3D Fire, Node3D Flames)> _fires = [];

    public StageFires()
        : this(null!, null!, null!)
    {
    }

    /// <summary>The fires that the player can see now, with the city, the place and the power from 0 to 1.</summary>
    public static IEnumerable<(int City, Vector2 Place, float Power)> Seen(SimWorld world)
    {
        foreach (var (home, reached) in world.All<StageReached>())
        {
            var city = Ownership.Of(world, home);
            if (reached.Feast is { } place && StageFeast.Burns(world, city) && Sights.Of(world, Ownership.FirstCity, place) == View.Seen)
            {
                var burnt = StageFeast.Burnt(world, city) / 1000f;
                yield return (city, new(place.X / 1000f, place.Z / 1000f), Mathf.SmoothStep(0, Grown, burnt) * (1 - Mathf.SmoothStep(Sinks, 1, burnt)));
            }
        }
    }

    public override void _Ready() => AddChild(new WarmUp(new MeshInstance3D { Mesh = Shape.Value, MaterialOverride = paints.Fire }));

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        var seen = Seen(world).ToDictionary(fire => fire.City);
        foreach (var gone in _fires.Keys.Where(city => !seen.ContainsKey(city)).ToArray())
        {
            _fires[gone].Fire.QueueFree();
            _fires.Remove(gone);
        }
        foreach (var (city, (_, place, power)) in seen)
        {
            if (!_fires.TryGetValue(city, out var fire))
            {
                _fires[city] = fire = Make();
                AddChild(fire.Fire);
                fire.Fire.Position = new(place.X, land.SurfaceAt(place.X, place.Y), place.Y);
            }

            // The wood gets lower as it burns, and the ash is flat.
            var burnt = StageFeast.Burnt(world, city) / 1000f;
            fire.Fire.Scale = new(1, 1 - (0.75f * burnt), 1);
            fire.Flames.Scale = new Vector3(0.7f + (0.3f * power), power / fire.Fire.Scale.Y, 0.7f + (0.3f * power)).Max(Vector3.One * 0.01f);
        }
    }

    private (Node3D Fire, Node3D Flames) Make()
    {
        var fire = new Node3D();
        for (var i = 0; i < Pieces; i++)
        {
            // The foot of each piece is outside, and all heads meet over the middle.
            var around = new Basis(Vector3.Up, (Mathf.Tau * i / Pieces) + (i % 2 * 0.22f));
            var lean = new Basis(Vector3.Back, Mathf.DegToRad(47 + (i % 3 * 5))) * Basis.FromScale(new(0.36f, 0.62f, 0.62f));
            fire.AddChild(new MeshInstance3D { Mesh = GoodLooks.Wood.Mesh, MaterialOverride = paints.Solid, Transform = new(around * lean, around * new Vector3(-0.3f, 0.2f, 0)) });
        }
        var flames = new MeshInstance3D { Mesh = Shape.Value, MaterialOverride = paints.Fire, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        fire.AddChild(flames);
        return (fire, flames);
    }

    // Tongues of fire: round at the foot, thin at the end, and each one bends in its own way.
    private static ArrayMesh Flames()
    {
        const int Steps = 7;
        var sculpt = new Sculpt();
        var (hot, warm, end) = (new Color("ffd777"), new Color("ff9a35"), new Color("e8561f"));
        (float Way, float Far, float High, float Wide)[] tongues =
            [(0, 0.04f, 1.6f, 0.19f), (0.4f, 0.24f, 1.15f, 0.14f), (1.5f, 0.27f, 0.8f, 0.12f), (2.6f, 0.23f, 1.3f, 0.14f), (3.8f, 0.28f, 0.7f, 0.12f), (4.7f, 0.25f, 1.0f, 0.13f), (5.6f, 0.3f, 0.55f, 0.11f)];
        foreach (var (way, far, high, wide) in tongues)
        {
            Vector3 At(float t) => new(
                (Mathf.Cos(way) * far * (1 - (0.35f * t))) + (Mathf.Sin((t * 3.4f) + way) * 0.1f * t), 0.08f + (high * t),
                (Mathf.Sin(way) * far * (1 - (0.35f * t))) + (Mathf.Cos((t * 2.9f) + (way * 2)) * 0.1f * t));
            float Radius(float t) => wide * Mathf.Pow(1 - t, 0.8f) * (0.55f + (1.35f * Mathf.Sqrt(t) * (1 - (0.5f * t)))) + 0.002f;
            Color Tone(float t) => t < 0.45f ? hot.Lerp(warm, t / 0.45f) : warm.Lerp(end, (t - 0.45f) / 0.55f);
            for (var i = 0; i < Steps; i++)
            {
                var (from, to) = (i / (float)Steps, (i + 1) / (float)Steps);
                sculpt.Tube(At(from), At(to), Radius(from), Radius(to), 9, Tone(from), Tone(to));
            }
        }
        return sculpt.Build();
    }
}
