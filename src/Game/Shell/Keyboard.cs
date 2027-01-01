using Godot;
using Terra.Play.Keys;

namespace Terra.Game.Shell;

/// <summary>The keys that the player chose, and what the hands do on the keyboard now.</summary>
internal static class Keyboard
{
    private const string Section = "keys";
    private static readonly Dictionary<string, Key[]> Places = [];

    public static KeyChoice Choice { get; private set; } = KeyChoice.Read(name => Settings.Text(Section, name));

    /// <summary>The player writes into the line, so no held key moves anything.</summary>
    public static bool IsWriting { get; set; }

    /// <summary>The arrows always move, also after a change of the keys. Y is back.</summary>
    public static Vector2 Arrows => IsWriting ? Vector2.Zero : new(
        (Input.IsPhysicalKeyPressed(Key.Right) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Left) ? 1 : 0),
        (Input.IsPhysicalKeyPressed(Key.Down) ? 1 : 0) - (Input.IsPhysicalKeyPressed(Key.Up) ? 1 : 0));

    /// <summary>
    /// Says which keys of the player could not stay in this version, or nothing. It says it once: then the file has only the keys of now.
    /// </summary>
    public static string TakeLost()
    {
        if (Choice.Lost.Count == 0)
        {
            return "";
        }
        var words = Language.Texts["keys.lost", string.Join(", ", Choice.Lost.Select(key => Language.Texts[key]))];
        Settings.Set(Section, Choice.Write);
        Choice = KeyChoice.Read(name => Settings.Text(Section, name));
        return words;
    }

    /// <summary>The new keys work at once, and stay for the next start.</summary>
    public static void Change(KeyChoice choice)
    {
        Choice = Language.Texts.Chosen = choice;
        Settings.Set(Section, choice.Write);
    }

    /// <summary>
    /// The name of the pressed key. Its place counts, so the grid of the menu is a grid on each keyboard. The three signs
    /// have another place on each one, so there the sign counts, also on the number pad. The place of a letter stays a letter.
    /// </summary>
    public static string NameOf(InputEventKey key)
    {
        var place = key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode;
        return place is (>= Key.Key0 and <= Key.Key9) or (>= Key.A and <= Key.Z) ? place.ToString() : (key.Keycode, place) switch
        {
            (Key.Plus or Key.Equal, _) or (_, Key.KpAdd) => KeyNames.Plus,
            (Key.Minus, _) or (_, Key.KpSubtract) => KeyNames.Minus,
            (Key.Period, _) => KeyNames.Dot,
            (_, Key.Period) when IsDotOnLetter => KeyNames.Dot,
            _ => place.ToString(),
        };
    }

    /// <summary>The key does this action. With Ctrl or Alt, it belongs to another program or to a group.</summary>
    public static bool Is(InputEventKey key, KeyAction action) =>
        !key.CtrlPressed && !key.AltPressed && !key.MetaPressed && NameOf(key) == Choice[action];

    /// <summary>The keys that change between full screen and a window. They work everywhere, so each part that takes all keys asks this.</summary>
    public static bool IsScreen(InputEventKey key) =>
        !key.CtrlPressed && !key.MetaPressed && (key.AltPressed ? key.Keycode is Key.Enter or Key.KpEnter : NameOf(key) == KeyNames.Screen);

    public static float Axis(KeyAction more, KeyAction less) => (IsHeld(more) ? 1 : 0) - (IsHeld(less) ? 1 : 0);

    /// <summary>What the keyboard of the player prints at this place.</summary>
    public static string Printed(string name)
    {
        if (!Enum.TryParse<Key>(name == KeyNames.Dot && IsDotOnLetter ? nameof(Key.Period) : name, out var place))
        {
            return name;
        }
        var label = DisplayServer.KeyboardGetLabelFromPhysical(place);
        var shown = label == Key.None ? place : label;

        // Godot calls a sign by its English name, such as Comma. The player looks for the sign.
        return shown is > Key.Space and < Key.Special ? char.ConvertFromUtf32((int)shown).ToUpperInvariant() : OS.GetKeycodeString(shown);
    }

    // Dvorak and some others print the dot on the place of a letter, which has its own work. There, the usual place of the
    // dot does what the dot does, and the screen shows what is printed there.
    private static bool IsDotOnLetter
    {
        get
        {
            for (var place = Key.A; place <= Key.Z; place++)
            {
                if (DisplayServer.KeyboardGetLabelFromPhysical(place) == Key.Period)
                {
                    return true;
                }
            }
            return false;
        }
    }

    private static bool IsHeld(KeyAction action)
    {
        if (IsWriting)
        {
            return false;
        }
        var name = Choice[action];
        if (name == KeyNames.Dot && IsDotOnLetter)
        {
            return Input.IsPhysicalKeyPressed(Key.Period);
        }
        if (!Places.TryGetValue(name, out var keys))
        {
            Places[name] = keys = name switch
            {
                KeyNames.Plus => [Key.Plus, Key.Equal, Key.KpAdd],
                KeyNames.Minus => [Key.Minus, Key.KpSubtract],
                KeyNames.Dot => [Key.Period],
                _ => [Enum.Parse<Key>(name)],
            };
        }
        return name is KeyNames.Plus or KeyNames.Minus or KeyNames.Dot
            ? keys.Any(key => Input.IsKeyPressed(key))
            : Input.IsPhysicalKeyPressed(keys[0]);
    }
}
