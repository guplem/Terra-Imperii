using Godot;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Game.World;

namespace Terra.Game.Life;

/// <summary>
/// The small life of the world: birds, gulls, fish, dolphins, butterflies, fireflies and leaves. It is only for the eye. No rule
/// of play knows it. The deer, the wild pigs and the rabbits are in <see cref="WildHerdsView"/>, because people hunt them. `--life=now` makes every event come soon and near, for pictures.
/// </summary>
/// <param name="land">The land.</param>
/// <param name="day">The light.</param>
/// <param name="start">A fixed start of the chance, so that a benchmark sees the same animals each time.</param>
public sealed partial class WildLife(LandView land, DayLight day, int? start = null) : Node3D
{
    private readonly Surroundings _around = new(land, day, Arguments.Value("life") == "now", start);
    private SmallBirds? _birds;

    public WildLife()
        : this(null!, new())
    {
    }

    /// <summary>Something loud happened at a place, such as a tree that falls. The birds near it go away.</summary>
    public void Frighten(Vector3 place, float reach = 45)
    {
        _birds?.Frighten(place, reach);
    }

    /// <summary>The people build inside this outline. The animals go away and do not come back to it.</summary>
    public void LeaveTo(Vector2[] outline)
    {
        if (_around.Town.Take(outline))
        {
            var middle = outline.Aggregate((a, b) => a + b) / outline.Length;
            Frighten(new(middle.X, land.HeightAt(middle.X, middle.Y), middle.Y), 30);
        }
    }

    /// <summary>A building, a road or a field covers this place.</summary>
    public bool IsBuilt(Vector2 at) => _around.Town.Covers(at);

    /// <summary>The list of the people of each picture. The animals keep away from them.</summary>
    public void Watch(IReadOnlyList<PersonView> people) => _around.Town.People = people;

    /// <summary>Makes all animals. Another thread does it before they are in the scene.</summary>
    public WildLife Prepare()
    {
        _birds = new SmallBirds(_around);
        AddChild(_birds);
        AddChild(new Gulls(_around));
        AddChild(new Jumpers(_around));
        float Year() => day.Now.Year;
        float Low() => 1 - Mathf.SmoothStep(60, 130, _around.Eye.Y);
        AddChild(new Drifters(_around, "butterfly", Drifters.Butterfly(), 34, 60, () => Seasons.Bloom(Year()) * (1 - day.Night) * Low(), Flower));
        AddChild(new Drifters(_around, "firefly", Drifters.Dot, 170, 75, () => Mathf.SmoothStep(0.55f, 1, day.Night) * Seasons.Bloom(Year()) * Low(), Meadow));
        AddChild(new Drifters(_around, "leaf", Drifters.Leaf(), 170, 80, () => Mathf.SmoothStep(0.15f, 0.7f, Seasons.Autumn(Year())) * Low(), BareTree));
        AddChild(new Drifters(_around, "snowflake", Drifters.Dot, 420, 1e9f, () => Mathf.SmoothStep(0.55f, 1, Seasons.Winter(Year())) * 0.8f, () => null));
        return this;
    }

    public override void _Process(double delta) => _around.Look(GetViewport().GetCamera3D());

    private Vector3? Flower()
    {
        var flowers = land.FlowersNear(_around.Focus, 45).Take(400).ToList();
        return flowers.Count == 0 ? null : flowers[_around.Any(flowers.Count)];
    }

    // Fireflies like wet grass and the shade of trees.
    private Vector3? Meadow() =>
        _around.Find(_around.Focus, 0, 60, 6, at => land.DepthAt(at.X, at.Y) is < -0.3f and > -3.9f) is { } wet ? _around.OnGround(wet)
        : _around.Find(_around.Focus, 0, 55, 3, at => land.DepthAt(at.X, at.Y) < -0.3f) is { } dry ? _around.OnGround(dry)
        : null;

    private Vector3? BareTree()
    {
        for (var i = 0; i < 40 && land.Trees.Count > 0; i++)
        {
            var tree = land.Trees[_around.Any(land.Trees.Count)];
            if (tree.Shape is TreeShape.Oak or TreeShape.Ash && new Vector2(tree.X, tree.Z).DistanceTo(_around.Focus) < 65)
            {
                return new(tree.X, land.HeightAt(tree.X, tree.Z) + (tree.Top * 0.75f), tree.Z);
            }
        }
        return null;
    }
}
