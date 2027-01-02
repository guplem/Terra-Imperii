using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Game.Updates;
using Terra.Sim.Achievements;

namespace Terra.Game.Saves;

/// <summary>The menu of the play: Esc opens it when nothing is selected. The time stops while it is open.</summary>
internal sealed partial class PauseMenu(PlayState play, SaveKeeper keeper) : MenuLayer
{
    public PauseMenu()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        base._Ready();
        (IsOpen, Visible) = (false, false);
        play.MenuAsked += Open;
        play.Said += text =>
        {
            if (IsOpen)
            {
                Say(text);
            }
        };
    }

    protected override Start? Current() => keeper.Now();

    protected override IReadOnlyList<string> Facts
    {
        get
        {
            try
            {
                return play.Describe?.Invoke() ?? [];
            }
            catch (Exception error)
            {
                // After an error of the rules the city can be half changed. Then a report matters most, so it goes on without this part.
                return [$"v{Hud.Version}, in a city. Its text failed: {error.GetType().Name}"];
            }
        }
    }

    protected override async Task<bool> CanLeave(Action leave)
    {
        if (await keeper.FinishSoftly())
        {
            return true;
        }
        Open();
        Interrupt(() => AskLoss(leave));
        return false;
    }

    /// <summary>The player closes the window. The menu opens only when the city cannot go to the disk.</summary>
    public void Quit() => Quit(null);

    protected override void Restart() => Quit(UpdateChecker.OpenNewVersion);

    private void Quit(Action? last) => Finish(() =>
    {
        // The other players hear why the city closes.
        Together.KeepOnly(null);
        Closing.Quit(GetTree(), last: last);
    });

    protected override void Back()
    {
        if (_isFirst)
        {
            Close();
            return;
        }
        base.Back();
    }

    protected override void ShowFirst()
    {
        _isFirst = true;
        void To(Action page) => Go(() =>
        {
            _isFirst = false;
            page();
        });
        if (Together.IsOn)
        {
            // Another city would leave the other players alone, so it needs the start menu.
            Page(
                Texts["menu.title"],
                [
                    Style.Paragraph(Texts["together.goes-on"], PageWidth, Style.Body, Style.SoftInk),
                    Choice("menu.go-on", Close, Style.Head, true),
                    .. Together.IsGuest ? (Control[])[] : [Item("menu.save", keeper.Save), Item("menu.export", () => AskExport(keeper.Export))],
                    Item("menu.achievements", () => To(() => ShowAchievements(play.World))),
                    Item("menu.options", () => To(ShowOptions)),
                    Item("menu.report", () => To(ShowReport)),
                    Item(Together.IsGuest ? "together.leave" : "together.close", () => Leave(() => null)),
                    Style.Paragraph(Texts[Together.IsGuest ? "together.leave.help" : "together.close.help"], PageWidth, Style.Body, Style.SoftInk),
                    .. Together.IsGuest || Together.Address.Length == 0 ? (Control[])[] : [Style.Paragraph(Texts["together.invite", Together.Address], PageWidth, Style.Body)],
                    new VersionMark(() => To(ShowVersion), true),
                ]);
            return;
        }
        Page(
            Texts["menu.title"],
            Choice("menu.go-on", Close, Style.Head, true),
            Style.Column(
                0,
                Item("menu.save", keeper.Save),
                Item("menu.load", () => To(ShowLoad)),
                Item("menu.export", () => AskExport(keeper.Export)),
                Item("menu.achievements", () => To(() => ShowAchievements(play.World))),
                Item("menu.options", () => To(ShowOptions)),
                Item("menu.report", () => To(ShowReport)),
                Item("menu.to-start", () => Leave(() => null)),
                Item("menu.save-quit", Quit)),
            new VersionMark(() => To(ShowVersion), true));
    }

    // The page of a win opens by itself. A key or a click that was meant for the city must not close it before the player
    // reads it.
    public override void _Input(InputEvent @event)
    {
        if (IsOpen && _deaf > 0 && !(@event is InputEventKey key && Keyboard.IsScreen(key)) && @event is (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        base._Input(@event);
    }

    public override void _Process(double delta) => _deaf -= delta;

    private const double Reflex = 1;
    private double _deaf;
    private bool _isFirst = true;

    /// <summary>Stops the time and shows a win. It is false when the menu is already open.</summary>
    public bool ShowWin(IReadOnlyList<Branch> branches, string city)
    {
        if (IsOpen)
        {
            return false;
        }
        _isFirst = true;
        _deaf = Reflex;
        Open(() => WinPage(branches, city, Close, () => Go(() =>
        {
            _isFirst = false;
            ShowAchievements(play.World);
        })));
        return true;
    }

    private void Open() => Open(ShowFirst);

    private void Open(Action page)
    {
        if (IsOpen)
        {
            return;
        }
        keeper.TakePicture();
        keeper.HeldSpeed = play.Clock.IsPaused ? 0 : play.Clock.Speed;
        play.Clock.IsPaused = true;
        play.Camera.SetProcess(false);
        play.Camera.SetProcessUnhandledInput(false);
        IsOpen = play.IsMenuOpen = true;
        Go(page);
    }

    private void Close()
    {
        IsOpen = play.IsMenuOpen = false;
        play.Clock.IsPaused = keeper.HeldSpeed == 0;
        keeper.HeldSpeed = null;
        keeper.ForgetPicture();
        play.Camera.SetProcess(true);
        play.Camera.SetProcessUnhandledInput(true);
    }

    private void Finish(Action leave)
    {
        if (keeper.Finish())
        {
            leave();
            return;
        }

        // The question takes the place of a page that waits for a new version.
        UpdateChecker.Desk?.Stop();
        Open();
        Interrupt(() => AskLoss(leave));
    }

    private void AskLoss(Action leave)
    {
        _isFirst = false;
        Page(
            Texts["saves.lost.ask"],
            Style.Sentence(Texts["saves.lost.help"], PageWidth, Style.Lead),
            Choice("menu.try-again", () => Finish(leave), Style.Head, true),
            Choice("menu.export", () => AskExport(keeper.Export)),
            Choice("menu.leave-lost", leave),
            Footer());
    }
}
