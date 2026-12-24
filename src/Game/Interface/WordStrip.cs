using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// Words over the world: a message, the pause, or the keys of a led body. The dark strip makes them easy to read over
/// bright grass and over snow, and it never looks like a panel with buttons.
/// </summary>
internal sealed partial class WordStrip : PanelContainer
{
    private const float Strength = 0.66f;
    private const float Swiftness = 28;
    private const float Ends = 14;
    private readonly Label _label;
    private Vector2 _place;
    private bool _isNew = true;

    public WordStrip()
        : this(Style.Body)
    {
    }

    public WordStrip(int size, bool isTitle = false)
    {
        var box = Style.Box(new Color(Style.Ink, Strength), new Color(Style.BronzeLight, 0.35f));
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (Ends, Ends, 4, 5);
        AddThemeStyleboxOverride("panel", box);
        _label = Style.Text("", size, Style.Marble, isTitle);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_label);
        Style.Quiet(this);
        Visible = false;
    }

    /// <summary>No words, no strip.</summary>
    public string Text
    {
        get => _label.Text;
        set
        {
            if (_label.Text == value)
            {
                return;
            }
            _label.Text = value;
            _isNew = true;
            Visible = value.Length > 0;
            ResetSize();
        }
    }

    /// <summary>Words that are wider than the room break into lines.</summary>
    public void FitIn(float room)
    {
        var font = _label.GetThemeFont("font");
        var words = font.GetStringSize(_label.Text, fontSize: _label.GetThemeFontSize("font_size")).X;
        var isWide = words + (2 * Ends) > room;
        _label.AutowrapMode = isWide ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
        _label.CustomMinimumSize = new(isWide ? Mathf.Max(0, room - (2 * Ends)) : 0, 0);
        ResetSize();
    }

    /// <summary>New words stand there at once. Words that the player already reads glide there, out of the way of a panel.</summary>
    public void GoTo(Vector2 place)
    {
        _place = place;
        if (_isNew || Modulate.A <= 0)
        {
            (Position, _isNew) = (place, false);
        }
    }

    public override void _Process(double delta)
    {
        if (!_isNew)
        {
            Position = Position.Lerp(_place, 1 - Mathf.Exp(-Swiftness * (float)delta));
        }
    }
}
