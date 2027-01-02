using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Game.Interface;

/// <summary>
/// The bottom right corner. It has only "Build", which never moves, and the menu of buildings opens there: the types as paper
/// tabs at its left side, and the stages of the city at the top.
/// </summary>
internal sealed partial class CommandCard : MarblePlate
{
    private const float LeastSlot = 66;
    private const float MostSlot = 96;

    // A small screen must have room for the card of a building above the menu.
    private const float SlotOfScreen = 0.11f;

    // The cross has air around it, but its arms must end where the grid ends.
    private const int CloseAir = 7;
    private const int Between = 6;
    private const float TabsTop = 10;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Dictionary<KeyAction, SlotButton> _buttons = [];
    private readonly Dictionary<Design, BuildingSlot> _designs = [];
    private TypeTabs? _tabs;
    private string _shape = "";
    private string? _learned;
    private KeyChoice? _shownKeys;

    public CommandCard(PlayState play, IconStudio studio)
        : base(TipLayer.Around)
    {
        (_play, _studio) = (play, studio);
        play.KeyUsed += action =>
        {
            if (_buttons.TryGetValue(action, out var button) && IsInstanceValid(button))
            {
                button.Flash();
            }
        };
        Visible = false;
    }

    public CommandCard()
        : this(null!, null!)
    {
    }

    /// <summary>
    /// Builds the menu one time while the game loads, and removes it. The first time takes
    /// much longer than the next ones, so the player must not wait for it.
    /// </summary>
    public void Prepare()
    {
        var menu = Menu();
        AddChild(menu);
        ResetSize();
        menu.Free();
        _buttons.Clear();
        _designs.Clear();
    }

    private Texts Texts => _play.Texts;

    /// <summary>The tabs stand out at the left side of the plate.</summary>
    public override Rect2 Whole => _tabs is null ? GetRect() : GetRect().GrowSide(Side.Left, TypeTabs.Out);

    public void Refresh()
    {
        IsOpen = _play.Mode != Mode.Leading;
        var isMenu = _play.HasMenu;
        HasWideTips = isMenu;
        var learned = BuildMenu.Learned(_play.World);
        if (learned != _learned && Arguments.Value("capture") is null)
        {
            _learned = learned;
            _studio.Prepare(BuildMenu.All(_play.World));
            _studio.Prepare(BuildMenu.All(_play.World).Select(design => MenuSigns.Of(_play.World, design).Good).Where(good => good != Good.None).Distinct());
        }
        var shape = isMenu ? $"{_play.Menu.Type}|{_play.Menu.Stage}|{_play.Menu.Better}|{_play.Mode == Mode.Replacing}|{StageRules.Last(_play.World)}|{learned}|{GetViewportRect().Size}" : "";
        if (shape != _shape || _shownKeys != Texts.Chosen || GetChildCount() == 0)
        {
            (_shape, _shownKeys, _tabs) = (shape, Texts.Chosen, null);
            _buttons.Clear();
            _designs.Clear();
            Style.Clear(this);
            AddChild(isMenu ? Menu() : new BuildButton(Texts, _play.ToggleMenu, _studio.Of(new Design(Culture.PeopleOf(_play.World).First(Role.Home)))));
            if (isMenu)
            {
                _tabs = new TypeTabs(_play, GetCombinedMinimumSize().Y - TabsTop);

                // The plate gives each control of its own the whole room, so the tabs hang on a point.
                var side = new Node2D { Position = new(-TypeTabs.Out, TabsTop) };
                side.AddChild(_tabs);
                AddChild(side);
            }
        }
        _play.Pointed = null;
        foreach (var (design, slot) in _designs)
        {
            if (slot.Button.IsHovered)
            {
                _play.Pointed = design;
            }
            slot.Button.IsActive = _play.Mode == Mode.Placing && design == _play.Held;
            var marks = _play.Menu.MarksOf(design);
            slot.Show(marks, marks.Lacks is { } material ? _studio.Of(material) : null);
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = new(screen.X - Size.X - 14, screen.Y - Size.Y - 14);
    }

    private VBoxContainer Menu()
    {
        var isChange = _play.Mode == Mode.Replacing;
        var menu = _play.Menu;
        var page = menu.Shown;
        var stages = menu.Stages.Select((stage, number) => new Step(
            Texts[$"stage.{stage.Name}"], () => menu.TakeStage(number), $"Stage{number}",
            () => TipOf(stage, number))
        {
            IsLocked = !StageRules.IsOpen(_play.World, number),
        });
        var title = Style.Text(Texts[isChange ? "command.replace" : $"menu.{menu.Type}"], Style.Part, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        // The longest name has room, so the menu and its tabs stay in their place.
        title.CustomMinimumSize = new(Enum.GetNames<MenuType>().Select(type => $"menu.{type}").Append("command.replace").Max(key => Style.Title.GetStringSize(Texts[key], fontSize: Style.Part).X), 0);
        var close = new SlotButton(24, "", () => _play.SetMode(Mode.Normal), sign: Sign.Close) { IsBare = true, Name = "MenuClose", Tip = () => new(Texts["command.close"], Key: "Esc") };

        // The same cap as the key of the tabs. It is small and close to the stages, because they come first.
        var letter = Style.KeyChip(Texts.KeyOf(KeyActions.NextStage), least: 0);
        var end = new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        end.AddThemeConstantOverride("margin_right", -CloseAir);
        end.AddChild(close);
        var top = Style.Row(8, title, Style.Row(4, new Steps([.. stages], menu.Stage, Style.Body), letter), end);

        // The grid is as wide as the card above the menu, so both have the same edges.
        var slot = new Vector2((TipLayer.CardWidth - (Between * (BuildMenu.Columns - 1))) / BuildMenu.Columns, Mathf.Round(Mathf.Clamp(GetViewportRect().Size.Y * SlotOfScreen, LeastSlot, MostSlot)));
        var grid = Style.Column(Between);
        HBoxContainer line = null!;

        // Each page has the same size, so the buttons stay in their place.
        foreach (var key in BuildMenu.Keys)
        {
            if (BuildMenu.Keys.IndexOf(key, StringComparison.Ordinal) % BuildMenu.Columns == 0)
            {
                grid.AddChild(line = Style.Row(Between));
            }
            var entry = page.FirstOrDefault(entry => entry.Key == key);
            if (entry == default || (isChange && !_play.CanBecome(entry.Design)))
            {
                line.AddChild(new EmptySlot(slot));
                continue;
            }
            var design = entry.Design;
            var action = KeyActions.Of(design)!;
            var button = new SlotButton(slot.Y, Texts.KeyOf(action), () => _play.Choose(design), _studio.Of(design)) { Name = $"Build{design.People}{design.Type}", Tip = () => TipOf(design, action), CustomMinimumSize = slot };
            _buttons[action] = button;
            _designs[design] = new(button, _play.World, _studio, design);
            line.AddChild(button);
        }
        return Style.Column(10, top, grid);
    }

    // The key opens only an open stage, so a closed one shows what it still needs in place of the key.
    private Tip TipOf(CityStage stage, int number)
    {
        var (name, help) = (Texts[$"stage.{stage.Name}"], Texts[$"stage.{stage.Name}.help"]);
        return StageWords.Need(_play.World, number) is { } need
            ? new(name, help) { Progress = new(Texts["stage.now", need.People, need.Wanted], Texts["stage.people"], new(need.People, need.Wanted)) }
            : new(name, help, Key: Texts.KeyOf(KeyActions.NextStage));
    }

    private Tip TipOf(Design design, KeyAction action)
    {
        var change = _play.Mode == Mode.Replacing ? _play.ChangeForCard(design) : null;
        var card = BuildingCards.Of(_play.World, Texts, design, change, change is { Fits.Count: > 0 } ? _play.Work.Of(_play.World, change) : null);
        return new(card.Name, Key: Texts.KeyOf(action)) { Card = card };
    }
}

/// <summary>The one button of the corner: a house, the word and the key.</summary>
internal sealed partial class BuildButton : Control, IKeyButton
{
    private const float Wide = 68;
    private const float High = 74;
    private const float Picture = 58;
    private readonly string _word;
    private readonly Action _press;
    private readonly Texture2D? _picture;
    private readonly Func<Tip> _tip;
    private bool _isHovered;
    private bool _isDown;

    public BuildButton(Texts texts, Action press, Texture2D? picture)
    {
        (_word, _press, _picture, KeyName) = (texts?["verb.Build"] ?? "", press, picture, texts?.KeyOf(KeyActions.Build) ?? "");
        _tip = () => new(texts!["command.build"], texts["command.build.help"], Key: KeyName);
        CustomMinimumSize = new(Mathf.Max(Wide, Style.WideOf(_word, Style.Small) + 6), High);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        AccessibilityName = _word;
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public BuildButton()
        : this(null!, () => { }, null)
    {
    }

    public string KeyName { get; }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            var isClick = _isDown && !click.Pressed && _isHovered;
            _isDown = click.Pressed;
            QueueRedraw();
            AcceptEvent();
            if (isClick)
            {
                _press();
            }
        }
    }

    public override void _Draw()
    {
        if (_isHovered || _isDown)
        {
            DrawStyleBox(Style.Box(_isDown ? Style.StoneDown : Style.StoneLight, Style.Terracotta), new Rect2(Vector2.Zero, Size).Grow(-1));
        }
        if (_picture is not null)
        {
            DrawTextureRect(_picture, new Rect2((Size.X - Picture) / 2, _isDown ? 1.5f : 0, Picture, Picture), false);
        }
        var font = GetThemeDefaultFont();
        DrawString(font, new(0, Size.Y - 5), _word, HorizontalAlignment.Center, Size.X, Style.Small, Style.Ink);
        var wide = Mathf.Min(Size.X, Mathf.Max(17, Style.WideOf(KeyName, Style.Small) + 8));
        DrawStyleBox(Style.Box(new Color(Style.StoneLight, 0.94f), new Color(Style.BronzeDark, 0.45f), 3), new Rect2(Size.X - wide, 0, wide, 18));
        DrawString(font, new(Size.X - wide, 14), KeyName, HorizontalAlignment.Center, wide, Style.Small, Style.SoftInk);
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        TipLayer.Show(on ? _tip : null, this);
    }
}

/// <summary>A place of the grid for a building that comes later.</summary>
internal sealed partial class EmptySlot : Control
{
    public EmptySlot()
        : this(new(48, 48))
    {
    }

    public EmptySlot(Vector2 size)
    {
        CustomMinimumSize = size;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw() =>
        DrawStyleBox(Style.Box(new Color(Style.MarbleShade, 0.45f), Colors.Transparent, Style.Round, 0), new Rect2(Vector2.One, Size - (Vector2.One * 2)));
}
