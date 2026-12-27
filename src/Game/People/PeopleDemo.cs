using Godot;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Civilizations;
using Terra.Sim.Citizens;

namespace Terra.Game.People;

/// <summary>
/// A scene to look at the people and to measure them: `--people=1000`. They walk, carry and work around the start with
/// no rules. `--parade=1` puts them in rows, one row for each move. `--parade=fight` shows only combat, and
/// `--parade=CutRight,Fall` only some moves. `--parade=tools` shows each tool in a hand. `--parade=street` is a street where they pass each other and talk, and `--parade=meet` has pairs who walk toward each other and go on. They walk as fast as in the rules, and `--on=road` is as fast as on a road. `--eyes=1` looks from the eyes of the first person, and `--aside=2.5` from
/// that many metres at their side. `--at=370,420` puts them at another place. `--person=9` takes the ninth one for both. `--arms=spear` gives everybody a spear. `--looks=egypt` (or greece, carthage, people)
/// gives them the clothes of another people.
/// </summary>
public sealed partial class PeopleDemo(LandView land, Vector2 center, int count, string? parade, Func<Vector2, bool> isBuilt) : Node3D
{
    private const float Tick = 0.1f;
    private const float StreetLong = 26;
    private const float MeetLong = 14;
    private static readonly Move[] Jobs = [Move.Chop, Move.DigStone, Move.Shovel, Move.Hammer, Move.Hoe, Move.Sow, Move.Harvest, Move.DrawWater, Move.Knead, Move.Talk, Move.Cheer, Move.Sit, Move.Eat, Move.Sleep, Move.Idle, Move.Take, Move.Put, Move.Die, Move.Grind, Move.Pray, Move.Browse, Move.Stroke, Move.StrokeLow, Move.Swim, Move.Tread, Move.Throw];
    private readonly Clothes _dressed = Looks.OfPicture(Arguments.Value("looks"), CityLook.Kind.Clothes!.Value);
    private readonly Crowd _crowd = new();
    private readonly List<Walker> _people = [];
    private readonly RandomNumberGenerator _random = new() { Seed = 7 };
    private readonly Move[] _shown = MovesOf(parade);
    private readonly bool _isMeet = parade == "meet";
    private readonly bool _isStreet = parade is "street" or "meet";
    private Camera3D? _lens;

    // The person of the camera.
    private static int Number => int.Parse(Arguments.Value("person") ?? "1", System.Globalization.CultureInfo.InvariantCulture);

    private double _passed;
    private double _time;

    public PeopleDemo()
        : this(null!, default, 0, null, _ => false)
    {
    }

    public override void _Ready()
    {
        // The numbers for `--view`.
        GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"PEOPLE center={center.X:F0},{center.Y:F0}"));
        AddChild(_crowd);
        if (CloudsOf(land) is { } clouds)
        {
            _crowd.UseClouds(clouds);
        }
        for (var i = 0; i < count; i++)
        {
            _people.Add(parade is not null && !_isStreet ? InRow(i) : Somewhere(i));
        }
        if (Arguments.Value("eyes") is not null || Arguments.Value("aside") is not null)
        {
            AddChild(_lens = new Camera3D { Fov = 62, Near = 0.06f, Far = 9000 });
            _crowd.AtEyes = Arguments.Value("eyes") is null ? 0 : Number;
            _crowd.IsNear = true;
        }
        Step(Tick);
    }

    public override void _Process(double delta)
    {
        if (parade is not null)
        {
            // As in the game: the crowd gets the place and the progress of each picture. A short blow has only a few.
            _crowd.TickSeconds = Mathf.Max(0.0001f, (float)delta);
            Step(delta);
        }
        else
        {
            _passed += delta;
            while (_passed >= Tick)
            {
                _passed -= Tick;
                Step(Tick);
            }
        }
        if (_lens is not null)
        {
            Look(_lens);
        }
    }

    /// <summary>The land and the people get the same clouds, so this takes the picture from a material of the land.</summary>
    public static Texture2D? CloudsOf(Node node)
    {
        foreach (var part in node.FindChildren("*", nameof(GeometryInstance3D), true, false).Cast<GeometryInstance3D>())
        {
            if (part.MaterialOverride is ShaderMaterial paint && paint.GetShaderParameter("noise_map").As<Texture2D>() is { } noise)
            {
                return noise;
            }
        }
        return null;
    }

    private static Move[] MovesOf(string? parade) => parade switch
    {
        null or "1" => Enum.GetValues<Move>(),
        "fight" => [.. Drill.Moves],
        "street" => [Move.Walk, Move.Walk, Move.Walk, Move.Walk, Move.Talk, Move.Idle],
        "meet" => [Move.Walk],
        "tools" => [Move.Idle],
        _ => [.. parade.Split(',').Select(Enum.Parse<Move>)],
    };

    /// <summary>The camera of a body that the player leads, or one at the side of the first person.</summary>
    private void Look(Camera3D lens)
    {
        var first = _people[Number - 1];
        var at = first.Shown;
        var feet = new Vector3(at.X, land.HeightAt(at.X, at.Y), at.Y);
        var front = new Vector3(Mathf.Sin(first.Turn), 0, Mathf.Cos(first.Turn));
        if (_crowd.AtEyes == 0)
        {
            var metres = float.Parse(Arguments.Value("aside")!, System.Globalization.CultureInfo.InvariantCulture);
            var right = front.Rotated(Vector3.Up, -Mathf.Pi / 2);
            lens.LookAtFromPosition(feet + (((right * 0.92f) + (front * 0.40f)) * metres) + (Vector3.Up * 1.25f), feet + (front * 0.2f) + (Vector3.Up * 0.95f));
        }
        else
        {
            var eyes = feet + (Vector3.Up * 1.6f * first.Look.Height / 1.7f);
            lens.LookAtFromPosition(eyes, eyes + front - (Vector3.Up * 0.14f));
        }
        lens.MakeCurrent();
    }

    private static (Tool Tool, Load Load) HeldFor(Move move, int number) => move switch
    {
        Move.Chop => (Tool.Axe, Load.None),
        Move.DigStone => (Tool.Pick, Load.None),
        Move.Shovel => (Tool.Spade, Load.None),
        Move.Hammer => (Tool.Hammer, Load.None),
        Move.Hoe => (number % 2 == 0 ? Tool.Hoe : Tool.WoodHoe, Load.None),
        Move.Harvest => (number % 2 == 0 ? Tool.Sickle : Tool.WoodSickle, Load.None),
        Move.Sow => (Tool.None, Load.Basket),
        Move.Throw => (number % 2 == 0 ? Tool.StoneSpear : Tool.WoodSpear, Load.None),
        Move.Take or Move.Put => (Tool.None, number % 2 == 0 ? Load.Block : Load.Log),
        Move.Walk => (number % 14) switch
        {
            < 6 => (Tool.None, (Load)(1 + (number % 6))),
            6 => (Tool.Axe, Load.None),
            7 => (Tool.Hoe, Load.None),
            9 => (Tool.Spade, Load.None),
            8 => (Tool.Bucket, Load.None),
            _ => (Tool.None, Load.None),
        },
        _ => (Tool.None, Load.None),
    };

    private void Step(double seconds)
    {
        _time += seconds;
        var ticks = (float)(_time / Tick);
        var views = new List<PersonView>(_people.Count);
        foreach (var person in _people)
        {
            LeaveBuilding(person);
            person.Step(this, (float)seconds);
            person.Shown = person.Place;
            float? progress = person.Move switch
            {
                Move.Take or Move.Put => Math.Min(((ticks + person.Id) % 25) / 13f, 1),
                Move.Die => Math.Min(((ticks + person.Id) % 60) / 24f, 1),
                _ => null,
            };
            if (person.Drill is { } drill)
            {
                (person.Move, progress, var way) = drill.At((float)_time + person.Late);
                person.Shown += way.Rotated(-person.Turn);
            }
            var at = person.Shown;
            views.Add(new PersonView(person.Id, new Vector3(at.X, land.HeightAt(at.X, at.Y), at.Y), person.Turn, person.Look, person.Move, progress, person.Tool, person.Load, person.Left));
        }
        _crowd.Show(views);
    }

    // Everything that a worker can hold, for `--parade=tools`.
    private static readonly Tool[] AllTools = [Tool.Axe, Tool.Pick, Tool.Spade, Tool.WoodHoe, Tool.WoodSickle, Tool.Hoe, Tool.Sickle, Tool.Hammer, Tool.Stone, Tool.Spear, Tool.WoodSpear, Tool.StoneSpear];

    private Walker InRow(int number)
    {
        const int inRow = 10;
        var move = _shown[number / inRow % _shown.Length];
        var person = Make(number, move);
        person.Place = center + new Vector2(((number % inRow) - 4.5f) * 1.7f, (number / inRow * -3.4f) + 30);
        person.Turn = 0;
        person.InPlace = true;
        if (parade == "tools")
        {
            person.Tool = AllTools[number % AllTools.Length];
        }
        return person;
    }

    private Walker Somewhere(int number)
    {
        var move = _isStreet ? _shown[number % _shown.Length] : _random.Randf() < 0.5f ? Move.Walk : _random.Randf() < 0.06f ? Move.Run : Jobs[number % Jobs.Length];
        var person = Make(number, move);
        person.Place = person.Goal = _isMeet ? center + new Vector2((number % 2 == 0 ? -1 : 1) * MeetLong / 2, Lane(number)) : _isStreet ? center + new Vector2(((number * 0.382f % 1) - 0.5f) * StreetLong, Lane(number)) : FreePlace(null);
        person.Turn = _random.Randf() * Mathf.Tau;
        return person;
    }

    // Each person has an own lane, so that nobody walks through another one.
    private float Lane(int number) => _isMeet ? (number / 2 * 3) + (number % 2 * 0.9f) - 0.45f : ((number + 0.5f) / count * 11) - 5.5f;

    private Vector2 NextGoal(Walker walker) => !_isStreet ? FreePlace(walker.Place)
        : center + new Vector2((walker.Place.X > center.X ? -0.5f : 0.5f) * (_isMeet ? MeetLong : StreetLong), Lane(walker.Id - 1));

    /// <summary>A soldier with a sword, a spear or a bow, by the place in the row.</summary>
    private Walker MakeFighter(int number, Move move)
    {
        var place = number % 10;
        var weapon = Drill.IsForBow(move) ? 2 : Arguments.Value("arms") == "spear" ? 1 : Drill.IsForHand(move) ? place / 3 % 2 : place / 3 % 3;
        var look = Looks.Of(_dressed, number, number % 4 != 3, 20 + (number * 7 % 30));
        look = look with { Wear = look.Wear | (weapon == 2 ? Wear.Leather | Wear.Quiver : number % 3 == 1 ? Wear.Leather | Wear.Helmet : Wear.Mail | Wear.Helmet) };
        return new Walker
        {
            Id = number + 1,
            Look = look,
            Move = move,
            Work = move,
            Tool = weapon switch { 0 => place % 3 == 2 ? Tool.TrainingSword : Tool.Gladius, 1 => Tool.Spear, _ => Tool.None },
            Left = weapon == 2 ? LeftHand.Bow : place % 3 == 0 ? LeftHand.LargeShield : place % 3 == 1 ? LeftHand.SmallShield : weapon == 0 ? LeftHand.None : LeftHand.LargeShield,
            Drill = Drill.Moves.Contains(move) ? Drill.Of(move, weapon == 1) : null,
            Late = place * 0.37f,
            Pace = move == Move.Walk ? PaceOf(25) : 0,
        };
    }

    private Walker Make(int number, Move move)
    {
        if (Drill.Moves.Contains(move) || Arguments.Value("arms") is not null)
        {
            return MakeFighter(number, move);
        }
        var age = (_isMeet ? 5 : _isStreet ? number * 3 % 10 : _random.RandiRange(0, 9)) switch { 0 or 1 => _random.RandiRange(4, 13), 2 => _random.RandiRange(62, 80), _ => _random.RandiRange(15, 54) };
        var (tool, load) = _isMeet || (_isStreet && number % 4 != 0) ? (Tool.None, Load.None) : HeldFor(move, number);
        var look = Looks.Of(_dressed, number, number % 2 == 0, age);
        if (move is Move.Hoe or Move.Harvest or Move.Sow && number % 3 != 0)
        {
            look = look with { Wear = look.Wear | Wear.Hat };
        }
        return new Walker { Id = number + 1, Look = look, Move = move, Work = move, Tool = tool, Load = load, Pace = PaceOf(age) * (move == Move.Run ? 1.6f : 1) };
    }

    // The speed of the rules, in metres in a second. A pace of the demo would hide a walk with quick legs.
    private float PaceOf(int age)
    {
        const long Now = 1_000_000_000;
        var citizen = new Citizen(Sex.Male, Body.BornFor(age, Now), 50, _random.RandiRange(35, 65), 50);
        return Body.Pace(citizen, Hands.Empty, Now) * Terra.Sim.Core.World.TicksPerSecond / 1000f * (Arguments.Value("on") == "road" ? 10 / 6f : 1);
    }

    // Dry ground with no building, also on the way to it. The demo has no rules, so nobody knows the floor of a house.
    private Vector2 FreePlace(Vector2? from)
    {
        var radius = 6 + (Mathf.Sqrt(count) * 1.5f);
        for (var i = 0; i < 200; i++)
        {
            var angle = _random.Randf() * Mathf.Tau;
            var place = center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * Mathf.Sqrt(_random.Randf()));
            if (land.SurfaceAt(place.X, place.Y) - land.HeightAt(place.X, place.Y) < 0.01f && !IsBuiltBetween(from ?? place, place))
            {
                return place;
            }
        }
        return from ?? center;
    }

    private bool IsBuiltBetween(Vector2 from, Vector2 to)
    {
        var steps = Mathf.CeilToInt(from.DistanceTo(to)) + 1;
        return Enumerable.Range(0, steps + 1).Any(i => isBuilt(from.Lerp(to, (float)i / steps)));
    }

    // The buildings can come after the people, so a person who stands in one gets another place.
    private void LeaveBuilding(Walker walker)
    {
        if (!_isStreet && parade is null && isBuilt(walker.Place))
        {
            walker.Place = walker.Goal = FreePlace(null);
        }
    }

    private sealed class Walker
    {
        private int _wait;

        public int Id { get; init; }

        public required Look Look { get; init; }

        public Move Move { get; set; }

        public Move Work { get; init; }

        public Tool Tool { get; set; }

        public Load Load { get; init; }

        public LeftHand Left { get; init; }

        public Drill? Drill { get; init; }

        /// <summary>The seconds of the drill that passed before the first picture.</summary>
        public float Late { get; init; }

        public float Pace { get; init; }

        public bool InPlace { get; set; }

        public Vector2 Place { get; set; }

        /// <summary>The place with the way of the drill.</summary>
        public Vector2 Shown { get; set; }

        public Vector2 Goal { get; set; }

        public float Turn { get; set; }

        public void Step(PeopleDemo demo, float seconds)
        {
            if (Work is not (Move.Walk or Move.Run))
            {
                return;
            }
            if (InPlace)
            {
                Place += new Vector2(0, Pace * seconds);
                return;
            }
            var way = Goal - Place;
            if (way.Length() > Pace * seconds)
            {
                Place += way.Normalized() * Pace * seconds;
                Turn = Mathf.Atan2(way.X, way.Y);
                Move = Work;
            }
            else if (_wait-- <= 0)
            {
                (Goal, _wait) = (demo.NextGoal(this), demo._random.RandiRange(0, 40));
            }
            else
            {
                Move = Move.Idle;
            }
        }
    }
}
