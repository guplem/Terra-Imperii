using Godot;
using Terra.Play.Keys;

namespace Terra.Game.Interface;

/// <summary>One action of the page of the keys, with the key at its right side.</summary>
internal sealed partial class KeyRow : Button
{
    public KeyRow()
        : this(KeyActions.Pause, "", "", false, 0, () => { })
    {
    }

    public KeyRow(KeyAction action, string words, string key, bool isWaiting, float width, Action press)
    {
        Key = $"keys.{action.Name}";
        CustomMinimumSize = new(width, 40);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in (string[])["normal", "hover", "pressed", "focus"])
        {
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        }
        _ = new ButtonGround(this, ButtonKind.Row) { IsActive = isWaiting };
        var name = Style.Text(words, Style.Lead);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var row = Style.Row(8, name, Style.KeyChip(key, isWaiting));
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (row.OffsetLeft, row.OffsetRight) = (12, -8);
        var line = new PartLine();
        line.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        line.OffsetTop = -2;
        AddChild(line);
        AddChild(row);
        Pressed += press;
    }

    /// <summary>The name for a robot, such as "keys.Build".</summary>
    public string Key { get; }
}
