using Godot;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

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
    private string _shape = "";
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
        var commands = isMenu ? [] : Commands.Shared(_play.World, _play.Selection.Active(_play.World));
        var shape = $"{isMenu}|{(isMenu ? _play.Page : 0)}|{_play.Mode == Mode.Replacing}|{(isMenu ? BuildMenu.Learned(_play.World) : "")}|{string.Join(',', commands)}|{Columns}";
        if (shape != _shape || _shownKeys != Texts.Chosen)
        {
            (_shape, _shownKeys) = (shape, Texts.Chosen);
            _buttons.Clear();
            Style.Clear(this);
            AddChild(isMenu ? Menu() : Row(commands));
        }
        foreach (var (action, button) in _buttons)
        {
            button.IsActive = (_play.Mode == Mode.Placing && action == KeyActions.Of(_play.Held))
                || (_play.Mode == Mode.GivingWork && !isMenu && action == KeyActions.Of(Command.GiveWork));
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
            grid.AddChild(button);
        }
        grid.AddChild(new SlotButton(Slot, "Esc", () => _play.SetMode(Mode.Normal), sign: Sign.Close) { IsBare = true, Tip = () => new(Texts["command.close"], Key: "Esc") });
        List<Control> tabs = [];
        for (var i = 0; i < BuildMenu.Pages.Count; i++)
        {
            var number = i;
            if (BuildMenu.PageOf(_play.World, number).Entries.Count == 0)
            {
                continue;
            }
            tabs.Add(TipLayer.For(
                new PageTab(Texts[$"menu.{BuildMenu.Pages[i].Name}"], i == _play.Page, () => _play.Turn(number)) { Name = $"Page{i}" },
                () => new(Texts["menu.page"], Texts[BuildMenu.PagesHelp(_play.World)], Key: Texts.KeyOf(KeyActions.NextPage))));
        }
        var title = Style.Text(Texts[isChange ? "command.replace" : "command.build"], Style.Name, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return Style.Column(6, Style.Row(8, title, Style.KeyChip(Texts.KeyOf(KeyActions.NextPage)), new SlotStrip(tabs)), grid);
    }

    private Tip TipOf(Design design, KeyAction action)
    {
        var copies = 1;
        var fits = "";
        if (_play.Mode == Mode.Replacing)
        {
            var change = _play.Change(design);
            copies = Math.Max(1, change.Fits.Count);
            fits = change.Fits.Count == 0 && change.Refused.Count > 0
                ? Texts[Response.KeyOf(change.Refused[0].Reason)]
                : Texts["replace.fits", change.Fits.Count, change.Fits.Count + change.Refused.Count];
        }
        var missing = BuildMenu.Missing(_play.World, design, copies);
        var kind = BuildMenu.KindOf(_play.World, design);
        var recipe = BuildingWords.Recipe(_play.World, Texts, kind);
        return new(
            BuildingWords.Name(Texts, design),
            (design.People is { } people ? Texts.In(people) : Texts)[$"about.{design.Type}"] + (recipe is null ? "" : $"\n{recipe}"),
            BuildingWords.Costs(Texts, kind.Cost),
            fits.Length > 0 ? fits : KnowledgeWords.Missing(_play.World, Texts, design) is { } unknown ? unknown : missing.Total > 0 ? Texts["missing", BuildingWords.Price(Texts, missing)] : "",
            Texts.KeyOf(action));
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
                Tip = () => new(Texts[$"command.{command}"], Texts[$"command.{command}.help"], Key: Texts.KeyOf(action)),
            };
            _buttons[action] = button;
            row.AddChild(button);
        }
        var build = new SlotButton(Slot, Texts.KeyOf(KeyActions.Build), _play.ToggleMenu, _studio.Of(new Design(BuildingType.Hut))) { IsBare = true, Tip = () => new(Texts["command.build"], Texts["command.build.help"], Key: Texts.KeyOf(KeyActions.Build)) };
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
