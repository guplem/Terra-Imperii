using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Knowledge;

namespace Terra.Game.Interface;

/// <summary>The buttons at the bottom right: the commands of the selection, or the menu of buildings in a grid.</summary>
internal sealed partial class CommandCard : MarblePlate
{
    private const float Slot = 66;
    private const float Gap = 4;
    private const float Border = 36;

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
    /// Builds the menu and the buttons of a group one time while the game loads, and removes them. The first time takes
    /// much longer than the next ones, so the player must not wait for it.
    /// </summary>
    public void Prepare()
    {
        foreach (var part in (Control[])[Menu(), Row(Enum.GetValues<Command>())])
        {
            AddChild(part);
            ResetSize();
            part.Free();
        }
        _buttons.Clear();
        _designs.Clear();
    }

    /// <summary>The width beside the panel of the selection. With large letters, the buttons need two rows.</summary>
    public float Room { get; set; } = float.MaxValue;

    private Texts Texts => _play.Texts;

    public void Refresh()
    {
        IsOpen = _play.Mode != Mode.Leading;
        var isMenu = _play.Mode is Mode.Menu or Mode.Placing or Mode.Replacing;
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
        var commands = isMenu ? [] : _play.Offered;
        var shape = $"{isMenu}|{(isMenu ? _play.Page : 0)}|{_play.Mode == Mode.Replacing}|{(isMenu ? learned : "")}|{string.Join(',', commands)}|{Columns}";
        if (shape != _shape || _shownKeys != Texts.Chosen)
        {
            (_shape, _shownKeys) = (shape, Texts.Chosen);
            _buttons.Clear();
            _designs.Clear();
            Style.Clear(this);
            AddChild(isMenu ? Menu() : Row(commands));
        }
        foreach (var (action, button) in _buttons)
        {
            button.IsActive = (_play.Mode == Mode.Placing && action == KeyActions.Of(_play.Held))
                || (!isMenu && ((Command[])[Command.Remember, Command.First]).Any(command => action == KeyActions.Of(command) && CommandOrders.IsOn(_play.World, command, _play.Selection.Active(_play.World))))
                || (_play.Mode == Mode.GivingWork && !isMenu && action == KeyActions.Of(Command.GiveWork))
                || (_play.Mode == Mode.Attacking && !isMenu && action == KeyActions.Of(Command.Attack))
                || (_play.IsFollowOn && !isMenu && action == KeyActions.Of(Command.Center));
        }
        foreach (var (design, button) in _designs)
        {
            button.IsUnknown = KnowledgeRules.Check(_play.World, design, Ownership.FirstCity) == Refusal.NotKnown;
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
        var unknown = KnowledgeWords.Missing(_play.World, Texts, design);
        return new(
            BuildingWords.Name(Texts, design),
            (design.People is { } people ? Texts.In(people) : Texts)[$"about.{design.Type}"],
            missing.Total > 0 && unknown is null ? Texts["missing.wait"] : "",
            fits.Length > 0 ? fits : unknown is null ? "" : $"{unknown}\n{Texts["knowledge.open"]}",
            Texts.KeyOf(action))
        {
            Goods = new([.. new[] { GoodLines.Recipe(_play.World, Texts, kind), GoodLines.Costs(Texts, kind, copies, missing, work) }.OfType<GoodLine>()]),
        };
    }

    private Tip TipOf(Command command, KeyAction action)
    {
        var (title, body) = command == Command.Center
            ? _play.Following.Words(_play.World, Texts, _play.Selection.Active(_play.World))
            : (Texts[$"command.{command}"], Texts[$"command.{command}.help"]);
        return new(title, body, Key: Texts.KeyOf(action));
    }

    private int Columns => (int)Mathf.Clamp((Room - Border - 14) / (Slot + Gap), 3, 12);

    private GridContainer Row(IReadOnlyList<Command> commands)
    {
        var row = Style.Quiet(new GridContainer { Columns = Math.Min(Columns, commands.Count + 1) });
        row.AddThemeConstantOverride("h_separation", (int)Gap);
        row.AddThemeConstantOverride("v_separation", (int)Gap);
        foreach (var command in commands)
        {
            var action = KeyActions.Of(command);
            var button = new SlotButton(Slot, Texts.KeyOf(action), () => _play.Do(command), sign: Enum.Parse<Sign>($"{command}"))
            {
                IsBare = true,
                Tip = () => TipOf(command, action),
            };
            _buttons[action] = button;
            row.AddChild(button);
        }
        var build = new SlotButton(Slot, Texts.KeyOf(KeyActions.Build), _play.ToggleMenu, _studio.Of(new Design(Culture.PeopleOf(_play.World).First(Role.Home)))) { IsBare = true, Tip = () => new(Texts["command.build"], Texts["command.build.help"], Key: Texts.KeyOf(KeyActions.Build)) };
        _buttons[KeyActions.Build] = build;
        row.AddChild(build);
        return row;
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

    public PageTab(string text, bool isOpen, Action press, int size = Style.Small)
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
        AddChild(Style.Text(text, size, isOpen ? Style.Ink : Style.SoftInk));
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
