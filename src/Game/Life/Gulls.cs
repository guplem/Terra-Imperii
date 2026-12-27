using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Life;

/// <summary>Gulls that make slow circles over the coast by day.</summary>
internal sealed partial class Gulls : Node3D
{
    private const int Count = 8;
    private readonly Surroundings _around;
    private readonly Creatures _gulls;
    private Vector3 _middle = new(0, -100, 0);
    private Vector3 _goal;
    private float _shown;
    private float _look;
    private float _call = 3;
    private float _time;
    private bool _hasCoast;

    public Gulls(Surroundings around)
    {
        _around = around;
        _gulls = new Creatures(SmallBirds.Paint(around.Land, BirdKind.Gull), BirdShape.Build(BirdKind.Gull), Count);
        AddChild(_gulls);
    }

    /// <summary>They circle around this place.</summary>
    public Vector2 Middle => Surroundings.Flat(_middle);

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _time += step;
        _look -= step;
        if (_look < 0)
        {
            _look = _hasCoast ? 4 : 0.5f;
            FindCoast();
        }
        var wanted = _hasCoast ? 1 - Mathf.SmoothStep(0.4f, 0.9f, _around.Day.Night) : 0;
        if (_shown <= 0.01f)
        {
            _middle = _goal;
        }
        _shown = Mathf.MoveToward(_shown, wanted, step * 0.5f);
        _middle = _middle.MoveToward(_goal, step * 9);
        _gulls.Visible = _shown > 0;
        for (var i = 0; i < Count && _shown > 0; i++)
        {
            Fly(i);
        }
        _call -= step;
        if (_call < 0)
        {
            _call = _around.Any(6, 20);
            if (_shown > 0.6f)
            {
                Surroundings.PlayAt(Sound.Gull, _middle);
            }
        }
    }

    private void Fly(int index)
    {
        // Two turns with different speeds make a path that never looks like a wheel.
        Vector3 At(float time)
        {
            var side = index % 2 == 0 ? 1 : -1;
            var turn = (side * time * (0.34f + (index * 0.021f))) + (index * 2.1f);
            var wide = 13 + (index * 2.6f) + (5 * Mathf.Sin((time * 0.17f) + index));
            var drift = new Vector3(Mathf.Sin((time * 0.09f) + (index * 1.3f)), 0, Mathf.Cos((time * 0.07f) + index)) * 14;
            return _middle + drift + new Vector3(Mathf.Cos(turn) * wide, 11 + (index * 1.5f) + (2.5f * Mathf.Sin((time * 0.4f) + (index * 1.9f))), Mathf.Sin(turn) * wide);
        }
        var place = At(_time);
        var way = At(_time + 0.1f) - place;
        var next = At(_time + 0.5f) - At(_time + 0.4f);

        // It leans into its turn, as an airplane does.
        var turn = Surroundings.Flat(way).AngleTo(Surroundings.Flat(next)) / 0.4f;
        var lean = Mathf.Clamp(Mathf.Atan(turn * way.Length() * 10 / 9.8f), -0.9f, 0.9f);
        var beats = Mathf.SmoothStep(0.1f, 0.6f, Mathf.Sin((_time * 0.55f) + (index * 2.3f)));
        _gulls.Set(index, place, way, _shown, new((_time * 8) + index, 0.04f + (0.70f * beats)), -lean);
    }

    private void FindCoast()
    {
        var land = _around.Land;
        bool IsCoast(Vector2 at) => _around.IsSea(at, 0.4f) && land.DepthAt(at.X, at.Y) < 3;
        var found = _around.Find(_around.Focus, 0, 90, 60, IsCoast) ?? _around.Find(_around.Focus, 90, 330, 90, IsCoast);
        _hasCoast = found is not null;
        if (found is { } at && (_shown <= 0.01f || at.DistanceTo(Surroundings.Flat(_goal)) > 70))
        {
            _goal = new(at.X, 0, at.Y);
        }
    }
}
