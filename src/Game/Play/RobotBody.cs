using System.Globalization;
using Godot;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Buildings;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Play;

/// <summary>How the robot moves a body that the player leads, and what it tells about the city.</summary>
internal sealed partial class Robot
{
    private readonly List<double> _frames = [];
    private const double FastestCamera = 10; // metres in a second
    private ulong _lastFrame;
    private float _distance;
    private int _watched;
    private int _jumps;
    private int _heads;
    private int _ghosts;
    private int _solids;
    private CameraView _way;
    private bool _isPulled;

    // The seconds of the game. A video is slower than a real clock, so a limit must not count real seconds.
    private double _passed;

    public override void _Process(double delta)
    {
        _passed += delta;
        var now = Time.GetTicksUsec();
        _frames.Add((now - _lastFrame) / 1000.0);
        _lastFrame = now;
        CountHits();
        Watch(delta);
        WatchHeld();
        WatchFollowed();
    }

    // The steps for a body that the player leads. It is false for another step.
    private async Task<bool> DoBody(string[] words)
    {
        switch (words[0])
        {
            case "hold":
                // `hold W 9 V 2`: the key V comes after 2 seconds, and the body goes on. `hold R 1 to ground:4,5`: the mouse goes there.
                await Hold(words);
                return true;
            case "aim":
                await Aim(Ground(words[1]));
                return true;
            case "turn":
                await Turn(Pair(words[1]));
                return true;
            case "walk":
                await Walk(words[1], Number(words[2]));
                return true;
            case "choose":
                await Choose(words[1]);
                return true;
            case "film":
                // `film trip- 10 0.5`: ten pictures, one each half second, while the next steps go on.
                _ = Film(words[1], (int)Number(words[2]), Number(words[3]));
                return true;
            case "watch":
                // From now on, `expect steady` says that the camera behind the body never jumped, and `expect clear` that no
                // head filled the picture.
                // `expect led` says that the camera of a menu stayed on its way.
                // `expect see-through` says that a building in the hand had this look in each picture.
                (_jumps, _heads, _way, _isPulled) = (0, 0, play.Camera.Shown, false);
                (_beside, _walked) = (0, 0);
                (_ghosts, _solids) = (0, 0);
                return true;
            default:
                return false;
        }
    }

    // The camera can come nearer or go farther in each picture, but only at a speed that the eye can follow.
    private void Watch(double delta)
    {
        // Only the menu may turn it, and slowly. Everything else stays.
        var (now, seen) = (play.Camera.View, play.Camera.Shown);
        _isPulled |= new Vector2(seen.X - _way.X, seen.Z - _way.Z).Length() > 0.05f || Mathf.Abs((seen.Zoom / _way.Zoom) - 1) > 0.001f
            || Mathf.Abs(seen.Tilt - _way.Tilt) > 0.001f || Mathf.Abs(seen.Turn - now.Turn) > 0.005f;
        var step = direct.Person == _watched ? Mathf.Abs(direct.CameraDistance - _distance) : 0;
        (_watched, _distance) = (direct.Person, direct.CameraDistance);
        if (step > (FastestCamera * delta) + 0.05)
        {
            _jumps++;
            GD.Print($"ROBOT   the camera jumped {step:F2} m, to {_distance:F2} m from the eyes. The body is at {direct.Place}.");
        }
        if (direct.IsInHead)
        {
            _heads++;
            GD.Print($"ROBOT   a head filled the picture. The camera is {_distance:F2} m from the eyes.");
        }
    }

    // The building in the hand and the orders that wait in a pause.
    private void WatchHeld()
    {
        foreach (var node in GetParent().GetChildren().OfType<Placer>().SelectMany(placer => placer.FindChildren("*", owned: false)))
        {
            if (node is BuildingView { IsGhost: var ghost })
            {
                _ghosts += ghost ? 1 : 0;
                _solids += ghost ? 0 : 1;
            }
        }
    }

    // The slowest pictures since the last time, in milliseconds, with the number of each picture. It is only for a person who
    // looks for a stall. A test must not depend on it.
    private void PrintFrames()
    {
        var slow = _frames.Select((time, i) => (time, i)).OrderByDescending(item => item.time).Take(6);
        GD.Print($"FRAMES {_frames.Count}, {_frames.Average():F1} ms each, slowest {string.Join(", ", slow.Select(item => $"{item.time:F0} ms at {item.i}"))}");
        _frames.Clear();
    }

    // The mouse turns the head of the body that the player leads: X to the right and Y down, in pixels.
    private async Task Turn(Vector2 pixels, bool isFast = false)
    {
        // The game takes a very long way in one picture for a jump of the pointer, and not for a hand.
        var parts = isFast ? Mathf.CeilToInt(pixels.Length() / 500) : 4;
        for (var i = 0; i < parts; i++)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = _mouse, GlobalPosition = _mouse, Relative = pixels / parts, ScreenRelative = pixels / parts });
            await Frames(1);
        }
    }

    // Turns to a thing.
    private async Task Aim(Vector2 to, bool isFast = false)
    {
        for (var i = 0; i < (isFast ? 1 : 2); i++)
        {
            var way = to - direct.Place;
            var off = Mathf.Wrap(way.AngleTo(direct.Front), -Mathf.Pi, Mathf.Pi);
            await Turn(new(-off / BodyCamera.Sensitivity, 0), isFast);
        }
    }

    // Walks to a thing with the key W, until it is this near. The rules know the way around the houses.
    private async Task Walk(string to, float near)
    {
        var goal = Ground(to);
        var ways = new Ways();

        // A body walks two metres in a second, and a home can be 220 metres away.
        var last = _passed + 240;
        while (direct.Place.DistanceTo(goal) > near && _passed < last)
        {
            if (!Input.IsPhysicalKeyPressed(Key.W))
            {
                // The engine lets go of all keys when another window comes to the front.
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = true });
            }
            await Aim(OnTheWay(ways, goal));
        }
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W });
        await Frames(4);
        if (direct.Place.DistanceTo(goal) > near)
        {
            throw new InvalidOperationException($"The body did not come to \"{to}\". It is at {direct.Place}, and the place is {goal}.");
        }
    }

    // The next place to go to: the goal, or a corner before it.
    private Vector2 OnTheWay(Ways ways, Vector2 goal)
    {
        var here = CellOf(direct.Place);
        var next = ways.CanReach(play.World, here, CellOf(goal)) ? ways.Next(play.World, here, CellOf(goal)) : here;
        return next == here || next == CellOf(goal) ? goal : new(next.Center.X / 1000f, next.Center.Z / 1000f);
    }

    // Turns the wheel until the key offers this deed, such as `choose Eat`.
    private async Task Choose(string deed)
    {
        for (var i = 0; i < direct.Hand.Choices.Count && !IsTrue($"offer:{deed}"); i++)
        {
            Send(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = true }, _mouse);
            Send(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown }, _mouse);
            await Frames(3);
        }
        Check($"offer:{deed}");
    }

    private static Cell CellOf(Vector2 at) => new((int)(at.X / 2), (int)(at.Y / 2));

    // The notices beside the facts, so a reader can see if they tell the truth.
    private void Tell()
    {
        var world = play.World;
        var needs = world.All<Needs>().Select(item => item.Component).ToArray();
        GD.Print($"ROBOT   {CityWords.Date(play.Texts, world.Now)}, tick {world.Now}: {CityState.Of(world)}");
        GD.Print($"ROBOT   no home {needs.Length - world.All<Resident>().Count}, food 0: {needs.Count(need => need.Food == 0)}, water 0: {needs.Count(need => need.Water == 0)}, warmth 0: {needs.Count(need => need.Warmth == 0)}, wood {Pantry.Wood(world)}, {CityLog.Of(world)}");
        TellPets();
        foreach (var notice in CityWords.AllNotices(world, play.Texts))
        {
            GD.Print($"ROBOT   {notice.Severity}: {notice.Text}");
        }
    }

    private static Vector2 Door(Building building) => new(building.Entrance.Center.X / 1000f, building.Entrance.Center.Z / 1000f);

    private static Thing Kinds(string text) => text.Split(':')[0] switch { "person" or "other-person" or "carrier" or "parent" or "free-hands" or "their-person" or "doing" or "small-child" or "told" or "dog-friend" => Thing.Adult, "tree" => Thing.Tree, "wild" => Thing.Wild, "pet" => Thing.Pet, _ => Thing.None };

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    private static Vector2 Pair(string text) => text.Split(',') is [var x, var y] ? new(Number(x), Number(y)) : throw new FormatException($"\"{text}\" is not a place.");

    // What the led body can do now, so a failed game tells its reason.
    private string Offers() =>
        play.Mode != Mode.Leading ? "" : $"The body at {direct.Place} can {string.Join(", ", direct.Hand.Choices.Select(choice => choice.Act))}. \"{direct.Hand.Why}\"";

    // The things that a click found, so a failed game tells what was in the way.
    private string Selected() => string.Concat(play.Selection.Items.Take(3).Select(item => $", {Kind.Of(play.World, item).Thing} {item}"));

    private void Check(string what)
    {
        if (!IsTrue(what))
        {
            throw new InvalidOperationException($"\"{what}\" is not true. Tick {play.World.Now}{(play.Clock.IsPaused ? " in a pause" : "")}, mode {play.Mode}, selected {play.Selection.Items.Count}{Selected()}. {Offers()}");
        }
    }

    // With a key, the player presses it before the button is free again.
    private async Task Drag(Vector2 from, Vector2 to, bool isShift, string? key)
    {
        await Move(from);
        Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, ShiftPressed = isShift }, from);
        await Frames(2);
        await Move(to, true);
        await Frames(3);
        if (key is not null)
        {
            await Press(key, 2);
            await Frames(20);
        }
        Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, ShiftPressed = isShift }, to);
        await Frames(3);
    }

    // A part of a panel by its name, such as `Notice0`, `Relative0`, `Home`, `Resident0` or `Page1`.
    private Control? Part(string name) =>
        GetParent().FindChildren(name, owned: false).OfType<Control>().FirstOrDefault(part => part.IsVisibleInTree() && !IsClosing(part));

    // It is on the screen for a moment, but the player cannot use it any more.
    private static bool IsClosing(Node? part)
    {
        while (part is not null and not MarblePlate)
        {
            part = part.GetParent();
        }
        return part is MarblePlate { MouseBehaviorRecursive: Control.MouseBehaviorRecursiveEnum.Disabled };
    }

    // The people who do this now, such as `doing:Drink`.
    private IEnumerable<Entity> At(string deed) =>
        play.World.All<Doing>().Where(item => item.Component.Act.Deed == Enum.Parse<Deed>(deed)).Select(item => item.Entity);

    // Each home where at least two people are awake, with the number of its people who are inside. A fifth person has no bed, so a larger family looks wrong in a picture.
    private IEnumerable<(Entity Home, int Count)> Together() =>
        from item in play.World.Ours<Resident>()
        group item.Entity by item.Component.Home into family
        where family.Count() <= 4
        let home = new Entity(family.Key)
        let inside = family.Where(person => play.World.Get<Building>(home).Covers(Cell.Of(play.World.Get<Position>(person)))).ToArray()
        where inside.Count(person => !(play.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep)) >= 2
        select (home, inside.Length);

    private async Task Until(string what, float seconds)
    {
        var from = _passed;
        var last = from + seconds;
        while (!IsTrue(what))
        {
            if (_passed > last)
            {
                Check(what);
            }
            await GoOn();
            await Frames(5);
        }

        // The writer of a script sees how much room its limit leaves.
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROBOT   after {_passed - from:F1} s, tick {play.World.Now}"));
    }

    // The middle of the home with the most people inside.
    private Vector2 FullHome()
    {
        var middle = play.World.Get<Building>(Together().MaxBy(item => item.Count).Home).Middle;
        var start = play.World.All<SimLand>()[0].Component.Start;

        // With this place, a film can begin before the family is together.
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"ROBOT   the family is at ground:{(middle.X - start.X) / 1000f},{(middle.Z - start.Z) / 1000f}"));
        return new(middle.X / 1000f, middle.Z / 1000f);
    }

    private Vector2 Flock() => play.World.All<Sim.Herding.Flock>()[0].Component.At is var at ? new(at.X / 1000f, at.Z / 1000f) : default;

    // The birds that hop in the grass, or the place where some will land.
    private Vector2 Birds(bool fly) =>
        GetTree().Root.FindChildren("*", owned: false).OfType<Life.SmallBirds>().SelectMany(birds => birds.InGrass(fly)).Cast<Vector2?>().FirstOrDefault()
        ?? throw new InvalidOperationException(fly ? "No bird flies to the grass." : "No bird is in the grass.");

    private Vector2 Herd(string kind) =>
        GetTree().Root.FindChildren("*", owned: false).OfType<Life.Grazers>().Where(group => group.Kind == kind).Select(group => group.Home).FirstOrDefault(at => at is not null)
        ?? throw new InvalidOperationException($"No {kind} came.");

    // Only the ones whom a click finds: a person or a house can be before them. That changes from click to click, so a second
    // click asks for an `other-person`, who is not selected yet. Else it can find the same person again.
    private Entity Person(bool isOther, int number) => Adults(isOther).ElementAt(number);

    private IEnumerable<Entity> Adults(bool isOther) => play.World.Ours<Citizen>()
        .Where(item => Body.IsAdult(item.Component, play.World.Now)).Select(item => item.Entity)
        .Where(person => CanClick(person) && !(isOther && play.Selection.Has(person.Id)));

    // The nearest part of a field that waits for the harvest.
    private Vector2 Ripe() => play.World.Ours<Plot>().Where(item => item.Component.Stage(play.World) == PlotStage.Ripe)
        .Select(item => play.World.Get<Position>(item.Entity)).Select(at => new Vector2(at.X / 1000f, at.Z / 1000f))
        .MinBy(at => at.DistanceTo(direct.Place));

    // What a script can ask about the body that the player leads: `offer:Take:Wood`, `hands:Wood:2`, `work:85`.
    private bool? InBody(string[] parts, int number) => parts[0] switch
    {
        "leading" => number == 0 ? direct.Person == 0 : direct.Person > 0,
        "first-person" => direct.IsFirstPerson,
        "hands" => play.World.TryGet<Hands>(new(direct.Person), out var hands) && hands.Holds(Enum.Parse<Good>(parts[1])) is var held && (number == 0 ? held == 0 : held >= number),
        "offer" => direct.Pick >= 0 && direct.Hand.Choices[direct.Pick] is var (act, _, pet) && (pet != 0 ? "Pet" : act is { Deed: Deed.Put, Target: 0 } ? "Drop" : $"{act.Deed}") == parts[1] && (parts.Length < 3 || $"{act.Good}" == parts[2]),
        "why" => direct.Hand.Why.Length > 0,
        "swims" or "wet" => IsTrueOfWater(parts[0], number),
        "carries" => play.World.Ours<Hands>().Any(item => item.Component.Holds(Enum.Parse<Good>(parts[1])) > 0 && CanClick(item.Entity)),
        "busy" => direct.Progress is not null == (number != 0),
        // The work of the hands is so far, in hundredths.
        "work" => direct.Progress is { } part && part * 100 >= number,
        // Only the tree of the body counts, because the neighbors cut trees too.
        "falls" => play.World.All<Falling>().Any(item => play.World.Get<Position>(item.Entity) is var tree && direct.Place.DistanceTo(new(tree.X / 1000f, tree.Z / 1000f)) < 5),
        _ => null,
    };

    private IEnumerable<Entity> Parents() => play.World.Ours<Citizen>().Select(item => item.Entity)
        .Where(entity => FamilyWords.Of(play.World, entity.Id).Any(relative => relative.Kin is "Son" or "Daughter") && CanClick(entity));

    private bool CanClick(Entity person)
    {
        if (shown(person.Id) is not { } feet)
        {
            return false;
        }
        var camera = GetViewport().GetCamera3D();
        var pixel = camera.UnprojectPosition(feet + (Vector3.Up * 0.9f));
        return GetViewport().GetVisibleRect().HasPoint(pixel) && pointer.At(camera, pixel).Target == person.Id && !IsUnderPanel(pixel);
    }

    // A notice can cover a person. Then the click goes to the notice.
    private bool IsUnderPanel(Vector2 pixel) => GetTree().Root.FindChildren("*", "Control", owned: false).OfType<Control>()
        .Any(part => part.MouseFilter == Control.MouseFilterEnum.Stop && part.IsVisibleInTree() && part.GetGlobalRect().HasPoint(pixel));

    // `quarry` is the nearest stone. `bank:20,30` is the dry ground at the river, as near as possible to that place.
    private Vector2 Nature(string[] parts, Vector2 middle)
    {
        if (parts[0] == "quarry")
        {
            // It is the place of the building in the menu, so also the one of a clay pit.
            return play.Ground.Nearest is { } stone ? new(stone.Middle.X / 1000f, stone.Middle.Z / 1000f) : throw new InvalidOperationException("No place to dig.");
        }
        var ground = play.World.All<SimLand>()[0].Component;
        var wish = middle + Pair(parts[1]);
        var banks = from r in Enumerable.Range(0, ground.Rows)
                    from c in Enumerable.Range(0, ground.Columns)
                    let cell = new Cell(c, r)
                    where Enumerable.Range(0, 4).All(i => ground.CornerWater(c + (i % 2), r + (i / 2)) <= ground.CornerHeight(c + (i % 2), r + (i / 2))) && Canals.RiverBeside(ground, cell) is not null
                    select new Vector2((c * 2) + 1, (r * 2) + 1);
        return banks.MinBy(at => at.DistanceTo(wish));
    }
}
