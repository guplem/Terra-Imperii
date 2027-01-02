using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// The version of the game, small and quiet, in the start menu and in the menu of the play. When a newer one exists, it becomes light and has the amber "!"
/// of a thing that waits for the player. A click says more.
/// </summary>
internal sealed partial class VersionMark : Button
{
    public const string PartName = "menu.version";
    private const float Edge = 14;
    private const float Around = 9;
    private const float SignSide = 16;
    private readonly Glyph _sign = new(Sign.Warning, SignSide, Style.Care) { Visible = false };
    private readonly bool _isOnPage;
    private bool? _isNew;

    /// <param name="press">Opens the words about the version.</param>
    /// <param name="isOnPage">It stands on a light page, so it needs no dark ground.</param>
    public VersionMark(Action press, bool isOnPage = false)
    {
        (Name, Text, _isOnPage) = ("VersionMark", isOnPage ? Hud.NameWithVersion : Hud.Version, isOnPage);
        AddThemeFontSizeOverride("font_size", Style.Small);
        AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        FocusMode = isOnPage ? FocusModeEnum.All : FocusModeEnum.None;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddChild(_sign, false, InternalMode.Back);
        _sign.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
        (_sign.OffsetLeft, _sign.OffsetRight, _sign.OffsetTop, _sign.OffsetBottom) = (Around, Around + SignSide, -SignSide / 2, SignSide / 2);
        if (UpdateChecker.Desk is null)
        {
            // A copy that nobody installed has no updates.
            (MouseFilter, FocusMode) = (MouseFilterEnum.Ignore, FocusModeEnum.None);
        }
        else
        {
            MouseDefaultCursorShape = CursorShape.PointingHand;
            Pressed += press;
        }
        Look();
    }

    public VersionMark()
        : this(() => { })
    {
    }

    /// <summary>Puts it at the lower left corner of the screen.</summary>
    public VersionMark InCorner()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.Minsize, (int)Edge);
        GrowVertical = GrowDirection.Begin;
        return this;
    }

    public override void _Process(double delta) => Look();

    private void Look()
    {
        var version = UpdateChecker.Desk?.State is { Step: not UpdateStep.None } state ? state.Version : null;
        if (_isNew == version is not null)
        {
            return;
        }
        _isNew = version is not null;
        _sign.Visible = version is not null;
        AccessibilityName = version is null ? Hud.NameWithVersion : $"{Hud.NameWithVersion}. {Shell.Language.Texts["update.title"]}";
        var ink = _isOnPage ? Style.SoftInk : Style.Marble;
        foreach (var look in (string[])["normal", "hover", "pressed"])
        {
            var isNear = look != "normal";
            var ground = version is not null ? Style.Box(isNear ? Style.StoneLight : Style.Marble, Style.Care)
                : _isOnPage ? Style.Box(new Color(Style.Ink, isNear && UpdateChecker.Desk is not null ? 0.08f : 0), Colors.Transparent)
                : Style.Box(new Color(Style.Ink, isNear ? 0.8f : 0.5f), new Color(Style.BronzeLight, 0.35f));
            (ground.ContentMarginLeft, ground.ContentMarginRight) = (version is null ? Around : Around + SignSide + 5, Around);
            (ground.ContentMarginTop, ground.ContentMarginBottom) = (2, 3);
            AddThemeStyleboxOverride(look, ground);
        }
        foreach (var color in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(color, version is null ? ink : Style.Ink);
        }
        ResetSize();
    }
}
