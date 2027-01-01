using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Cheats;
using Terra.Play.Keys;
using Terra.Sim.Cheats;

namespace Terra.Game.Interface;

/// <summary>
/// The line at the bottom: Enter opens it, Enter sends, Esc closes. Above it stands the list of the cheats, or the question
/// before the first one. The chat (#623) is the same line: it sends what has no `/` at its start.
/// </summary>
internal sealed partial class CheatPanel : MarblePlate
{
    private const float Margin = 14;
    private const float Widest = 470;
    private const float Narrowest = 300;
    private const int MostLetters = 80;

    private readonly PlayState _play;
    private readonly Control _top;
    private readonly SelectionPanel _selection;
    private readonly MarblePlate _commands;
    private readonly VBoxContainer _rows = new();
    private LineEdit _line = null!;
    private float _width;

    /// <summary>The list stands above the line, after this note or no note.</summary>
    private string? _list;
    private CheatKind? _asked;

    public CheatPanel(PlayState play, Control top, SelectionPanel selection, MarblePlate commands)
    {
        (_play, _top, _selection, _commands) = (play, top, selection, commands);
    }

    public CheatPanel()
        : this(null!, null!, null!, null!)
    {
    }

    public override void _Ready()
    {
        Visible = false;
        _rows.AddThemeConstantOverride("separation", 6);
        AddChild(_rows);
    }

    public override void _ExitTree() => Keyboard.IsWriting = false;

    public override void _Input(InputEvent @event)
    {
        if (IsOpen && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    // A field, a button with the focus and a page take Enter before it comes here.
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (IsOpen || @event is not InputEventKey { Pressed: true, Echo: false, CtrlPressed: false, AltPressed: false, MetaPressed: false } key
            || !IsFree)
        {
            return;
        }
        var name = Keyboard.NameOf(key);
        var chosen = Keyboard.Choice[KeyActions.Line];
        if (name == chosen || (chosen == nameof(Key.Enter) && name == nameof(Key.KpEnter)))
        {
            if (_play.HasCheats)
            {
                _play.Use(KeyActions.Line);
                Open();
                GetViewport().SetInputAsHandled();
            }
        }
        else if (!_play.HasCheats && key.Unicode == '/')
        {
            _play.Say(_play.Texts["refusal.NoCheats"]);
        }
    }

    public override void _Process(double delta)
    {
        if (!IsOpen)
        {
            return;
        }
        if (!IsFree)
        {
            Close();
            return;
        }
        Place();
    }

    private bool IsFree => !_play.IsMenuOpen && !_play.IsPageOpen && !_play.IsDealsOpen && _play.Board is null && _play.Problem is null;

    private void Open()
    {
        (_list, _asked) = (null, null);
        Keyboard.IsWriting = true;
        Show("");
        IsOpen = true;
    }

    private void Close()
    {
        Keyboard.IsWriting = false;
        GetViewport().GuiReleaseFocus();
        IsOpen = false;
    }

    private void Send(string text)
    {
        var entry = CheatLine.Read(text, _play.HasCheats);
        switch (entry.Kind)
        {
            case LineKind.Help or LineKind.Unknown:
                _list = entry.Kind == LineKind.Help ? "" : _play.Texts["cheat.unknown", text.Trim()];
                Show("");
                break;
            case LineKind.Cheat when _play.AsksBeforeCheat:
                _asked = entry.Cheat;
                Show("");
                break;
            case LineKind.Cheat:
                _play.Cheat(entry.Cheat);
                Close();
                break;
            default:
                Close();
                break;
        }
    }

    private void Show(string written)
    {
        foreach (var row in _rows.GetChildren())
        {
            _rows.RemoveChild(row);
            row.QueueFree();
        }
        var texts = _play.Texts;
        _width = Mathf.Min(Widest, GetViewportRect().Size.X - (2 * Margin)) - (2 * Margin);
        if (_asked is { } kind)
        {
            _rows.AddChild(Style.Sentence(texts["cheat.ask"], _width, Style.Lead));
            var answers = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            answers.AddThemeConstantOverride("separation", 10);
            var no = new StoneButton("cheat.no", texts["cheat.no"], Close, Style.Body);
            answers.AddChild(new StoneButton("cheat.yes", texts["cheat.yes"], () =>
            {
                _play.Cheat(kind);
                Close();
            }, Style.Body));
            answers.AddChild(no);
            _rows.AddChild(answers);

            // A second Enter by habit must not say yes.
            no.GrabFocus();
        }
        else
        {
            if (_list is { } note)
            {
                if (note.Length > 0)
                {
                    _rows.AddChild(Style.Sentence(note, _width));
                }
                _rows.AddChild(List());
            }
            _line = Style.Field(written, MostLetters, _width);
            _line.PlaceholderText = texts["cheat.hint"];
            _line.TextSubmitted += Send;

            // Tab would take the focus away, and the letters would move the camera.
            _line.FocusNext = _line.FocusPrevious = _line.GetPathTo(_line);
            _line.KeepEditingOnTextSubmit = true;
            _rows.AddChild(_line);
            _line.GrabFocus();
            _line.Edit();
        }
        ResetSize();
        Place();
    }

    private GridContainer List()
    {
        var list = new GridContainer { Columns = 2 };
        list.AddThemeConstantOverride("h_separation", 12);
        var words = CheatLine.List(_play.Texts);
        var first = words.Max(row => Style.Text(row.Word, Style.Small).GetMinimumSize().X);
        foreach (var (word, does) in words)
        {
            list.AddChild(Style.Text(word, Style.Small));
            list.AddChild(Style.Paragraph(does, _width - Mathf.Max(first, 110) - 12, Style.Small, Style.SoftInk));
        }
        return list;
    }

    // Beside the card of the selection and the list of actions. With no room there, it stands below the top bar.
    private void Place()
    {
        var screen = GetViewportRect().Size;
        var size = GetCombinedMinimumSize();
        var left = _selection.Plates.Where(plate => plate.IsOpen).Select(plate => plate.Whole.End.X).DefaultIfEmpty(0).Max() + Margin;
        var right = _commands.IsOpen ? _commands.Whole.Position.X - Margin : screen.X - Margin;
        var isBeside = right - left >= Mathf.Max(Narrowest, size.X);
        Size = size;
        Position = isBeside ? new(left, screen.Y - size.Y - Margin) : new((screen.X - size.X) / 2, _top.GetGlobalRect().End.Y + Margin);
    }
}
