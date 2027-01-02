using Godot;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using Terra.Game.Interface;

namespace Terra.Game.Play;

// The words of a right click and the list of a long one: `press Store` opens the list, and `let-go part:Deedtake` ends the
// press over a row. `press-away Store` loses the window during the press.
// `expect tells:Cut_this_tree` finds the words, `feet` bare ground, and `deeds:3` counts the rows.
// `whole` says that the list, or else the words, are inside the screen.
// `errand:Haul`, `holds:Wood:2` and `job:WoodCamp` say what the first selected person then does, and `locked:1` that the job is fixed.
internal sealed partial class Robot
{
    private const float HoldSeconds = 0.5f;

    private async Task<bool> DoDeeds(string[] words)
    {
        switch (words[0])
        {
            case "press":
                await Move(Place(words[1]));
                Send(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true }, _mouse);
                await Seconds(HoldSeconds);
                return true;
            case "draw":
                // `draw ground:0,40 ground:30,60` holds the button at the end, so a picture shows the plan. Then `drawn` lets it go.
                await Move(Place(words[1]));
                Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true }, _mouse);
                await Frames(2);
                await Move(Place(words[2]), true);
                await Frames(3);
                return true;
            case "drawn":
                Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left }, _mouse);
                await Frames(3);
                return true;
            case "shift":
                // `shift on` holds the key until `shift off`.
                _isShift = words[1] == "on";
                Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = _isShift });
                await Frames(3);
                return true;
            case "press-away":
                await Move(Place(words[1]));
                Send(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true }, _mouse);
                await Frames(2);
                GetTree().Root.PropagateNotification((int)NotificationApplicationFocusOut);
                await Seconds(HoldSeconds);
                GetTree().Root.PropagateNotification((int)NotificationApplicationFocusIn);
                return true;
            case "let-go":
                if (words.Length > 1)
                {
                    await Move(Place(words[1]));
                }
                Send(new InputEventMouseButton { ButtonIndex = MouseButton.Right }, _mouse);
                await Frames(3);
                return true;
            default:
                return false;
        }
    }

    private bool? Deeds(string[] parts, int number) => parts[0] switch
    {
        "tells" => Tells(parts[1].Replace('_', ' ')),
        "feet" => Tells("") && play.Foreseen is { Deed.IsQuiet: true },
        "silent" => play.Foreseen is null,
        "deeds" => play.Deeds.Rows.Count == number,
        "steps" => play.Steps.Count(row => row.Number > 0) == number,
        "whole" => Part(play.Deeds.IsOpen ? "Deeds" : "PointerWords") is { } plate && GetViewport().GetVisibleRect().Encloses(plate.GetGlobalRect()),
        "errand" => play.World.TryGet<Errand>(new(play.Selection.Items[0]), out var errand) && errand.Kind == Enum.Parse<ErrandKind>(parts[1]) && Says(errand),
        "holds" => play.World.Get<Hands>(new(play.Selection.Items[0])).Holds(Enum.Parse<Good>(parts[1])) == number,
        "job" => play.World.TryGet<Job>(new(play.Selection.Items[0]), out var job) && job.IsFixed && play.World.Get<Building>(new(job.Workplace)).Type == Meant(parts[1]),
        "fixed" => play.Selection.Items.Count(id => play.HoldOf(id) is JobHold.Fixed or JobHold.Day) == number,
        "home-chosen" => play.IsHomeFixed(play.Selection.Items[0]) == (number == 1),
        "pinned" => play.AllFixed().Count == number,
        _ => null,
    };

    // A failed game then tells what was there in place of it.
    private static string Told(string text)
    {
        GD.Print($"ROBOT   {text}");
        return text;
    }

    // A failed game then tells what the person did.
    private static bool Says(Errand errand)
    {
        GD.Print($"ROBOT   {errand}");
        return true;
    }

    private bool Tells(string words)
    {
        var said = play.Foreseen is { Deed: var deed } ? $"{deed.Title}. {deed.Result}" : "";
        GD.Print($"ROBOT   the pointer says: {said}");
        return said.Contains(words, StringComparison.Ordinal);
    }

    // `Store` is also the shelter of a young city, until it has a store.
    private BuildingType Meant(string name)
    {
        var type = Enum.Parse<BuildingType>(name);
        var ours = play.World.Ours<Building>().Select(item => item.Component).ToArray();
        return ours.Any(building => building.Type == type) ? type : ours.FirstOrDefault(building => building.Role == BuildingKinds.RoleOf(type))?.Type ?? type;
    }

    // `inside:Shelter:-3,0` is three metres to the left of its middle, for somebody who looks at its front.
    private Vector2 Inside(string[] parts)
    {
        var building = play.World.Ours<Building>().First(item => item.Component.Type == Meant(parts[1])).Component;
        return new Vector2(building.Middle.X / 1000f, building.Middle.Z / 1000f) + Pair(parts[2]).Rotated(Mathf.DegToRad(building.Degrees));
    }
}
