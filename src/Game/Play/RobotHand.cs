using Godot;
using Terra.Play.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Play;

/// <summary>The mouse and the keyboard of the robot.</summary>
internal sealed partial class Robot
{
    private bool _isShift;

    private async Task Move(Vector2 to, bool isDown = false)
    {
        var from = _mouse;
        // A short way is quick, so a `move` and then a `click` hit a person who walks.
        var steps = isDown || from.DistanceTo(to) > 40 ? 6 : 1;
        for (var i = 1; i <= steps; i++)
        {
            var next = from.Lerp(to, i / (float)steps);
            Send(new InputEventMouseMotion { Relative = next - _mouse, ButtonMask = isDown ? MouseButtonMask.Left : 0 }, next);
            await Frames(1);
        }
    }

    private async Task Click(string kind, Vector2 at)
    {
        await Move(at);
        var button = kind == "right" ? MouseButton.Right : MouseButton.Left;
        var isShift = kind == "shift-click" || _isShift;
        void Button(bool pressed, bool isDouble = false) =>
            Send(new InputEventMouseButton { ButtonIndex = button, Pressed = pressed, DoubleClick = isDouble, ShiftPressed = isShift }, at);
        Button(true);
        await Frames(2);
        Button(false);
        if (kind is "double" or "fast-double")
        {
            // In a slow picture, the second click comes before the game drew the page of the first one.
            await Frames(kind == "double" ? 2 : 0);
            Button(true, true);
            await Frames(2);
            Button(false);
        }
        await Frames(3);
    }

    private async Task Wheel(int steps)
    {
        for (var i = 0; i < Math.Abs(steps); i++)
        {
            var button = steps > 0 ? MouseButton.WheelUp : MouseButton.WheelDown;
            Send(new InputEventMouseButton { ButtonIndex = button, Pressed = true }, _mouse);
            Send(new InputEventMouseButton { ButtonIndex = button }, _mouse);
            await Frames(2);
        }
        await Seconds(0.5f);
    }

    // Holds a key. Another one can come in the middle.
    private async Task Hold(string[] words)
    {
        var held = Press(words[1], 2, Number(words[2]));
        if (words is [_, _, _, "to", var place])
        {
            await Seconds(0.4f);
            await Move(Place(place));
        }
        else if (words is [_, _, _, var other, var after])
        {
            await Seconds(Number(after));
            await Press(other, 2);
        }
        await held;
    }

    private async Task Press(string text, int frames, float seconds = 0)
    {
        // The page of a win takes each key, and it can open after the last step.
        await GoOn();
        var parts = text.Split('+');
        var key = parts[^1] switch
        {
            "." => Key.Period,
            "Esc" => Key.Escape,
            var digit when digit.Length == 1 && char.IsDigit(digit[0]) => Key.Key0 + (digit[0] - '0'),
            var name => Enum.Parse<Key>(name),
        };
        InputEventKey Event(bool pressed) => new()
        {
            Keycode = key,
            PhysicalKeycode = key,

            // A field wants the sign.
            Unicode = parts is [{ Length: 1 } sign] && char.IsLetterOrDigit(sign[0]) ? sign[0] : key == Key.Slash ? '/' : 0,
            Pressed = pressed,
            CtrlPressed = parts.Contains("Ctrl"),
            ShiftPressed = parts.Contains("Shift"),
            AltPressed = parts.Contains("Alt"),
        };
        Input.ParseInputEvent(Event(true));
        await Frames(frames);
        if (seconds > 0)
        {
            await Seconds(seconds);
        }
        Input.ParseInputEvent(Event(false));
        await Frames(4);
    }

    // The system gives pixels of the window, and the game counts in its own units.
    private void Send(InputEventMouse move, Vector2 at)
    {
        _mouse = at;
        var pixel = GetViewport().GetScreenTransform() * at;
        (move.Position, move.GlobalPosition) = (pixel, pixel);
        Input.ParseInputEvent(move);
    }

    // `carrier:Grain`: of the people with this good in the hands, the one who is nearest to the middle of the view.
    private Entity Carrier(string good) => play.World.Ours<Hands>()
        .Where(item => item.Component.Holds(Enum.Parse<Good>(good)) > 0 && CanClick(item.Entity)).Select(item => item.Entity)
        .MinBy(person => At(person.Id).DistanceTo(play.Camera.Target));
}
