using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>One land of the list on the page of a new game: a small round map, and its name.</summary>
internal sealed partial class LandCard : PanelContainer
{
    public const float Width = 200;
    public const float Height = 56;

    // The ground begins before the title of the page, so that the pictures stand in line with it.
    private const int Edge = 12;

    private const float PictureSide = 42;

    private readonly StoneButton _button;
    private readonly TextureRect _picture;
    private readonly Label _name;
    private static Shader? _round;
    private bool _wasPressed;

    public LandCard()
        : this(GameSetup.NewLand, Shell.Language.Texts, () => { })
    {
    }

    /// <param name="place">The name of the map, or "new".</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="goOn">Gives the keyboard to the button that starts the game.</param>
    public LandCard(string place, Texts texts, Action goOn)
    {
        Place = place;
        CustomMinimumSize = new(Width, Height);
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        _button = new StoneButton($"menu.place.{place}", "", () => { }, Style.Part, ButtonKind.Quiet);
        _button.FocusEntered += () => Chosen?.Invoke();
        _button.GuiInput += input =>
        {
            var isTwice = input is InputEventMouseButton { DoubleClick: true, ButtonIndex: MouseButton.Left };
            var isEnter = input.IsActionPressed("ui_accept");
            var press = LandPresses.Of(isEnter, isTwice, _wasPressed);
            if (press == LandPress.Stray)
            {
                // The first click of a double click on "New game" opened this page. The second one chooses nothing.
                _button.AcceptEvent();
                Strayed?.Invoke();
                return;
            }
            if (input is InputEventMouseButton { Pressed: true, DoubleClick: false, ButtonIndex: MouseButton.Left })
            {
                _wasPressed = true;
                Pressed?.Invoke();
            }
            if (press == LandPress.GoToStart)
            {
                _button.AcceptEvent();
                goOn();
            }
            else if ((input.IsActionPressed("ui_up", true) ? -1 : input.IsActionPressed("ui_down", true) ? 1 : 0) is var step and not 0 && Moved?.Invoke(step) == true)
            {
                _button.AcceptEvent();
            }
        };
        var ground = Style.Quiet(new MarginContainer());
        ground.AddThemeConstantOverride("margin_left", -Edge);
        ground.AddChild(_button);
        AddChild(ground);

        _picture = Style.Quiet(new TextureRect
        {
            CustomMinimumSize = new(PictureSide, PictureSide),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });
        _picture.Material = new ShaderMaterial { Shader = _round ??= GD.Load<Shader>("res://Saves/round.gdshader") };
        _picture.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _name = Style.Text(texts[$"place.{place}"], Style.Part, Style.Ink, true);
        _name.SizeFlagsVertical = SizeFlags.ShrinkCenter;

        // An empty round place for a land that the player does not know.
        var seat = Style.Quiet(new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        seat.AddThemeStyleboxOverride("panel", Style.Box(Style.Hollow, Style.Hollow, (int)PictureSide / 2, 0));
        seat.AddChild(_picture);
        AddChild(Style.Row(14, seat, _name));
        IsChosen = false;
    }

    /// <summary>The player chose this card, with the mouse or with the keys.</summary>
    public event Action? Chosen;

    /// <summary>An arrow goes to the card before (-1) or after (1). It is false at the end of the list.</summary>
    public event Func<int, bool>? Moved;

    /// <summary>The first press of the mouse here. The player means this card, also when a second one follows.</summary>
    public event Action? Pressed;

    /// <summary>A click was meant for another page.</summary>
    public event Action? Strayed;

    public string Place { get; }

    public Texture2D? Picture
    {
        get => _picture.Texture;
        set => _picture.Texture = value;
    }

    /// <summary>The keyboard comes back only to the chosen card, so a way through the page never changes the choice.</summary>
    public bool IsChosen
    {
        get => _button.IsActive;
        set
        {
            (_button.IsActive, _button.FocusMode) = (value, value ? FocusModeEnum.All : FocusModeEnum.Click);
            _name.AddThemeColorOverride("font_color", value ? Style.TerracottaDark : Style.Ink);
        }
    }

    /// <summary>The part of the card that has the keyboard.</summary>
    public Control Holder => _button;

    /// <summary>Gives the keyboard to this card.</summary>
    public void Hold() => _button.CallDeferred(Control.MethodName.GrabFocus, !MenuLayer.IsByKey);
}
