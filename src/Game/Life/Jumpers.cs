using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Sim.Sight;

namespace Terra.Game.Life;

/// <summary>Fish that jump in the river, and dolphins that jump in the sea now and then.</summary>
internal sealed partial class Jumpers : Node3D
{
    private const int Dolphins = 4;
    private const float Gravity = 9.8f;

    private readonly Surroundings _around;
    private readonly Creatures _fish;
    private readonly Creatures _dolphins;
    private readonly Splashes _splashes = new();
    private readonly List<Jump> _jumps = [];
    private float _nextFish;
    private float _nextDolphins;

    public Jumpers(Surroundings around)
    {
        _around = around;
        _fish = new Creatures(Paint(Vector3.Right), SwimmerShape.Fish(), 1);
        _dolphins = new Creatures(Paint(Vector3.Up), SwimmerShape.Dolphin(), Dolphins);
        ShaderMaterial Paint(Vector3 beats)
        {
            var paint = around.Land.Paint("res://Life/swimmer.gdshader");
            paint.SetShaderParameter("beats", beats);
            return paint;
        }
        AddChild(_fish);
        AddChild(_dolphins);
        AddChild(_splashes);
        (_nextFish, _nextDolphins) = (around.Wait(6, 20), around.Wait(20, 60));
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _nextFish -= step;
        _nextDolphins -= step;
        if (_nextFish < 0)
        {
            _nextFish = _around.Wait(9, 28);
            StartFish();
        }
        if (_nextDolphins < 0)
        {
            _nextDolphins = _around.Hurry ? 7 : _around.Any(55, 130);
            StartDolphins();
        }
        foreach (var jump in _jumps)
        {
            Move(jump, step);
        }
        _jumps.RemoveAll(jump => jump.Time > jump.Length + 0.1f);
    }

    private void StartFish()
    {
        if (_jumps.Any(jump => jump.Animals == _fish) || _around.Find(_around.Focus, 0, 70, 60, _around.IsRiver) is not { } at)
        {
            return;
        }
        var way = _around.Around(Vector2.Zero, 0.6f, 1.1f);
        _jumps.Add(new(_fish, 0, new(at.X, _around.Land.SurfaceAt(at.X, at.Y), at.Y), new(way.X, 0, way.Y), 4.1f, 0.6f, Sound.SmallSplash));
    }

    // A group swims in one direction. Each dolphin jumps three times, a little after the one before.
    private void StartDolphins()
    {
        var near = _around.Focus + (_around.Ahead * 15);
        if (_around.Find(near, 0, _around.Hurry ? 25 : 130, 120, at => _around.IsSea(at, 3)) is not { } middle)
        {
            return;
        }
        // Across the view, so that the player sees them from the side.
        var way = new Vector2(-_around.Ahead.Y, _around.Ahead.X) * (_around.Any(2) == 0 ? 1 : -1);
        var start = middle - (way * 16);
        for (var i = 0; i < Dolphins; i++)
        {
            var side = new Vector2(-way.Y, way.X) * (i - 1.5f) * 1.8f;
            for (var hop = 0; hop < 3; hop++)
            {
                var at = start + side + (way * hop * 13);
                if (_around.IsSea(at, 1.5f) && _around.IsSea(at + (way * 6), 1.5f))
                {
                    _jumps.Add(new(_dolphins, i, new(at.X, 0, at.Y), new Vector3(way.X, 0, way.Y) * 6f, 7f, 3.1f, Sound.Splash) { Time = -(i * 0.45f) - (hop * 2.1f) });
                }
            }
        }
    }

    private void Move(Jump jump, float step)
    {
        var before = jump.Time;
        jump.Time += step;
        if (jump.Time < 0)
        {
            return;
        }
        if (before < 0 || before == 0)
        {
            Splash(jump, 0, 0.6f);
        }
        if (jump.Time >= jump.Length)
        {
            jump.Animals.Hide(jump.Index);
            if (before < jump.Length)
            {
                Splash(jump, jump.Length, 1);
            }
            return;
        }
        // It starts under the water, so that only its nose comes out first.
        var rise = (jump.Up * jump.Time) - (0.5f * Gravity * jump.Time * jump.Time);
        var way = jump.Way + new Vector3(0, jump.Up - (Gravity * jump.Time), 0);
        jump.Animals.Set(jump.Index, jump.From + (jump.Way * jump.Time) + new Vector3(0, rise - (jump.Size * 0.12f), 0), way, jump.Size, new(jump.Time * 9, 0.18f, 0.30f));
    }

    private void Splash(Jump jump, float time, float strength)
    {
        var place = jump.From + (jump.Way * time);
        // A ring on the empty paper would tell that there is water.
        if (SightView.At(Surroundings.Flat(place)) != View.Seen)
        {
            return;
        }
        _splashes.Add(place, jump.Size * 0.75f * strength);
        if (time > 0)
        {
            Surroundings.PlayAt(jump.Sound, place);
        }
    }

    private sealed record Jump(Creatures Animals, int Index, Vector3 From, Vector3 Way, float Up, float Size, Sound Sound)
    {
        public float Time { get; set; }

        public float Length => 2 * Up / Gravity;
    }
}
