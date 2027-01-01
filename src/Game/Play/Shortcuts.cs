using Godot;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Play.Selections;
using Terra.Sim.Buildings;

namespace Terra.Game.Play;

/// <summary>
/// The keys of the play. While the menu is open, the letters choose a building. Else some of them move the camera, and
/// others are the buttons of the selection. <see cref="KeyActions"/> has them all.
/// </summary>
internal sealed partial class Shortcuts(PlayState play, Placer placer, Controls controls) : Node
{
    private const double DoubleTap = 0.4;
    private int _lastGroup;
    private double _sinceGroup;

    // The time of the pictures, so a robot on a slow computer can press a key two times too.
    public override void _Process(double delta) => _sinceGroup += delta;

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: false } up && Keyboard.Choice.At(Keyboard.NameOf(up), KeyTime.Placing) == KeyActions.Rotate)
        {
            placer.LetGo();
        }
        if (@event is InputEventKey { Pressed: true, Echo: false } key && !Keyboard.IsWriting && Use(key))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    private bool Use(InputEventKey key)
    {
        var name = Keyboard.NameOf(key);
        if (name is ['K', 'e', 'y', >= '1' and <= '9' and var digit])
        {
            Group(digit - '0', key.CtrlPressed || key.MetaPressed, key.ShiftPressed);
            return true;
        }
        if (key.CtrlPressed || key.AltPressed || key.MetaPressed)
        {
            return false;
        }
        if (name == nameof(Key.Escape))
        {
            Back();
            return true;
        }
        return play.Mode is Mode.Menu or Mode.Replacing ? UseMenu(name, key.ShiftPressed) : UseCity(name, key.ShiftPressed);
    }

    private bool UseMenu(string name, bool isBack)
    {
        var action = Keyboard.Choice.At(name, KeyActions.OfType(play.Menu.Type));
        if (action == KeyActions.NextMenuType)
        {
            play.Menu.NextType(isBack ? -1 : 1);
            return true;
        }
        if (action == KeyActions.NextStage)
        {
            play.Menu.NextStage(isBack ? -1 : 1);
            return true;
        }
        foreach (var (_, design) in play.Menu.Shown)
        {
            if (action is not null && KeyActions.Of(design) == action)
            {
                play.Use(action);
                play.Choose(design);
                return true;
            }
        }
        return UseAlways(action);
    }

    private bool UseCity(string name, bool isBack)
    {
        if (play.Mode == Mode.Placing)
        {
            // The letters choose a building now, so the commands of the selection show no key and hear none.
            var held = Keyboard.Choice.At(name, KeyTime.Placing);
            if (held == KeyActions.Rotate)
            {
                placer.Press(isBack ? -1 : 1);
                return true;
            }
            if (held == KeyActions.GoToStone)
            {
                if (play.Digs)
                {
                    play.GoToStone();
                }
                return true;
            }
            return UseSelection(held, isBack) || UseAlways(held);
        }
        foreach (var command in play.Offered)
        {
            var action = KeyActions.Of(command);
            if (Keyboard.Choice[action] == name)
            {
                play.Use(action);
                play.Do(command);
                return true;
            }
        }
        var other = Keyboard.Choice.At(name, KeyTime.City);
        return UseSelection(other, isBack) || UseAlways(other);
    }

    private bool UseSelection(KeyAction? action, bool isBack)
    {
        if (action != KeyActions.NextType)
        {
            return false;
        }
        play.Selection.NextType(play.World, isBack);
        return true;
    }

    // What works with each selection and in each menu. The camera, the sound and the saves read their own keys.
    private bool UseAlways(KeyAction? action)
    {
        foreach (var (known, act) in (ReadOnlySpan<(KeyAction, Action)>)
        [
            (KeyActions.Pause, play.TogglePause), (KeyActions.Home, play.GoHome), (KeyActions.NextIdle, play.NextIdle),
            (KeyActions.Faster, () => play.ChangeSpeed(1)), (KeyActions.Slower, () => play.ChangeSpeed(-1)), (KeyActions.Build, play.ToggleMenu),
            (KeyActions.Neighbors, play.ToggleRelation), (KeyActions.Life, play.ToggleLife), (KeyActions.Knowledge, play.ToggleKnowledge),
            (KeyActions.Achievements, play.ToggleAchievements),
            (KeyActions.Chest, play.ToggleChest),
        ])
        {
            if (known == action)
            {
                act();
                play.Use(known);
                return true;
            }
        }
        return false;
    }

    // Esc goes one step back each time: the drag, then the mode, the selection, and then the menu opens.
    private void Back()
    {
        if (controls.Cancel())
        {
            return;
        }
        if (play.Board is not null)
        {
            play.Board = null;
            return;
        }
        if (play.IsDealsOpen)
        {
            play.CloseDeals();
            return;
        }
        if (play.IsPageOpen)
        {
            play.ClosePages();
            return;
        }
        if (play.Mode != Mode.Normal)
        {
            play.SetMode(Mode.Normal);
            return;
        }
        if (play.Selection.Focus is not null)
        {
            play.Selection.Set([.. play.Selection.Items]);
            return;
        }
        if (play.Selection.Items.Count == 0)
        {
            play.AskMenu();
            return;
        }
        play.Selection.Click(0, false);
    }

    private void Group(int number, bool saves, bool adds)
    {
        if (saves)
        {
            if (play.Selection.SaveGroup(play.World, number))
            {
                play.Say(play.Texts["group", number]);
            }
            return;
        }
        var before = play.Selection.Items.ToArray();
        if (!play.Selection.LoadGroup(play.World, number))
        {
            return;
        }
        if (adds)
        {
            play.Selection.Set(before.Union(play.Selection.Items));
        }

        // The same number two times goes there.
        if (_lastGroup == number && _sinceGroup < DoubleTap)
        {
            play.GoTo(play.Selection.Items);
        }
        (_lastGroup, _sinceGroup) = (number, 0);
    }
}
