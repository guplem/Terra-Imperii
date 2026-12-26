using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Knowledge;

namespace Terra.Game.Interface;

/// <summary>The bottom right corner. It has only "Build", which never moves, and the menu of buildings opens there.</summary>
internal sealed partial class CommandCard : MarblePlate
{
    private const float Slot = 66;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Dictionary<KeyAction, SlotButton> _buttons = [];
    private readonly Dictionary<Design, SlotButton> _designs = [];
    private string _shape = "";
    private string? _learned;
    private KeyChoice? _shownKeys;

    public CommandCard(PlayState play, IconStudio studio)
        : base(11)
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

    public void Refresh()
    {
        IsOpen = _play.Mode != Mode.Leading;
        var isMenu = _play.HasMenu;
        HasWideTips = isMenu;
        if (isMenu)
        {
            // The city can forget the last building of the open page.
            _play.Turn(_play.Page);
        }
        var learned = BuildMenu.Learned(_play.World);
        if (learned != _learned && Arguments.Value("capture") is null)
        {
            _learned = learned;
            _studio.Prepare(Enumerable.Range(0, BuildMenu.Pages.Count).SelectMany(page => BuildMenu.PageOf(_play.World, page).Entries).Select(entry => entry.Design));
        }
        var shape = $"{isMenu}|{(isMenu ? _play.Page : 0)}|{_play.Mode == Mode.Replacing}|{(isMenu ? learned : "")}";
        if (shape != _shape || _shownKeys != Texts.Chosen)
        {
            (_shape, _shownKeys) = (shape, Texts.Chosen);
            _buttons.Clear();
            _designs.Clear();
            Style.Clear(this);
            AddChild(isMenu ? Menu() : new BuildButton(Texts, _play.ToggleMenu, _studio.Of(new Design(Culture.PeopleOf(_play.World).First(Role.Home)))));
        }
        foreach (var (action, button) in _buttons)
        {
            button.IsActive = _play.Mode == Mode.Placing && action == KeyActions.Of(_play.Held);
        }
        foreach (var (design, button) in _designs)
        {
            button.IsUnknown = KnowledgeRules.Check(_play.World, design, Ownership.FirstCity) == Refusal.NotKnown;
            button.Lacks = BuildMenu.LacksMaterial(_play.World, design) is { } material ? _studio.Of(material) : null;
        }
        ResetSize();
        var screen = GetViewportRect().Size;
        Position = new(screen.X - Size.X - 14, screen.Y - Size.Y - 14);
    }

    private VBoxContainer Menu()
    {
        var isChange = _play.Mode == Mode.Replacing;
        var page = BuildMenu.PageOf(_play.World, _play.Page);
        var grid = Style.Quiet(new GridContainer { Columns = BuildMenu.Columns });
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);

        // Each page has the same size, so the buttons stay in their place. The last corner closes the menu.
        foreach (var key in BuildMenu.Keys[..^1])
        {
            if (page.Of(key) is not { } design || KeyActions.Of(design) is not { } action || (isChange && !Replacing.CanBecome(design.Type)))
            {
                grid.AddChild(new EmptySlot(Slot));
                continue;
            }
            var button = new SlotButton(Slot, Texts.KeyOf(action), () => _play.Choose(design), _studio.Of(design)) { Tip = () => TipOf(design, action) };
            _buttons[action] = button;
            _designs[design] = button;
            grid.AddChild(button);
        }
        grid.AddChild(new SlotButton(Slot, "Esc", () => _play.SetMode(Mode.Normal), sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: "Esc") });
        List<Step> tabs = [];
        var open = -1;
        for (var i = 0; i < BuildMenu.Pages.Count; i++)
        {
            var number = i;
            if (BuildMenu.PageOf(_play.World, number).Entries.Count == 0)
            {
                continue;
            }
            open = i == _play.Page ? tabs.Count : open;
            tabs.Add(new(
                Texts[$"menu.{BuildMenu.Pages[i].Name}"], () => _play.Turn(number), $"Page{i}",
                () => new(Texts["menu.page"], Texts[BuildMenu.PagesHelp(_play.World)], Key: Texts.KeyOf(KeyActions.NextPage))));
        }
        var title = Style.Text(Texts[isChange ? "command.replace" : "command.build"], Style.Name, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Style.Column(6, Style.Row(8, title, Style.KeyChip(Texts.KeyOf(KeyActions.NextPage)), new Steps(tabs, open)), grid);
    }

    private Tip TipOf(Design design, KeyAction action)
    {
        var copies = 1;
        var fits = "";
        CostEstimate? work = null;
        if (_play.Mode == Mode.Replacing)
        {
            var change = _play.Change(design);
            copies = Math.Max(1, change.Fits.Count);
            work = change.Fits.Count > 0 ? _play.Work.Of(_play.World, change) : null;
            fits = change.Fits.Count == 0 && change.Refused.Count > 0
                ? Texts[Response.KeyOf(change.Refused[0].Reason)]
                : Texts["replace.fits", change.Fits.Count, change.Fits.Count + change.Refused.Count];
        }
        var missing = BuildMenu.Missing(_play.World, design, copies);
        var kind = BuildMenu.KindOf(_play.World, design);
        var cost = work ?? CostEstimates.Least(kind);
        var dear = CoinWords.TooDear(_play.World, Texts, cost);
        var unknown = KnowledgeWords.Missing(_play.World, Texts, design);
        var lacks = BuildMenu.LacksMaterial(_play.World, design) is { } material ? Texts[$"missing.{material}"] : null;
        return new(
            BuildingWords.Name(Texts, design),
            (design.People is { } people ? Texts.In(people) : Texts)[$"about.{design.Type}"],
            unknown is not null ? "" : string.Join('\n', new[] { lacks ?? (missing.Total > 0 ? Texts["missing.wait"] : null), dear }.OfType<string>()),
            fits.Length > 0 ? fits : unknown is null ? "" : $"{unknown}\n{Texts["knowledge.open"]}",
            Texts.KeyOf(action))
        {
            Goods = new([CoinWords.Priced(_play.World, Texts, GoodLines.Offer(Texts, kind, copies, missing, work), cost, work is null)]),
        };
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
        : this(48)
    {
    }

    public EmptySlot(float size)
    {
        CustomMinimumSize = new(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw() =>
        DrawStyleBox(Style.Box(new Color(Style.MarbleShade, 0.45f), Colors.Transparent, Style.Round, 0), new Rect2(Vector2.One, Size - (Vector2.One * 2)));
}

/// <summary>The name of a page of the menu. The open page has the color of a chosen button.</summary>
internal sealed partial class PageTab : PanelContainer
{
    private readonly Action _press;

    public PageTab()
        : this("", false, () => { })
    {
    }

    public PageTab(string text, bool isOpen, Action press, int size = Style.Small, Control? picture = null)
    {
        _press = press;
        void Paint(bool isLight)
        {
            var box = Style.Box(isOpen ? Style.StoneActive : isLight ? Style.StoneLight : Colors.Transparent, isOpen || isLight ? Style.Terracotta : Colors.Transparent);
            box.SetContentMarginAll(2);
            box.ContentMarginLeft = box.ContentMarginRight = 9;
            AddThemeStyleboxOverride("panel", box);
        }

        Paint(false);
        MouseEntered += () => Paint(true);
        MouseExited += () => Paint(false);
        MouseDefaultCursorShape = CursorShape.PointingHand;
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
