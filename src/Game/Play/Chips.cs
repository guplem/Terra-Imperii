using Godot;
using Terra.Game.People;
using Terra.Game.World;

namespace Terra.Game.Play;

/// <summary>Small pieces of wood or stone that fly away at each blow of a tool near the camera.</summary>
internal sealed partial class Chips : MultiMeshInstance3D
{
    private const int Most = 96;
    private const int ForBlow = 8;
    private const float Seconds = 0.9f;
    private const float Farthest = 45;
    private const float Gravity = 9;

    private readonly Chip[] _chips = new Chip[Most];
    private readonly RandomNumberGenerator _random = new();
    private int _next;

    public override void _Ready()
    {
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = new BoxMesh { Size = new(0.05f, 0.012f, 0.03f) },
            InstanceCount = Most,
        };
        MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 1 };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = new Aabb(Vector3.One * -5000, Vector3.One * 10000);
        for (var i = 0; i < Most; i++)
        {
            Multimesh.SetInstanceTransform(i, new(Basis.FromScale(Vector3.Zero), Vector3.Zero));
        }
    }

    /// <summary>The chips start at the edge of the tool and fall to the ground.</summary>
    public void Fly(Blow blow, float ground)
    {
        if (GetViewport().GetCamera3D() is not { } camera || camera.GlobalPosition.DistanceTo(blow.Edge) > Farthest)
        {
            return;
        }
        var (color, count) = blow.Motion switch
        {
            Move.Chop => (new Color("d9b27a"), ForBlow),
            Move.DigStone => (new Color("b9b2a6"), ForBlow),
            Move.Shovel => (new Color("7a5a3c"), ForBlow),
            _ => (new Color("c49a63"), 3),
        };
        var front = new Vector3(Mathf.Sin(blow.Direction), 0, Mathf.Cos(blow.Direction));
        for (var i = 0; i < count; i++)
        {
            var away = -front.Rotated(Vector3.Up, (_random.Randf() < 0.5f ? -1 : 1) * _random.RandfRange(0.7f, 1.5f));
            _chips[_next] = new(
                blow.Edge,
                (away * _random.RandfRange(0.6f, 1.6f)) + (Vector3.Up * _random.RandfRange(1, 2.8f)),
                ground, _random.RandfRange(0.6f, 1.5f), _random.RandfRange(0, 9), 0.001f);
            Multimesh.SetInstanceColor(_next, color.Lightened(_random.RandfRange(-0.15f, 0.2f)));
            _next = (_next + 1) % Most;
        }
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        var some = false;
        for (var i = 0; i < Most; i++)
        {
            var chip = _chips[i];
            if (chip.Age <= 0)
            {
                continue;
            }
            var age = chip.Age + (float)delta;
            var place = chip.From + (chip.Speed * age) + (Vector3.Down * Gravity * age * age / 2);
            place.Y = Mathf.Max(place.Y, chip.Floor + 0.02f);
            var size = age >= Seconds ? 0 : chip.Size * Mathf.Min(1, (Seconds - age) * 5);
            Multimesh.SetInstanceTransform(i, new(Basis.FromEuler(new(chip.Turn + (age * 9), chip.Turn, age * 7)).Scaled(Vector3.One * size), place));
            _chips[i] = chip with { Age = age >= Seconds ? 0 : age };
            some = true;
        }

        // The card prepares the material in the first pictures, not at the first blow.
        Visible = some || WarmUp.IsOn;
    }

    private readonly record struct Chip(Vector3 From, Vector3 Speed, float Floor, float Size, float Turn, float Age);
}
