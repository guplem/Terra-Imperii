using Godot;

namespace Terra.Game.Saves;

/// <summary>How a menu comes and goes.</summary>
internal abstract partial class MenuLayer
{
    private const float OpenSeconds = 0.16f;
    private const float CloseSeconds = 0.12f;
    private Tween? _fade;

    protected virtual float CloseTime => CloseSeconds;

    /// <summary>
    /// Opens or closes the menu with a short fade. A menu that closes is still on the screen for a moment, but it takes no
    /// key and no click, and the city already goes on.
    /// </summary>
    public bool IsOpen
    {
        get;
        protected set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            _all.MouseBehaviorRecursive = value ? Control.MouseBehaviorRecursiveEnum.Inherited : Control.MouseBehaviorRecursiveEnum.Disabled;
            _fade?.Kill();
            _fade = CreateTween();
            if (value)
            {
                _all.Modulate = Visible ? _all.Modulate : Colors.Transparent;
                Visible = true;
                _fade.TweenProperty(_all, "modulate", Colors.White, OpenSeconds);
                return;
            }
            GetViewport().GuiReleaseFocus();
            _fade.TweenProperty(_all, "modulate", new Color(1, 1, 1, 0), CloseTime);
            _fade.TweenCallback(Callable.From(() => Visible = false));
        }
    } = true;

    /// <summary>
    /// The player moves through the menu with the keys. Only then a ring shows where the keyboard is. After a click it
    /// would be one more frame that says nothing.
    /// </summary>
    public static bool IsByKey { get; private set; }

    private static void Notice(InputEvent @event) => IsByKey = @event switch
    {
        InputEventMouseButton => false,
        InputEventKey { Pressed: true } => IsByKey || ((string[])["ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev"]).Any(way => @event.IsActionPressed(way, true)),
        _ => IsByKey,
    };
}
