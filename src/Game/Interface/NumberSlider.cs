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
    public NumberSlider(string name, Control title, int number, int most, Action<int> chosen)
    {
        (_number, _most, _chosen) = (number, most, chosen);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 8);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _slider = new StoneSlider(name, number, most, 1, SliderWide) { Name = $"{name}Slider", SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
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
            Send();
        };
        _slider.ValueChanged += value =>
        {
            _field.Text = $"{(int)value}";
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
        };
        _field.TextSubmitted += _ => _field.ReleaseFocus();
        _field.FocusExited += () =>
        {
            _slider.SetValueNoSignal(ExactNumber.Of(_field.Text, _most) ?? _number);
            _slider.QueueRedraw();
            _field.Text = $"{(int)_slider.Value}";
            Send();
        };
    }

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
