using System.Globalization;
using Godot;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Game.Updates;
using Terra.Play.Keys;
using Terra.Play.Saves;
using Terra.Play.Words;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;

namespace Terra.Game.Saves;

/// <summary>
/// A menu over the city, as one plate with pages. The start menu and the menu of the play share the list of saves, the
/// new game and the options.
/// </summary>
internal abstract partial class MenuLayer : CanvasLayer
{
    protected const string RobotKey = "robot";
    protected const float PageWidth = 380;
    private const float PageBorder = 12;
    private const int PageMargin = 32;
    private const float AroundPage = 12;
    private const float BesideWidth = 620;

    /// <summary>The title of a page and the room below it.</summary>
    protected const float TitleHeight = 58;

    /// <summary>The line with the way back, and the room above it.</summary>
    protected const float FooterHeight = 58;

    private readonly Control _all = new();
    private readonly CenterContainer _middle = new();
    private readonly WordStrip _message = new(18, true);
    private readonly CenterContainer _said = new();
    private Action _page = () => { };
    private string? _title;

    protected static Texts Texts => Language.Texts;

    /// <summary>The first page.</summary>
    protected abstract void ShowFirst();

    /// <summary>The game of this scene, for a new scene in another language. Null is the start menu.</summary>
    protected abstract Start? Current();

    /// <summary>Another city comes, and the one of this moment saves itself first. It is false when the menu must ask the player.</summary>
    /// <param name="leave">What the menu does when the player wants to go on without the save.</param>
    protected virtual Task<bool> CanLeave(Action leave) => Task.FromResult(true);

    public override void _Ready()
    {
        Layer = 20;
        _all.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _all.MouseFilter = Control.MouseFilterEnum.Stop;
        AddChild(_all);
        AddBehind();
        _middle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _all.AddChild(Style.Quiet(_middle));
        _all.Resized += Fit;
        _middle.MinimumSizeChanged += Fit;
        Picture.ScreenSwitched += ShowSwitch;
        TreeExiting += () => Picture.ScreenSwitched -= ShowSwitch;
        _said.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        (_said.OffsetTop, _said.OffsetBottom) = (-106, -66);

        // Many lines grow up, because the hint of the sound stands below.
        _said.GrowVertical = Control.GrowDirection.Begin;
        _said.AddChild(_message);
        _all.AddChild(Style.Quiet(_said));
        _all.AddChild(new TipLayer());
    }

    // The keys of the city must not work behind a menu. The key of the sound and the one that saves still do.
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!IsOpen || @event is not InputEventKey key || Keyboard.Is(key, KeyActions.Music) || Keyboard.Is(key, KeyActions.Save))
        {
            return;
        }
        // Nothing else happens while the new version comes. Its page has the way out.
        if (key is { Pressed: true, Echo: false, Keycode: Key.Escape } && UpdateChecker.Desk is not { IsWanted: true })
        {
            Back();
        }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Esc: one page back.</summary>
    protected virtual void Back() => Go(_before ?? ShowFirst);

    // The page before this one, when it is not the first page. A page sets it after it is there.
    private Action? _before;

    protected Control Root => _all;

    /// <summary>The words of the page of a new game: its title, and the button that starts it.</summary>
    protected virtual (string Title, string Begin) NewWords => ("menu.new", "menu.begin");

    /// <summary>The page of a new game calls it. The menu of a shared city also opens the city to the other players.</summary>
    protected virtual void Begin(GameChoices choices, string imperium) => Leave(() => Session.New(choices, imperium));

    /// <summary>The room for the parts of a page on this screen, without its margins.</summary>
    protected Vector2 PageRoom => GetViewport().GetVisibleRect().Size - (Vector2.One * 2 * (AroundPage + PageMargin));

    // Large letters in a small window can make a page higher than the window. Then the page becomes smaller, because a
    // button outside of the screen helps nobody.
    private void Fit()
    {
        var room = _isBeside ? new(Mathf.Min(_all.Size.X, BesideWidth), _all.Size.Y) : _all.Size;
        var page = _middle.GetCombinedMinimumSize() + new Vector2(PageBorder, PageBorder);
        var scale = Mathf.Min(1, Mathf.Min(room.X / page.X, room.Y / page.Y));
        if (scale > 0)
        {
            _middle.Scale = Vector2.One * scale;
            (_middle.OffsetRight, _middle.OffsetBottom) = ((room.X / scale) - _all.Size.X, (room.Y / scale) - _all.Size.Y);
        }
    }

    private bool _isBeside;

    // The first page has buttons down to its foot, so the words stand beside it.
    protected void Say(string text)
    {
        _said.OffsetLeft = _isBeside ? BesideWidth : 0;
        _message.Text = text;
        _message.FitIn(_all.Size.X - _said.OffsetLeft - (2 * AroundPage));
    }

    protected void Go(Action page)
    {
        _page = page;
        _waiting = _asked = null;
        _before = null;
        Say("");
        page();
    }

    /// <summary>Shows a page also when the menu says "Loading" or a curtain covers it.</summary>
    protected void Interrupt(Action page)
    {
        _middle.Visible = true;
        Go(page);
    }

    /// <summary>The other menu has a way back, and this one waits behind it.</summary>
    protected void Lend(MenuLayer other)
    {
        _middle.Visible = false;
        Say("");
        other.Closed += () =>
        {
            other.QueueFree();
            Interrupt(ShowFirst);
        };
        AddChild(other);
    }

    /// <summary>The player goes back to the menu that opened this one.</summary>
    protected event Action? Closed;

    protected void Return() => Closed?.Invoke();

    /// <summary>
    /// Shows a column of controls on a plate. A page with no title is the first page of the game: it stands at the left,
    /// and the city is clear beside it.
    /// </summary>
    protected void Page(string title, params Control[] parts)
    {
        Style.Clear(_middle);
        var plate = new MarblePlate(PageMargin) { IsPage = true };
        _isBeside = title.Length == 0;
        IsShaded = !_isBeside;
        var column = Style.Column(10);
        if (title.Length > 0)
        {
            column.AddChild(Style.Row(Style.Apart, Style.Text(title, Style.Page, Style.TerracottaDark, true), new Ornament()));
        }
        foreach (var part in parts)
        {
            column.AddChild(part);
        }
        column.CustomMinimumSize = new(PageWidth, 0);
        plate.AddChild(column);
        _middle.AddChild(plate);
        if (_title is not null && _title != title)
        {
            // Another page. The same page with a new choice stays as it is, because it would blink.
            column.Modulate = Colors.Transparent;
            column.CreateTween().TweenProperty(column, "modulate", Colors.White, OpenSeconds);
        }
        _title = title;

        // A keyboard starts at the first part that it can use.
        column.FindChildren("*", owned: false).OfType<Control>().FirstOrDefault(part => part is StoneSlider or StoneButton { Disabled: false, IsAside: false })?.CallDeferred(Control.MethodName.GrabFocus, !IsByKey);
    }

    /// <summary>The last line of a page: the way back at the left, and what else the page can do at the right.</summary>
    protected Control Footer(params Control[] others)
    {
        var line = Style.Row(Style.Near, BackLink());
        line.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }));
        foreach (var other in others)
        {
            line.AddChild(other);
        }
        line.CustomMinimumSize = new(0, FooterHeight - 10);
        line.Alignment = BoxContainer.AlignmentMode.End;
        return line;
    }

    /// <summary>The way back, with the key that does the same.</summary>
    protected Control BackLink() => Style.Row(
        6,
        new StoneButton("menu.back", Texts["menu.back"], Back, Style.Part, ButtonKind.Quiet) { IsFlush = true, Sign = Sign.Left },
        Style.KeyChip("Esc"));

    /// <summary>The page is new, and the keyboard must stay where it was.</summary>
    private void Stay(string key) =>
        _middle.FindChildren("*", owned: false).OfType<Button>().LastOrDefault(button => RobotName(button) == key)?.CallDeferred(Control.MethodName.GrabFocus, !IsByKey);

    /// <summary>The name of a part of a menu for a robot, or null.</summary>
    public static string? RobotName(Node part) => part switch
    {
        StoneButton button => button.Key,
        VersionMark => VersionMark.PartName,
        KeyRow row => row.Key,
        StoneSlider slider => slider.Key,
        WebLink link => link.Key,
        StudioMark mark => mark.Key,
        LineEdit or TextEdit when part.HasMeta(RobotKey) => part.GetMeta(RobotKey).AsString(),
        _ => null,
    };

    private static StoneButton Wide(StoneButton button)
    {
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return button;
    }

    /// <summary>One line of a list of pages or acts.</summary>
    protected static StoneButton Item(string key, Action press) => new(key, Texts[key], press, Style.Part, ButtonKind.Row) { CustomMinimumSize = new(0, 42) };

    protected static StoneButton Choice(string key, Action press, int size = 19, bool isMain = false) => new(key, Texts[key], press, size, isMain);

    protected void Open(string file) => Leave(() => Session.Open(file));

    /// <summary>The way to another city. A bad file gives only a message, and the menu stays.</summary>
    /// <param name="next">Makes or opens the city, in another thread. Null is the start menu.</param>
    /// <param name="isAnother">The city of now goes to the disk first.</param>
    /// <param name="failed">Hears that the city did not come.</param>
    protected async void Leave(Func<Start?> next, bool isAnother = true, Action? failed = null)
    {
        if (Passage.IsBusy)
        {
            return;
        }
        if (!Passage.HasCurtain)
        {
            // The words need one picture before the work begins.
            _middle.Visible = false;
            Say(Texts["menu.loading"]);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        try
        {
            await Passage.Go(GetTree(), next, async start =>
            {
                if (isAnother && !await CanLeave(() => Leave(() => start, false)))
                {
                    return false;
                }
                if (start is { IsTrip: true } && Current() is { } city)
                {
                    // The city is on the disk now. After the test, it goes on at this moment.
                    Session.Waiting = city;
                }
                return true;
            });
        }
        catch (Exception error) when (error is SaveException or MenuException)
        {
            GD.PushWarning($"The city did not open: {error}");
            failed?.Invoke();
            _middle.Visible = true;
            _page();
            Say(error is SaveException save ? SaveWords.Problem(Texts, save.Problem) : error.Message);
        }
    }

    protected static Label Centered(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        return label;
    }
}

/// <summary>Another city cannot come. The message is for the player.</summary>
internal sealed class MenuException(string words) : Exception(words);
