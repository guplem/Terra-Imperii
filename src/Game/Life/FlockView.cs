using Godot;
using Terra.Game.Animals;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Herding;
using Terra.Play.Life;
using Terra.Play.Time;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Flat = System.Numerics.Vector2;
using Plan = System.Numerics.Matrix3x2;

namespace Terra.Game.Life;

/// <summary>Draws the sheep of each sheepfold. The rules give the middle of a flock, and `Herd` the place of each sheep.</summary>
internal sealed partial class FlockView(GameClock clock, LandView land, CityView city) : Node3D
{
    // From this speed in metres of a second a sheep runs, and it walks again when it is slower than the second number.
    private const float Runs = 2.7f;
    private const float Walks = 2;

    /// <summary>The models of a flock.</summary>
    public static readonly string[] Kinds = ["Ram", "Ewe", "Lamb"];

    private readonly UsedGround _ground = new();
    private readonly Dictionary<int, Group> _groups = [];

    /// <summary>The first sheepfold of a city must not stop the picture, so the models come with the game.</summary>
    public override void _Ready()
    {
        foreach (var name in Kinds)
        {
            _ = AnimalModel.Of(name);
        }
    }

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        foreach (var gone in _groups.Keys.Where(id => !world.Has<Flock>(new(id))).ToList())
        {
            _groups[gone].Shapes.QueueFree();
            _groups.Remove(gone);
        }
        var step = clock.IsPaused ? 0 : (float)delta * clock.Speed;
        foreach (var (fold, flock) in world.All<Flock>())
        {
            if (city.Views.GetValueOrDefault(fold.Id) is { } view)
            {
                Show(fold, flock, view, step);
            }
        }
    }

    private void Show(Entity fold, Flock flock, BuildingView view, float step)
    {
        _ground.Follow(clock.Shown);
        if (!_groups.TryGetValue(fold.Id, out var group))
        {
            var (pen, floor) = (PenOf(view.Transform, view.Model.Fit, view.Model.Ground.Size), view.Position.Y);
            var shapes = new HerdView(land, [.. Enumerable.Range(0, flock.Count).Select(KindOf)], (x, z) => pen.Covers(new(x, z)) ? Mathf.Max(land.FloorAt(x, z), floor) : land.FloorAt(x, z));
            AddChild(shapes);
            _groups[fold.Id] = group = new(shapes, new Herd(flock.Count, fold.Id), pen, [.. Enumerable.Range(0, flock.Count).Select(i => new Look(HabitOf(shapes.ModelOf(i), (fold.Id * 31) + i)))]);
        }
        var now = Metres(flock.At);
        var before = clock.Before.TryGet<Flock>(fold, out var old) ? Metres(old.At) : now;
        group.Herd.Move(Flat.Lerp(before, now, clock.Blend), group.Pen, _ground, step);

        for (var i = 0; i < flock.Count; i++)
        {
            Draw(group, i, Fleeces.Gone(flock, i, clock.Shown.Now), step);
        }
    }

    // One ram leads, and each fourth sheep is a lamb.
    private static string KindOf(int number) => number == 0 ? "Ram" : number % 4 == 3 ? "Lamb" : "Ewe";

    private static Habit HabitOf(AnimalModel model, int seed)
    {
        var random = new Random(seed);
        var habit = new Habit(random.NextSingle, model.TurnOf, leaps: false);
        habit.Begin();
        return habit;
    }

    private void Draw(Group group, int number, float bare, float step)
    {
        var (sheep, look) = (group.Herd.Sheep[number], group.Looks[number]);
        var size = 1 + (0.05f * Mathf.Sin(number * 2.3f));

        // Wool goes in one cut and comes back slowly, but never in one picture.
        look.Bare = look.Bare < 0 ? bare : Mathf.MoveToward(look.Bare, bare, step);
        var metres = look.At is { } before ? Flat.Distance(before, sheep.At) : 0;
        look.At = sheep.At;
        look.Runs = sheep.Speed > (look.Runs ? Walks : Runs);
        var wish = look.Runs ? Wish.Flee : sheep.Goes ? Wish.Go : sheep.Rests ? Wish.Rest : sheep.Eats ? Wish.Eat : Wish.Calm;
        look.Habit.Live(wish, step, metres / size);
        sheep.MayGo = look.Habit.Goes || look.Habit.Act is Act.Stand or Act.Listen;
        group.Shapes.Set(number, new(new(sheep.At.X, land.FloorAt(sheep.At.X, sheep.At.Y), sheep.At.Y), Mathf.Atan2(sheep.Ahead.X, sheep.Ahead.Y), size, 1, look.Habit.Act, look.Habit.Moment, 0, 0, 0, look.Bare));
    }

    // From the plan of the art script, where y goes to the back, to the land.
    internal static Pen PenOf(Transform3D place, Transform3D model, Vector2 ground)
    {
        var fit = place * model;
        var (x, y) = (fit.Basis.X, -fit.Basis.Z);
        return new(new Plan(x.X, x.Z, y.X, y.Z, fit.Origin.X, fit.Origin.Z), new(place.Origin.X, place.Origin.Z), ground.X, ground.Y);
    }

    private static Flat Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed record Group(HerdView Shapes, Herd Herd, Pen Pen, Look[] Looks);

    private sealed class Look(Habit habit)
    {
        public Habit Habit => habit;

        public Flat? At { get; set; }

        public bool Runs { get; set; }

        public float Bare { get; set; } = -1;
    }
}
