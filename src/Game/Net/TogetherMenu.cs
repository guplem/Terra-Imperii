using System.Globalization;
using Godot;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Net.Find;
using Terra.Net.Messages;
using Terra.Net.Sharing;
using Terra.Net.Wire;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;

namespace Terra.Game.Net;

/// <summary>Finds the city of another player, or opens the own one.</summary>
internal sealed partial class TogetherMenu : MenuLayer
{
    private const double SecondsBetweenLooks = 0.25;

    // More rows than these scroll, so the plate fits on a small screen.
    private const int MostRows = 3;
    private const float RowHeight = 44;

    // The first page makes them. A node that nobody shows would stay in the memory.
    private VBoxContainer _rows = null!;
    private ScrollContainer _list = null!;
    private Finder? _finder;
    private IReadOnlyList<FoundGame> _games = [];
    private double _sinceLook;
    private Guest? _guest;
    private Label? _progress;
    private int _tries;
    private bool _isOpening;
    private string _address = "";

    public override void _Ready()
    {
        base._Ready();
        Go(ShowFirst);
    }

    public override void _ExitTree()
    {
        _finder?.Dispose();
        _finder = null;
    }

    public override void _Process(double delta)
    {
        _sinceLook += delta;
        if (_finder is not null && _sinceLook >= SecondsBetweenLooks)
        {
            _sinceLook = 0;
            Show(_finder.Look());
        }
        if (_guest is not { } guest || _isOpening)
        {
            return;
        }
        if (guest.Ended is not null)
        {
            Fail(Together.WhyOver(guest));
            return;
        }
        if (_progress is not null && guest.Progress > 0)
        {
            _progress.Text = Texts["together.coming", (int)(guest.Progress * 100)];
        }
        if (guest.TakeCity() is { } city)
        {
            _isOpening = true;
            Leave(
                () =>
                {
                    try
                    {
                        return Together.Open(guest, city);
                    }
                    catch (SaveException error)
                    {
                        GD.PushWarning($"The city of the host did not open: {error}");
                        throw new MenuException(Texts["together.end.Damaged"]);
                    }
                },
                failed: () =>
                {
                    Stop();
                    Go(ShowFirst);
                });
        }
    }

    protected override Start? Current() => null;

    protected override void Back()
    {
        if (_isOpening)
        {
            return;
        }
        if (_guest is null && _finder is not null)
        {
            Return();
            return;
        }
        Stop();
        Go(ShowFirst);
    }

    protected override (string Title, string Begin) NewWords => ("together.new", "together.new.begin");

    protected override void Begin(GameChoices choices, string imperium) => Host(() => Session.New(choices, imperium));

    protected override void ShowFirst()
    {
        _finder ??= new();
        (_games, _sinceLook) = ([], SecondsBetweenLooks);
        _rows = Style.Column(6);
        _rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _rows.AddChild(Style.Paragraph(Texts["together.searching"], PageWidth, Style.Body, Style.SoftInk));
        _list = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new(PageWidth, RowHeight) };
        _list.AddChild(_rows);
        var name = Style.Field(Together.Name, PlayerNames.MostLetters);
        name.TextChanged += text => Together.Name = text;
        var address = Style.Field(_address, 60);
        address.PlaceholderText = Texts["together.address"];
        address.TextChanged += text => _address = text;
        address.TextSubmitted += _ => Go();
        void Go()
        {
            if (_address.Trim().Length == 0)
            {
                address.GrabFocus();
                return;
            }
            Join(_address);
        }
        address.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        List<Control> parts =
        [
            Style.Row(Style.Apart, Style.Text(Texts["together.name"], Style.Lead), name),
            Heading("together.found"),
            _list,
            Style.Row(8, address, Choice("together.join", Go, Style.Name)),
            Heading("together.host"),
        ];
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (Session.Folder.Newest is { Header: not null } save)
        {
            parts.Add(Choice("together.host-last", () => Host(() => Session.Open(save.Path))));
        }
        parts.Add(Choice("together.host-new", () =>
        {
            // The list of the other cities belongs to the page before.
            Stop();
            _finder?.Dispose();
            _finder = null;
            base.Go(ShowNew);
        }));
        parts.Add(Style.Sentence(Texts["together.help"], PageWidth, Style.Body, Style.SoftInk));
        parts.Add(Footer());
        Page(Texts["menu.together"], [.. parts]);
    }

    private static Label Heading(string key)
    {
        var label = Style.Text(Texts[key], Style.Part, Style.TerracottaDark, true);
        return label;
    }

    // The rows change only when a game changes. Else a click could miss its button.
    private void Show(IReadOnlyList<FoundGame> games)
    {
        if (games.SequenceEqual(_games))
        {
            return;
        }
        _games = games;
        Style.Clear(_rows);
        _list.CustomMinimumSize = new(PageWidth, RowHeight * Math.Clamp(games.Count, 1, MostRows));
        foreach (var game in games)
        {
            var isOther = game.Version != Hud.Version;
            _rows.AddChild(new StoneButton(
                "together.join-row",
                isOther ? Texts["together.row.version", game.Name, game.Version, Hud.Version]
                : game.IsFull ? Texts["together.row.full", game.Name]
                : Texts["together.row", game.Name, game.Players, Terra.Net.Sharing.Host.MostPlayers],
                () => Join(game.Address), isOther ? Style.Body : Style.Lead, !isOther && !game.IsFull)
            { Disabled = isOther || game.IsFull });
        }
        if (games.Count == 0)
        {
            _rows.AddChild(Style.Paragraph(Texts["together.searching"], PageWidth, Style.Body, Style.SoftInk));
        }
    }

    private void Host(Func<Start> city)
    {
        Leave(() =>
        {
            var start = city();
            try
            {
                return Together.Host(start);
            }
            catch (IOException error)
            {
                GD.PushWarning($"The city did not open to the network: {error}");
                throw new MenuException(Texts["together.no-port"]);
            }
        });
    }

    private async void Join(string address)
    {
        var attempt = ++_tries;
        _finder?.Dispose();
        _finder = null;
        _progress = Style.Text(Texts["together.joining"], Style.Lead);
        _progress.HorizontalAlignment = HorizontalAlignment.Center;
        Go(() => Page(Texts["menu.together"], _progress, Choice("together.cancel", Back)));
        IWire wire;
        try
        {
            wire = await TcpWire.Connect(address);
        }
        catch (IOException error)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"The connection failed: {error.Message}"));
            if (IsInstanceValid(this) && attempt == _tries)
            {
                Fail(Texts["together.unreachable"]);
            }
            return;
        }
        if (!IsInstanceValid(this) || attempt != _tries)
        {
            // The player already did something else.
            wire.Dispose();
            return;
        }
        _guest = Together.Join(wire);
    }

    private void Fail(string words)
    {
        Stop();
        Interrupt(ShowFirst);
        Say(words);
    }

    private void Stop()
    {
        _tries++;
        (_guest, _progress, _isOpening) = (null, null, false);
        Together.KeepOnly(null);
    }
}
