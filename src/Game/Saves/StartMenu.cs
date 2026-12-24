using Godot;
using Terra.Game.Camera;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Play.Saves;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The first screen. The last city lives behind it, and the camera goes slowly around.</summary>
internal sealed partial class StartMenu(StrategyCamera camera) : MenuLayer
{
    private const float TurnInSecond = 0.012f;
    private const float HighestCredits = 580;
    private CameraView _view;

    public StartMenu()
        : this(null!)
    {
    }

    public override void _Ready()
    {
        base._Ready();
        var view = camera.View;
        _view = view with { Zoom = Mathf.Clamp(view.Zoom, 45, 110), Tilt = Mathf.Clamp(view.Tilt, 0.28f, 0.6f) };
        var version = new WordStrip(Style.Small) { Text = Hud.NameWithVersion };
        Root.AddChild(version);
        version.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, 14);
        Root.MoveChild(version, 0);
        Go(ShowFirst);
        Say(Together.TakeLastWords());
    }

    public override void _Process(double delta)
    {
        // It also holds the camera when somebody presses an arrow.
        _view = _view with { Turn = _view.Turn + (TurnInSecond * (float)delta) };
        camera.Show(_view);
    }

    protected override Start? Current() => null;

    protected override void ShowFirst()
    {
        List<Control> parts = [Style.Text("Terra Imperii", Style.Great, Style.TerracottaDark, true), new Ornament(true)];
        if (Session.Folder.Newest is { Header: { } header } save)
        {
            parts.Add(Choice("menu.continue", () => Open(save.Path), Style.Start, true));
            parts.Add(Centered(Style.Text($"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}", Style.Body, Style.SoftInk)));
            if (Session.Folder.HidesNewer)
            {
                // The player remembers a later moment, so the screen must say why it is not here.
                parts.Add(Style.Sentence(Texts["saves.skipped"], PageWidth, Style.Body, Style.Bad));
            }
        }
        else
        {
            parts.Add(Choice("menu.new", () => Go(ShowNew), Style.Start, true));
            if (Session.Folder.HidesNewer)
            {
                parts.Add(Style.Sentence(Texts["saves.none-good"], PageWidth, Style.Body, Style.Bad));
            }
        }
        List<Control> items = Session.Folder.Newest is { Header: not null } ? [Item("menu.new", () => Go(ShowNew))] : [];
        items.AddRange(
        [
            Item("menu.together", () => Lend(new TogetherMenu())),
            Item("menu.load", () => Go(ShowLoad)),
            Item("menu.achievements", () => Go(() => ShowAchievements(null))),
            Item("menu.options", () => Go(ShowOptions)),
            Item("menu.credits", () => Go(ShowCredits)),
            Item("menu.quit", () => Closing.Quit(GetTree())),
        ]);
        parts.Add(Style.Column(0, [.. items]));
        Page("", [.. parts]);
    }

    private void ShowCredits()
    {
        var high = Mathf.Min(PageRoom.Y - TitleHeight - FooterHeight, HighestCredits);
        var (list, footer) = (new CreditList(Texts), Footer());
        Page(Texts["menu.credits"], new ScrollPart(list) { CustomMinimumSize = new(CreditList.Whole + 20, high) }, footer);

        // "Back" stands at the left, so the nearest link above it would not be the last one.
        footer.FindChildren("*", owned: false).OfType<StoneButton>().First().FocusNeighborTop = list.End.GetPath();
    }
}
