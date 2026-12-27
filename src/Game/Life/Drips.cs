using Godot;
using Terra.Game.People;
using Terra.Game.World;

namespace Terra.Game.Life;

/// <summary>Drops that fall from a person who was just in the water.</summary>
internal sealed partial class Drips : MultiMeshInstance3D
{
    private const int Most = 120;
    private const float Gravity = 9.8f;

    // Drops in a second from one body whose clothes are full of water.
    private const float Rate = 16;

    // Below this, the clothes are only damp.
    private const float Damp = 0.86f;
    private const float Reach = 45;

    private readonly (Vector3 Place, float Speed, float Ground)[] _drops = new (Vector3, float, float)[Most];
    private readonly RandomNumberGenerator _chance = new() { Seed = 7 };
    private int _next;

    public Drips()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new SphereMesh { Radius = 0.011f, Height = 0.05f, RadialSegments = 5, Rings = 2 },
            InstanceCount = Most,
        };
        MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("cfe3ee"), Roughness = 0.2f };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -3000, Vector3.One * 6000);
        for (var i = 0; i < Most; i++)
        {
            _drops[i].Ground = float.MaxValue;
            Hide(i);
        }
    }

    /// <summary>Lets some drops fall from this person.</summary>
    public void From(PersonView person, Vector3 eye, float seconds)
    {
        var amount = (person.Wetness - Damp) / (1 - Damp);
        if (amount <= 0 || person.Place.DistanceSquaredTo(eye) > Reach * Reach || _chance.Randf() > amount * Rate * seconds)
        {
            return;
        }
        var (turn, tall) = (_chance.Randf() * Mathf.Tau, person.Look.Height);
        var high = Mathf.Min(person.WetTo, 1.35f) * _chance.RandfRange(0.35f, 0.95f) * tall / 1.7f;
        _drops[_next] = (person.Place + new Vector3(Mathf.Cos(turn) * 0.19f, high, Mathf.Sin(turn) * 0.19f), 0, person.Place.Y);
        _next = (_next + 1) % Most;
        Visible = true;
    }

    /// <param name="seconds">The time of this picture in the city. It is 0 in a pause.</param>
    public void Fall(float seconds)
    {
        if (!Visible)
        {
            return;
        }
        var some = false;
        for (var i = 0; i < Most; i++)
        {
            var (place, speed, ground) = _drops[i];
            if (ground == float.MaxValue)
            {
                continue;
            }
            speed += Gravity * seconds;
            place.Y -= speed * seconds;
            if (place.Y <= ground)
            {
                _drops[i].Ground = float.MaxValue;
                Hide(i);
                continue;
            }
            _drops[i] = (place, speed, ground);
            some = true;
            Multimesh.SetInstanceTransform(i, new(Basis.Identity, place));
        }
        Visible = some || WarmUp.IsOn;
    }

    private void Hide(int drop) => Multimesh.SetInstanceTransform(drop, new(Basis.FromScale(Vector3.One * 0.001f), new(0, -100, 0)));
}
