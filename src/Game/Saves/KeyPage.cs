using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Keys;

namespace Terra.Game.Saves;

/// <summary>
/// The page of the keys, one group at a time. A click on an action waits for its new key. When the key has another use,
/// the page says which, and offers to swap both.
/// </summary>
internal abstract partial class MenuLayer
{
    private const int KeyColumns = 2;
    private KeyGroup _keyGroup;

    /// <summary>The action that waits for its key.</summary>
    private KeyAction? _waiting;

    /// <summary>The action of the question about a swap.</summary>
    private KeyAction? _asked;

    protected void ShowKeys(KeyAction? waiting = null)
    {
        _waiting = waiting;
        var groups = Style.Quiet(new HFlowContainer());
        groups.AddThemeConstantOverride("h_separation", Style.Near);
        groups.AddThemeConstantOverride("v_separation", Style.Near);
        foreach (var group in Enum.GetValues<KeyGroup>())
        {
            groups.AddChild(new StoneButton($"keys.group.{group}", Texts[$"keys.group.{group}"], () => TakeGroup(group), Style.Name) { IsActive = group == _keyGroup });
        }
        var rows = Style.Quiet(new GridContainer { Columns = KeyColumns });
        rows.AddThemeConstantOverride("h_separation", Style.Wide);
        rows.AddThemeConstantOverride("v_separation", 0);
        var width = (SettingsWidth - Style.Wide) / KeyColumns;
        foreach (var action in KeyActions.All.Where(action => action.Group == _keyGroup && IsShown(action)))
        {
            var key = action == waiting ? Texts["keys.press"] : Texts.KeyOf(action);
            rows.AddChild(new KeyRow(action, KeyActions.WordsOf(Texts, action), key, action == waiting, width, () => Go(() => ShowKeys(action))));
        }
        var back = Choice("keys.all-back", BringBack, Style.Name);
        (back.Disabled, back.Why) = (Keyboard.Choice.IsDefault, Texts["keys.are-back"]);
        SettingsPage("menu.keys",
        [
            groups,
            Style.Sentence(waiting is null ? Texts["keys.help"] : Texts["keys.waiting", KeyActions.WordsOf(Texts, waiting)], SettingsWidth, Style.Body, waiting is null ? Style.SoftInk : Style.TerracottaDark),
            rows,
            Help("keys.fixed"),
        ], back);
        if (waiting is not null)
        {
            Stay($"keys.{waiting.Name}");
        }
    }

    // Before the buttons and the city, because Enter, Tab and Space must also be possible.
    public override void _Input(InputEvent @event)
    {
        Notice(@event);
        if (_asked is { } asked && Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            LeaveKeys(asked);
            return;
        }
        if (_waiting is not { } action || !Visible || @event is not InputEventKey key)
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        if (!key.Pressed || key.Echo || key.Keycode is Key.Shift or Key.Ctrl or Key.Alt or Key.Meta)
        {
            return;
        }
        if (key.Keycode == Key.Escape)
        {
            LeaveKeys(action);
            return;
        }
        var name = Keyboard.IsScreen(key) ? KeyNames.Screen : Keyboard.NameOf(key);
        if (!KeyNames.IsFree(name))
        {
            Say(IsFixed(name) ? Texts["keys.not-free", Texts.NameOf(name)] : Texts["keys.not-known"]);
            return;
        }
        if (Keyboard.Choice.Swap(action, name) is var swap && swap.Go.Any(IsShown))
        {
            Go(() => AskSwap(action, name, swap));
            return;
        }
        TakeKey(action, name);
    }

    // An action of another people still swaps its key, but this player cannot see it.
    private static bool IsShown(KeyAction action) => KeyActions.IsFor(action, Texts.People);

    private static bool IsFixed(string name) => name is "Left" or "Right" or "Up" or "Down" or KeyNames.Screen or KeyNames.Inspect || name.StartsWith("Key", StringComparison.Ordinal);

    private void AskSwap(KeyAction action, string name, KeySwap swap)
    {
        _asked = action;
        string Names(IEnumerable<KeyAction> actions) => string.Join(", ", actions.Where(IsShown).Select(item => KeyActions.WordsOf(Texts, item)));
        Label Line(string text, Color? color = null) => Style.Paragraph(text, PageWidth, Style.Lead, color);
        var (key, old) = (Texts.NameOf(name), Texts.KeyOf(action));
        Page(
            Texts["keys.taken", key],
            Line(Texts["keys.taken.now", key, Names(swap.Go)]),
            Line(Texts["keys.taken.then"], Style.SoftInk),
            Line(Texts["keys.taken.line", key, Names(swap.Come)], Style.TerracottaDark),
            Line(Texts["keys.taken.line", old, Names(swap.Go)], Style.TerracottaDark),
            Choice("keys.swap", () => TakeKey(action, name), Style.Part, true),
            Choice("keys.keep", () => LeaveKeys(action)));
    }

    private void TakeKey(KeyAction action, string name)
    {
        Keyboard.Change(Keyboard.Choice.With(action, name));
        LeaveKeys(action);
    }

    // The keyboard stays at the action.
    private void LeaveKeys(KeyAction action)
    {
        Go(() => ShowKeys());
        Stay($"keys.{action.Name}");
    }

    private void TakeGroup(KeyGroup group)
    {
        _keyGroup = group;
        Go(() => ShowKeys());
        Stay($"keys.group.{group}");
    }

    private void BringBack()
    {
        Keyboard.Change(KeyChoice.Default);
        Go(() => ShowKeys());
        Say(Texts["keys.are-back"]);
    }
}
