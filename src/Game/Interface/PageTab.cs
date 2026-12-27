using Godot;

namespace Terra.Game.Interface;

/// <summary>One choice of a strip. The open one has the color of a chosen button.</summary>
internal sealed partial class PageTab : PanelContainer
{
    private readonly Action _press;

    public PageTab()
        : this("", false, () => { })
    {
    }

    public PageTab(string text, bool isOpen, Action press, int size = Style.Small, Control? picture = null, bool isLocked = false)
    {
        _press = press;
        void Paint(bool isLight)
        {
            var box = Style.Box(isOpen ? Style.StoneActive : isLight ? Style.StoneLight : Colors.Transparent, isOpen || isLight ? Style.Terracotta : Colors.Transparent);
            box.SetContentMarginAll(size > Style.Small ? 4 : 2);
            box.ContentMarginLeft = box.ContentMarginRight = 9;
            AddThemeStyleboxOverride("panel", box);
        }

        Paint(false);
        if (!isLocked)
        {
            // A line around it would say: click me.
            MouseEntered += () => Paint(true);
            MouseExited += () => Paint(false);
            MouseDefaultCursorShape = CursorShape.PointingHand;
        }
        var words = Style.Text(text, size, isOpen ? Style.Ink : Style.SoftInk);
        AddChild(picture is null ? words : text.Length == 0 ? picture : Style.Row(5, picture, words));
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            _press();
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
