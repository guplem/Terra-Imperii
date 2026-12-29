using System.Globalization;
using Godot;
using Terra.Game.Curtains;
using Terra.Game.Camera;
using Terra.Game.Interface;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using SimLand = Terra.Sim.Terrain.Land;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>
/// Plays the game with real mouse and key events, for a test or a picture: `--robot=script.txt`. Each line is one
/// step, such as `click person`, `drag 300,200 900,700`, `key Ctrl+1`, `wait 2`, `tell`, `view family 9 40 50`, `glide family 6 60 50 5`, `shot name.png` or `until ready:WoodCamp 200`.
/// A step that fails closes the game with an error.
/// </summary>
internal sealed partial class Robot(string file, PlayState play, LandView land, Pointer pointer, DirectControl direct, Func<int, Vector3?> shown) : Node
{
    private const float FarFromLook = 5; // metres

    // A new game is a new scene with a new robot. It goes on with the steps that are left.
    private static Queue<string>? _left;

    // The shadows and the light need some pictures to settle.
    private const int FramesOfShot = 12;

    private readonly bool _isSteady = Arguments.Value("steady") is not null;
    private readonly bool _isNext = _left is not null;
    private readonly Queue<string> _steps = _left ??= new(File.ReadAllLines(file).Select(line => line.Split('#')[0].Trim()).Where(line => line.Length > 0));
    private Vector2 _mouse;
    private string _answer = "";

    // The feet of the last person, because the floor of a building can be high over the land.
    private float _floor;

    public Robot()
        : this("", null!, null!, null!, null!, _ => null)
    {
    }

    public override void _Ready()
    {
        play.Answered += (answer, text, _) =>
        {
            _answer = text;
            GD.Print($"ROBOT   answer {answer}: {text}");
        };
        play.Said += text => GD.Print($"ROBOT   said: {text}");
        Capture.SetSize();

        // The hand of a real person must not disturb the test.
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.MousePassthrough, true);
        _ = Run();
    }

    private async Task Run()
    {
        try
        {
            while (Passage.IsBusy)
            {
                await Frames(1);
            }
            await Frames(20);
            GetViewport().Disable3D = _isSteady;
            if (_isNext && _steps.TryPeek(out var first) && first == "reload")
            {
                // The scene changed before the last robot could wait for it.
                _steps.Dequeue();
            }
            _mouse = GetViewport().GetVisibleRect().GetCenter();
            while (_steps.TryDequeue(out var step))
            {
                GD.Print($"ROBOT {step}");
                await Do(step.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                await Draw(1);
            }
            GD.Print("ROBOT done");
            Closing.Quit(GetTree());
        }
        catch (Exception error)
        {
            // A step that fails says why. Any other error is a mistake in the code, and its place helps more.
            GD.PrintErr($"ROBOT failed: {(error is InvalidOperationException or FormatException ? error.Message : error)}");
            Closing.Quit(GetTree(), 1);
        }
    }

    // The land needs most of the time of a computer with no graphics card, and nobody looks at a steady game. So it shows
    // the land only for a moment after each step. That still finds an error of the drawing.
    private async Task Draw(int count, string? file = null)
    {
        GetViewport().Disable3D = _isDark;
        if (_isSteady)
        {
            await Frames(count);
        }
        if (file is not null)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(file);
        }
        GetViewport().Disable3D = _isSteady || _isDark;
    }

    private async Task Do(string[] words)
    {
        switch (words[0])
        {
            case "wait":
                await Seconds(Number(words[1]));
                break;
            case "move":
                await Move(Place(words[1]));
                break;
            case "click" or "double" or "right" or "shift-click":
                await Click(words[0], Place(words[1]));
                break;
            case "drag" or "shift-drag":
                await Drag(Place(words[1]), Place(words[2]), words[0] == "shift-drag", words.ElementAtOrDefault(3));
                break;
            case "wheel":
                await Wheel((int)Number(words[1]));
                break;
            case "key":
                await Press(words[1], 2);
                break;
            case "frames":
                PrintFrames();
                break;
            case "look":
                // An order needs a moment. Then its building stands there, and the nearest free place is somewhere else.
                for (var tries = 0; tries < 5; tries++)
                {
                    var seen = Ground(words[1]);
                    play.Camera.GoTo(seen);
                    await Seconds(0.8f);
                    if (seen.DistanceTo(Ground(words[1])) < FarFromLook)
                    {
                        break;
                    }
                }
                break;
            case "view":
                // `view family 9 40 50`: a thing, then the zoom, the turn and the tilt of `--view=`.
                var middle = Ground(words[1]);
                play.Camera.Show(CameraView.Parse(string.Create(CultureInfo.InvariantCulture, $"{middle.X},{middle.Y},{words[2]},{words[3]},{words[4]}")));
                await Seconds(0.8f);
                break;
            case "speed":
                // Only the robot is so fast. It saves time in a test.
                play.Clock.Speed = (int)Number(words[1]);
                break;
            case "tell":
                Tell();
                break;
            case "shot":
                await Draw(FramesOfShot, words[1]);
                break;
            case "expect":
                await Frames(8);
                Check(words[1]);
                break;
            case "until":
                await Until(words[1], Number(words[2]));
                break;
            default:
                if (!await DoFilm(words) && !await DoBody(words) && !await DoSave(words) && !await DoFight(words) && !await DoLife(words) && !await DoDeeds(words))
                {
                    throw new FormatException($"The robot does not know \"{words[0]}\".");
                }
                break;
        }
    }

    // What a script can ask: `selected:3`, `mode:Menu`, `site:WoodCamp`, `ready:WoodCamp`, `stored:Wood:45`, `workers:WoodCamp:2`,
    // `notice:NoHome`, `part:Home` or `part:Home:0`.
    private bool IsTrue(string what)
    {
        var parts = what.Split(':');
        var world = play.World;
        var number = parts[^1] is var last && int.TryParse(last, CultureInfo.InvariantCulture, out var value) ? value : 1;
        BuildingType Type() => Enum.Parse<BuildingType>(parts[1]);
        int Count(Func<Entity, bool> isWanted) => world.Ours<Building>().Count(item => item.Component.Type == Type() && isWanted(item.Entity));
        return parts[0] switch
        {
            "selected" => play.Selection.Items.Count == number,
            "some" => play.Selection.Items.Count >= number,
            "active" => play.Selection.Active(world).Count == number,
            "answer" => _answer == parts[1],
            "box" => GetParent().GetChildren().OfType<Controls>().Single().Box is not null == (number != 0),
            "mode" => play.Mode == Enum.Parse<Mode>(parts[1]),
            "paused" => play.Clock.IsPaused,
            "speed" => play.Clock.Speed == number && !play.Clock.IsPaused,
            "is" => play.Selection.Items is [var only] && Kind.Of(world, only).Thing == Enum.Parse<Thing>(parts[1]),
            "part" => (Part(parts[1]) is not null) == (number != 0),
            "doing" => At(parts[1]).Count() >= number,
            "does" => play.Selection.Items is [var one] && At(parts[1]).Any(entity => entity.Id == one), // `does:Eat`: the selected person
            // So many people look at the goods of a market now.
            "guests" => At(nameof(Deed.Browse)).Count() >= number,
            "parent" => Parents().Any(),
            "person" => Adults(false).Any(),
            "idle" => CityWords.Idle(world).Count >= number,
            "pet" => PetOf(parts) is not null,
            "home" => world.Ours<Resident>().Count >= number,
            // So many people of one family are at home now.
            "together" => Together().Any(home => home.Count >= number),
            // So many people with a load are on a bridge now.
            "crossing" => world.Ours<Hands>().Count(item => item.Component.Load != Good.None && world.All<Building>().Any(floor => floor.Component.Kind.Deck != null && Crossings.IsOver(floor.Component, Cell.Of(world.Get<Position>(item.Entity))))) >= number,
            "born" => CityLog.Of(world).Born >= number,
            "left" => CityLog.Of(world).Left >= number,
            "near" => play.Camera.Target.DistanceTo(Ground(parts[1])) < number,
            "angle" => world.Ours<Building>().Any(item => item.Component.Degrees == number),
            "slanted" => world.Ours<Building>().Count(item => item.Component.Slant is not null) >= number,
            "site" => Count(world.Has<Site>) >= number,
            "down" => Count(world.Has<Demolition>) is var down && (number == 0 ? down == 0 : down >= number),
            "ready" => Count(entity => !world.Has<Site>(entity)) >= number,
            "stored" => world.Ours<Stock>().Where(item => Storage.IsStore(world, item.Entity)).Sum(item => item.Component.Held[Enum.Parse<Good>(parts[1])]) >= number,
            "workers" => world.Ours<Job>().Count(job => world.TryGet<Building>(new(job.Component.Workplace), out var place) && place.Type == Meant(parts[1]) && job.Component.IsFixed) >= number,
            "steady" => _jumps == 0,
            "clear" => _heads == 0,
            "led" => !_isPulled,
            "see-through" => _ghosts > 0 && _solids == 0 ? true : throw new InvalidOperationException($"The held building was see-through in {_ghosts} pictures and solid in {_solids}."),
            _ when (Menu(parts, number) ?? War(parts, number) ?? Followed(parts, number) ?? InBody(parts, number) ?? IsCart(parts, number) ?? Life(parts, number) ?? Story(parts, number) ?? Plate(parts, number) ?? Knowledge(parts, number) ?? Neighbor(parts, number) ?? Deeds(parts, number) ?? Coins(parts, number) ?? Hunt(parts, number)) is { } answer => answer,
            _ => IsSaveTrue(parts[0], parts[^1], number) ?? throw new FormatException($"The robot cannot ask \"{what}\"."),
        };
    }

    /// <summary>
    /// A place on the screen: `800,450` in pixels, `button:Q`, `part:Notice0`, `notice:MessengerWaits:1` for the second row of a kind, `close:NoHome` or `pin:FamilyCame` for a mark of a row, or a thing of the world such as `person`, `person:3`,
    /// `tree`, `Store` or `ground:10,-5` in metres from the first village.
    /// </summary>
    private Vector2 Place(string text)
    {
        if (char.IsDigit(text[0]))
        {
            return Pair(text);
        }
        if (text.StartsWith("button:", StringComparison.Ordinal))
        {
            var key = text[7..];
            return GetParent().FindChildren("*", owned: false).OfType<Control>().FirstOrDefault(button => button is IKeyButton its && its.KeyName == key && button.IsVisibleInTree())?.GetGlobalRect().GetCenter()
                ?? throw new InvalidOperationException($"No button has the key {key}.");
        }
        if (text.StartsWith("part:", StringComparison.Ordinal))
        {
            return Part(text[5..])?.GetGlobalRect().GetCenter() ?? throw new InvalidOperationException($"No part of a panel has the name {text[5..]}.");
        }
        if (text.Split(':') is [("close" or "pin") and var mark, var marked])
        {
            return NoticeMarkAt(mark, marked);
        }
        if (text.Split(':') is ["notice", var kind, .. var place])
        {
            return NoticeRow(kind, place is [var row] ? (int)Number(row) : 0);
        }
        if (text.Split('.')[0] is "menu" or "together" or "saves" or "keys" or "language" or "letters" or "sounds" or "quality" or "screen" or "limit" or "setup" or "trip" or "credits")
        {
            return MenuButton(text);
        }
        var at = Ground(text);

        // A place on the land has no height. A pixel above it shows the land some metres behind it, where a building may not fit.
        var high = Kinds(text) switch
        {
            Thing.Adult => 0.9f,
            Thing.Tree => 1.5f,
            Thing.Pet or Thing.Wild => 0.2f,
            _ when text == "wheels" => 0.7f,
            _ when text is "grave" or "deer" or "wildpigs" => 0.5f,
            _ => text.Split(':')[0] is "ground" or "place" or "theirs" or "their-place" or "bridge" or "shore" or "bank" or "Road" ? 0 : 1.2f,
        };
        var floor = Kinds(text) is Thing.Adult or Thing.Pet ? _floor : land.SurfaceAt(at.X, at.Y);
        var pixel = GetViewport().GetCamera3D().UnprojectPosition(new(at.X, floor + high, at.Y));
        return GetViewport().GetVisibleRect().HasPoint(pixel) ? pixel : throw new InvalidOperationException($"\"{text}\" is not on the screen.");
    }

    private Vector2 Ground(string text)
    {
        var world = play.World;
        var start = world.All<SimLand>()[0].Component.Start;
        var middle = new Vector2(start.X / 1000f, start.Z / 1000f);
        var parts = text.Split(':');
        var number = parts.Length > 1 && int.TryParse(parts[1], CultureInfo.InvariantCulture, out var value) ? value : 0;
        Vector2 Of(Entity entity)
        {
            if (shown(entity.Id) is { } drawn)
            {
                _floor = drawn.Y;
                return new(drawn.X, drawn.Z);
            }
            return world.Get<Position>(entity) is var at ? new(at.X / 1000f, at.Z / 1000f) : default;
        }
        switch (parts[0])
        {
            case "ground":
                return middle + Pair(parts[1]);
            case "person" or "other-person" or "carrier":
                return Of(parts[0] == "carrier" ? Carrier(parts[1]) : Person(parts[0] == "other-person", number));
            case "free-hands":
                return Of(world.Ours<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now) && world.Get<Hands>(item.Entity) == Hands.Empty).Select(item => item.Entity).First(CanClick));
            case "foe":
                return Foe();
            case "deer" or "rabbits" or "wildpigs" or "hunter" or "game" or "game-carried":
                return Herd(parts[0]);
            case "birds" or "landing":
                return Birds(parts[0] == "landing");
            case "gulls":
                return GetTree().Root.FindChildren("*", owned: false).OfType<Life.Gulls>().Single().Middle;
            case "pet":
                return PlaceOfPet(parts);
            case "dog-friend":
                return FriendOfDog();
            case "flock":
                return Flock();
            case "family":
                return FullHome();
            case "doing":
                return Of(At(parts[1]).First());
            case "parent":
                return Of(Parents().ElementAt(number));
            case "selected":
                return Of(new(play.Selection.Items[0]));
            case "tree" or "wild" or "newest-site":
                return OnLand(parts, middle);
            case "waiting":
                var plan = Waiting.Drafts(world)[0].Building.Middle;
                return new(plan.X / 1000f, plan.Z / 1000f);
            case "pile":
                return world.All<Pile>().Select(item => Of(item.Entity)).OrderBy(at => at.DistanceTo(direct.Place)).ElementAt(number);
            case "my-home":
                return Door(world.Get<Building>(new(world.Get<Resident>(new(direct.Person)).Home)));
            case "my-room":
                var room = world.Get<Building>(new(world.Get<Resident>(new(direct.Person)).Home)).Middle;
                return new(room.X / 1000f, room.Z / 1000f);
            case "my-tree":
                return world.All<Tree>().Select(item => Of(item.Entity)).OrderBy(at => at.DistanceTo(direct.Place)).ElementAt(number);
            case "door":
                return Door(world.Ours<Building>().Where(item => item.Component.Type == Meant(parts[1])).ElementAt(parts.Length > 2 ? int.Parse(parts[2], CultureInfo.InvariantCulture) : 0).Component);
            case "ripe":
                return Ripe();
            case "shore":
                // `shore:0` and `shore:1` are the two ends of a bridge that nobody has ordered yet.
                var wanted = DemoBridge.Find(world, DemoBridge.Type)!;
                var cell = number == 0 ? wanted.Entrance : (wanted with { Turn = (wanted.Turn + 2) % 4 }).Entrance;
                return new(cell.Center.X / 1000f, cell.Center.Z / 1000f);
            case "bridge":
                // `bridge:-4,2` is a place beside its middle.
                var bridge = world.Ours<Building>().First(item => item.Component.Kind.Deck != null).Component.Middle;
                return new Vector2(bridge.X / 1000f, bridge.Z / 1000f) + (parts.Length > 1 ? Pair(parts[1]) : Vector2.Zero);
            case "quarry" or "bank" or "feast":
                return Nature(parts, middle);
            case "swim":
                return Swim(world, number);
            case "place":
                // The nearest place where a building fits, such as `place:WoodCamp:-20,14`.
                var wish = Pair(parts[2]);
                var draft = Demo.Near(world, Enum.Parse<BuildingType>(parts[1]), (int)wish.X, (int)wish.Y, 0) ?? throw new InvalidOperationException("Nothing fits.");
                return new(draft.Building.Middle.X / 1000f, draft.Building.Middle.Z / 1000f);
            case "traveller" or "messenger" or "theirs" or "their-place" or "their-person" or "their-house" or "their-tree" or "own-home" or "cart" or "wheels" or "team":
                return Abroad(parts);
            case var who when who is "small-child" or "told" or "grave" || Who(who) is not null:
                return LifePlace(parts[0]) ?? throw new InvalidOperationException($"No {parts[0]} here.");
            default:
                var type = Meant(parts[0]);
                return Of(world.Ours<Building>().Where(item => item.Component.Type == type).ElementAt(number).Entity);
        }
    }

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await StopWhenGone();
        }
    }

    private async Task Seconds(float seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        await StopWhenGone();
    }

    // Each wait ends here, because the scene of this robot can go away in it. Then the next robot has the steps.
    private Task StopWhenGone() => IsInsideTree() ? Task.CompletedTask : new TaskCompletionSource().Task;
}
