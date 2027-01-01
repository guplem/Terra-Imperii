using System.Globalization;
using Godot;
using Terra.Play.Panels;

namespace Terra.Game.Interface;

/// <summary>
/// An exact number that the player chooses: its name, a slider for a quick change and a field to write it. The number goes to the
/// rules when the player lets go of the knob or leaves the field, so one change is one order.
/// </summary>
internal sealed partial class NumberSlider : HBoxContainer
{
    private const float FieldWide = 54;
    private const float FieldHigh = 28;
    private const float SliderWide = 110;

    // The keys and a click beside the knob have no end, so the change waits for a moment.
    private const float SecondsToSend = 0.4f;
    private readonly StoneSlider _slider;
    private readonly LineEdit _field;
    private readonly Action<int> _chosen;
    private readonly Godot.Timer _wait = new() { OneShot = true, WaitTime = SecondsToSend };
    private readonly int _most;
    private int _number;
    private bool _isHeld;

    public NumberSlider()
        : this("", new Control(), 0, 1, _ => { })
    {
    }

    /// <param name="name">For a robot: the field has this name, and the slider has it with "Slider" behind it.</param>
    /// <param name="title">What the number is for. It takes the free room.</param>
    /// <param name="number">The number of now.</param>
    /// <param name="most">The highest one.</param>
    /// <param name="chosen">The player chose another number.</param>
    /// <param name="usual">The usual number has a mark below the line, and the knob stops there.</param>
    public NumberSlider(string name, Control title, int number, int most, Action<int> chosen, int? usual = null)
    {
        (_number, _most, _chosen) = (number, most, chosen);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 8);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _slider = new StoneSlider(name, number, most, 1, SliderWide) { Name = $"{name}Slider", SizeFlagsHorizontal = SizeFlags.ShrinkEnd, Mark = usual };
        _field = Style.Field($"{number}", 4, FieldWide);
        (_field.Name, _field.Alignment, _field.CustomMinimumSize, _field.SizeFlagsVertical) = (name, HorizontalAlignment.Center, new(FieldWide, FieldHigh), SizeFlags.ShrinkCenter);
        _field.AddThemeFontSizeOverride("font_size", Style.Body);
        _field.SelectAllOnFocus = true;
        foreach (var part in (Control[])[title, _slider, _field])
        {
            AddChild(part);
        }
        AddChild(_wait);
        _wait.Timeout += Send;
        _slider.DragStarted += () => _isHeld = true;
        _slider.DragEnded += _ =>
        {
            _isHeld = false;

            // Else the arrows that move the camera would move the number too.
            _slider.ReleaseFocus();
            Send();
        };
        _slider.ValueChanged += _ =>
        {
            var value = _isHeld ? _slider.Snap() : _slider.Value;
            _field.Text = $"{(int)value}";
            Moved?.Invoke((int)value);
            if (!_isHeld)
            {
                _wait.Start();
            }
        };
        _field.TextChanged += text =>
        {
            if (ExactNumber.Digits(text) is var digits && digits != text)
            {
                _field.Text = digits;
                _field.CaretColumn = digits.Length;
            }
            if (ExactNumber.Of(_field.Text, _most) is { } written)
            {
                Moved?.Invoke(written);
            }
        };
        _field.TextSubmitted += _ => _field.ReleaseFocus();
        _field.FocusExited += () =>
        {
            Show(ExactNumber.Of(_field.Text, _most) ?? _number);
            Send();
        };
    }

    /// <summary>The number below the finger or in the field, before it counts. So a panel can say what it would mean.</summary>
    public event Action<int>? Moved;

    /// <summary>The player moves the knob or writes now, so nothing may make this control again.</summary>
    public bool IsBusy => _isHeld || !_wait.IsStopped() || _field.HasFocus();

    /// <summary>Shows the number of the rules. What the player changes now stays.</summary>
    public void Set(int number)
    {
        if (IsBusy || number == _number)
        {
            return;
        }
        _number = number;
        Show(number);
    }

    // A click beside the field ends it before that click does its work, because the buttons of a panel and the world never take the keyboard.
    public override void _Input(InputEvent @event)
    {
        if (!_field.HasFocus())
        {
            return;
        }
        if (@event is InputEventMouseButton { Pressed: true } click && !_field.GetGlobalRect().HasPoint(click.Position))
        {
            _field.ReleaseFocus();
        }
        if (@event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Show(_number);
            _field.ReleaseFocus();
            GetViewport().SetInputAsHandled();
        }
    }

    // The panel can go in the moment before the change is sent.
    public override void _ExitTree()
    {
        if (!_wait.IsStopped())
        {
            Send();
        }
    }

    private void Show(int number)
    {
        _slider.SetValueNoSignal(number);
        _slider.QueueRedraw();
        _field.Text = number.ToString(CultureInfo.InvariantCulture);
    }

    private void Send()
    {
        _wait.Stop();
        if ((int)_slider.Value is var number && number != _number)
        {
            _number = number;
            _chosen(number);
        }
    }
}
