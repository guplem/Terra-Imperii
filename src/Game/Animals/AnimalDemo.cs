using Godot;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Life;

namespace Terra.Game.Animals;

/// <summary>
/// A scene to look at the movements of the animals: `--animals=1` shows all, and `--animals=Walk,Eat` only some. Each
/// movement has one line with each kind. Those that go walk or run in a circle. They stand on the nearest
/// ground with no building, or at `--animals-at=30,-12`, in metres from the first village.
/// `--animals-kinds=Ewe,Ram,Lamb` shows other animals, and `--animals-bare=1` shows them without their wool.
/// </summary>
public sealed partial class AnimalDemo(LandView land, Vector2 center, string acts, Func<Vector2, bool> isBuilt) : Node3D
{
    private const float Apart = 2.6f;
    private static readonly string[] Kinds = (Arguments.Value("animals-kinds") ?? "Stag,Doe,Fawn").Split(',');
    private Act[] _acts = [];
    private readonly float _bare = Arguments.Value("animals-bare") is null ? 0 : 1;
    private Vector2 _middle;
    private HerdView? _herd;
    private double _time;

    public AnimalDemo()
        : this(null!, default, "1", _ => false)
    {
    }

    public override void _Ready()
    {
        _acts = [.. (acts == "1" ? Enum.GetValues<Act>() : acts.Split(',').Select(Enum.Parse<Act>)).Where(act => Kinds.All(kind => AnimalModel.Of(kind).Has(act)))];
        _herd = new HerdView(land, [.. _acts.SelectMany(_ => Kinds)]);
        AddChild(_herd);
        _middle = center;
        if (Arguments.Value("animals-at") is { } at)
        {
            var parts = at.Split(',').Select(part => float.Parse(part, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            _middle = center + new Vector2(parts[0], parts[1]);
        }
        _Process(0);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        if (!IsFree(_middle) && Arguments.Value("animals-at") is null)
        {
            // From the village outward, in rings.
            _middle = Enumerable.Range(1, 200).Select(i => center + (Vector2.Right.Rotated(i * 2.4f) * Mathf.Sqrt(i) * 6)).FirstOrDefault(IsFree, _middle);
        }
        for (var i = 0; i < _acts.Length * Kinds.Length; i++)
        {
            var (row, kind) = (i / Kinds.Length, i % Kinds.Length);
            var turn = _herd!.ModelOf(i).TurnOf(_acts[row]);
            var turns = (float)(_time / turn.Seconds) + (kind * 0.31f);
            var (at, heading) = (_middle + new Vector2((kind - 1) * Apart, row * Apart), Mathf.Pi / 2);
            if (turn.Stride > 0)
            {
                // All go around one circle, so the feet show if they slide.
                var wide = _acts[row] == Act.Walk ? 4f : 11;
                var angle = (turns * turn.Stride / wide) + (kind * 0.75f);
                at = _middle + (new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * wide);
                heading = angle + (Mathf.Pi / 2);
            }
            _herd.Set(i, new(new(at.X, land.HeightAt(at.X, at.Y), at.Y), heading, 1, 1, _acts[row], Mathf.PosMod(turns, 1), 0, 0, 0, _bare));
        }
    }

    private bool IsFree(Vector2 middle)
    {
        for (var i = 0; i < 49; i++)
        {
            var at = middle + (new Vector2((i % 7) - 3, (i / 7) - 3) * 4);
            if (isBuilt(at) || land.DepthAt(at.X, at.Y) > -0.3f)
            {
                return false;
            }
        }
        return true;
    }
}
