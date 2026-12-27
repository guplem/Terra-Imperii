using Godot;
using Terra.Game.Animals;
using Terra.Game.Land;
using Terra.Play.Herding;
using Terra.Play.Life;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Flat = System.Numerics.Vector2;

namespace Terra.Game.Life;

/// <summary>What a pack needs of this moment.</summary>
/// <param name="Now">The tick of the rules.</param>
/// <param name="Blend">The part of the tick that is gone.</param>
/// <param name="Step">Seconds of the game since the last picture.</param>
/// <param name="Seconds">Seconds of the player, for the fades.</param>
/// <param name="Danger">Gives somebody at whom an animal at this place looks, or null.</param>
internal readonly record struct PackTime(long Now, float Blend, float Step, float Seconds, Func<Vector2, Vector2?> Danger);

/// <summary>An animal in the picture, for the pointer and the marks.</summary>
internal readonly record struct ShownAnimal(int Herd, Vector3 Place, float Tall);

/// <summary>
/// The picture of one wild herd. The rules say where each animal stands and which one fell. Between that, they eat, listen, rest
/// and turn their heads, each one in its own time.
/// </summary>
internal sealed class WildPack
{
    private const float FadeSeconds = 1.2f;

    /// <summary>The hunter takes the animal up at this moment, so it does not lie there for longer.</summary>
    private const float TakenSeconds = 0.2f;

    // The trunks around the herd, and how far the herd goes before it asks for new ones.
    private const float Range = 65;
    private const float Moved = 20;

    /// <summary>An animal looks for so many seconds, and then it eats for a while, also when the danger stays there.</summary>
    private const float Looks = 4;
    private const float Forgets = -14;

    private static readonly Random Chance = new();

    private readonly LandView _land;
    private readonly HerdLook _look;
    private readonly WildGroup _group;
    private readonly Body[] _bodies;
    private readonly int _most;
    private Round[] _solid = [];
    private Flat _solidFor = new(float.NaN);
    private (IReadOnlyList<PlantedTree>? Trees, int Plants) _known;
    private bool _ran;

    public WildPack(LandView land, HerdType type, bool isThere)
    {
        (_land, Type, _look, _most) = (land, type, HerdLook.Of(type), HerdKinds.Of(type).Most);
        _group = new(type);

        // Each number has a grown body and a young one, so a fawn becomes a doe softly.
        Shapes = new HerdView(land, [.. Enumerable.Range(0, _most * 2).Select(i => i >= _most ? _look.Young : i == 0 ? _look.First : _look.Grown)]);
        _bodies = [.. Enumerable.Range(0, _most).Select(number => new Body(number, Shapes, _most))];
        IsThere = isThere;
    }

    public HerdType Type { get; }

    public HerdView Shapes { get; }

    /// <summary>It was there before the player looked, so it does not come softly.</summary>
    public bool IsThere { get; set; }

    /// <summary>Nothing of it is in the picture.</summary>
    public bool IsGone => _bodies.All(body => body.Grown <= 0 && body.Young <= 0);

    /// <summary>The middle of all animals in the picture.</summary>
    public Vector2 Middle { get; private set; }

    /// <summary>It runs since this picture, and its feet make a sound.</summary>
    public bool Starts { get; private set; }

    /// <summary>Another herd uses the same shapes from now on.</summary>
    public void Reset()
    {
        foreach (var body in _bodies)
        {
            body.Reset();
            _group.Forget(body.Number);
        }
        (_ran, IsThere, _solidFor) = (false, false, new(float.NaN));
    }

    /// <summary>The trunks around are not those of the list any more.</summary>
    public bool NeedsSolid => !(ReferenceEquals(_known.Trees, _land.Trees) && _known.Plants == _land.PlantChanges && Flat.Distance(_solidFor, new(Middle.X, Middle.Y)) < Moved);

    /// <summary>Finds the trunks, the rocks and the bushes around the herd.</summary>
    public void FindSolid()
    {
        (_known, _solidFor) = ((_land.Trees, _land.PlantChanges), new(Middle.X, Middle.Y));
        _solid = [.. _land.SolidNear(Middle, Range).Select(thing => new Round(new(thing.Place.X, thing.Place.Y), thing.Radius))];
    }

    /// <summary>One picture.</summary>
    /// <param name="herd">The herd, or null when nobody sees it or when it is gone.</param>
    /// <param name="fallen">The animals of this herd that a hunter hit, with their places.</param>
    /// <param name="moment">The time.</param>
    public void Show(WildHerd? herd, IReadOnlyList<(Prey Prey, Position At)> fallen, PackTime moment)
    {
        if (herd is not null)
        {
            var at = Herds.At(herd, moment.Now);
            Middle = new(at.X / 1000f, at.Z / 1000f);
            _group.Move(herd, moment.Now, moment.Blend, _solid, moment.Step);
        }
        else if (fallen.Count > 0)
        {
            Middle = new(fallen[0].At.X / 1000f, fallen[0].At.Z / 1000f);
        }
        var runs = herd?.IsRunning(moment.Now) == true && moment.Now > herd.Since;
        (Starts, _ran) = (runs && !_ran, runs);
        foreach (var body in _bodies)
        {
            var isAlive = herd is not null && Herds.Has(herd, body.Number);
            var prey = isAlive ? default : fallen.FirstOrDefault(item => item.Prey.Animal == body.Number);
            if (prey.Prey is not null)
            {
                Fall(body, prey.Prey, new(prey.At.X / 1000f, prey.At.Z / 1000f), moment);
            }
            else
            {
                body.IsDown &= !isAlive;
                Fade(body, isAlive && !Herds.IsYoung(herd!, body.Number), isAlive && Herds.IsYoung(herd!, body.Number), body.IsDown ? TakenSeconds : FadeSeconds, moment.Seconds);
                if (body.Grown <= 0 && body.Young <= 0)
                {
                    _group.Forget(body.Number);
                    body.IsDown = false;
                }
                else if (!body.IsDown)
                {
                    Live(body, moment);
                }
            }
            Set(body);
        }
        IsThere = false;
    }

    /// <summary>The animals that the player can point at.</summary>
    public IEnumerable<ShownAnimal> Animals(int herd) => _bodies.Where(body => !body.IsDown && Math.Max(body.Grown, body.Young) > 0.5f).Select(body =>
    {
        var at = _group.Animals[body.Number].At;
        return new ShownAnimal(herd, new(at.X, _land.FloorAt(at.X, at.Y), at.Y), Shapes.ModelOf(body.Young > body.Grown ? body.Number + _most : body.Number).Tall * body.Size);
    });

    // It stands until the spear lands, then its legs give way, and it lies there until somebody takes it up.
    private void Fall(Body body, Prey prey, Flat at, PackTime moment)
    {
        var animal = _group.Animals[body.Number];
        var since = (moment.Now + moment.Blend - prey.Falls) / Terra.Sim.Core.World.TicksPerSecond;
        if (since < 0 || body.Grown + body.Young <= 0)
        {
            _group.Lead(body.Number, at, false, _solid, moment.Step);
        }
        if (since < 0)
        {
            Live(body, moment, isStill: true);
            return;
        }
        body.From = body.IsDown ? body.From : animal.At;
        body.IsDown = true;
        Fade(body, !prey.IsYoung, prey.IsYoung, 0, moment.Seconds);
        var share = Math.Min(1, since / _look.FallSeconds);
        body.Lies = Flat.Lerp(body.From, at, share * share * (3 - (2 * share)));
        body.Down = Math.Min(share, 0.999f);
    }

    private void Fade(Body body, bool isGrown, bool isYoung, float seconds, float step)
    {
        var far = IsThere || seconds <= 0 ? 1 : step / seconds;
        (body.Grown, body.Young) = (Mathf.MoveToward(body.Grown, isGrown ? 1 : 0, far), Mathf.MoveToward(body.Young, isYoung ? 1 : 0, far));
    }

    private void Live(Body body, PackTime moment, bool isStill = false)
    {
        var animal = _group.Animals[body.Number];
        var metres = body.At is { } before ? Flat.Distance(before, animal.At) : 0;
        body.At = animal.At;

        // The legs go on until the body stands, or the feet would slide.
        var pace = HerdKinds.Of(Type).Pace / 100f;
        var wish = animal.Speed > pace * 2.2f || (animal.Runs && !isStill) ? Wish.Flee
            : (animal.Goes && !isStill) || animal.Speed > 0.05f ? Wish.Go
            : isStill || body.Alarm is > 0 and < Looks ? Wish.Listen : Wish.Calm;
        body.IsYoung = body.Young > body.Grown;
        body.Habit.Live(wish, moment.Step, metres < 3 ? metres / body.Size : 0);
        animal.MayGo = body.Habit.Goes || body.Habit.Act is Act.Stand or Act.Listen;
        Watch(body, animal, moment);
    }

    // The head turns to the danger. The ears search the sounds, each one by itself.
    private static void Watch(Body body, WildAnimal animal, PackTime moment)
    {
        body.Alarm -= moment.Step;
        var place = new Vector2(animal.At.X, animal.At.Y);
        if (body.Alarm < Forgets && moment.Danger(place) is { } danger)
        {
            // Each animal hears it at another moment.
            (body.Alarm, body.Danger) = (Looks + (Chance.NextSingle() * 1.6f), danger);
        }
        var way = body.Danger - place;
        var side = Mathf.Wrap(Mathf.Atan2(way.X, way.Y) - Mathf.Atan2(animal.Ahead.X, animal.Ahead.Y), -Mathf.Pi, Mathf.Pi);
        var look = body.Alarm is > 0 and < Looks && body.Habit.Act is Act.Listen or Act.Rest ? Mathf.Clamp(side, -1.35f, 1.35f) : 0;
        body.Look += (look - body.Look) * (1 - Mathf.Exp(-moment.Step * 5));
        body.EarWait -= moment.Step;
        if (body.EarWait < 0)
        {
            body.EarWait = 0.5f + (Chance.NextSingle() * 3);
            var turn = body.Habit.Runs ? 0 : (Chance.NextSingle() * 1.1f) - 0.35f;
            body.EarGoals = Chance.Next(2) == 0 ? (turn, body.EarGoals.Right) : (body.EarGoals.Left, -turn);
        }
        var quick = 1 - Mathf.Exp(-moment.Step * 14);
        body.Ears = (Mathf.Lerp(body.Ears.Left, body.EarGoals.Left, quick), Mathf.Lerp(body.Ears.Right, body.EarGoals.Right, quick));
    }

    private void Set(Body body)
    {
        var animal = _group.Animals[body.Number];
        var at = body.IsDown ? body.Lies : animal.At;
        var (act, moment) = body.IsDown ? (Act.Fall, body.Down) : (body.Habit.Act, body.Habit.Moment);
        var (look, ears) = body.IsDown ? (0, (0, 0)) : (body.Look, body.Ears);
        var view = new AnimalView(new(at.X, _land.FloorAt(at.X, at.Y), at.Y), Mathf.Atan2(animal.Ahead.X, animal.Ahead.Y), body.Size, body.Grown, act, moment, look, ears.Item1, ears.Item2);
        Shapes.Set(body.Number, view);
        Shapes.Set(body.Number + _most, view with { Shown = body.Young });
    }

    /// <summary>What the picture remembers of one animal.</summary>
    private sealed class Body
    {
        public Body(int number, HerdView shapes, int most)
        {
            Number = number;
            Size = 0.94f + (0.12f * SoftNoise.Hash(number, 5, 343));
            Habit = new(Chance.NextSingle, act => shapes.ModelOf(IsYoung ? number + most : number).TurnOf(act));
            Reset();
        }

        public int Number { get; }

        public float Size { get; }

        public Habit Habit { get; }

        /// <summary>How much of the grown and of the young body shows.</summary>
        public float Grown { get; set; }

        public float Young { get; set; }

        public bool IsYoung { get; set; }

        public Flat? At { get; set; }

        /// <summary>It fell. It goes from the first place to the second one, and `Down` is the part of the fall that is done.</summary>
        public bool IsDown { get; set; }

        public Flat From { get; set; }

        public Flat Lies { get; set; }

        public float Down { get; set; }

        /// <summary>Above 4, the animal did not hear it yet. Between 4 and 0, it looks at the `Danger`.</summary>
        public float Alarm { get; set; }

        public Vector2 Danger { get; set; }

        /// <summary>How far the head turns to the left, in radians.</summary>
        public float Look { get; set; }

        public (float Left, float Right) Ears { get; set; }

        public (float Left, float Right) EarGoals { get; set; }

        public float EarWait { get; set; }

        public void Reset()
        {
            (Grown, Young, IsYoung, At, IsDown, Alarm, Look, EarWait) = (0, 0, false, null, false, Forgets - 1, 0, 0);
            Habit.Begin();
        }
    }
}
