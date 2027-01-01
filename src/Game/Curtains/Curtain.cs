using Godot;
using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Play.Loading;
using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Curtains;

/// <summary>
/// The curtain itself: a cloth in the color of the people of the city. It comes in from the left and goes away to the right,
/// so it always moves forward. On it stand the drawn map of the land, its name, a tip and a bar.
/// </summary>
internal sealed partial class Curtain : CanvasLayer
{
    private const float SecondsIn = 0.5f;
    private const float SecondsOut = 0.6f;
    private const float SecondsToAppear = 0.35f;

    // The tip and the bar come one after another.
    private const float Between = 0.1f;

    // After a long picture, the curtain goes on from where it was. It never jumps.
    private const float LongestStep = 1 / 24f;

    private const float MapShare = 0.65f;

    // The room of the words and the bar below the map.
    private const float BelowMap = 184;
    private const float UsualHeight = 760;
    private const float MostGrown = 1.6f;
    private const float TipWidth = 760;
    private const float BarWidth = 340;
    private const float BarHeight = 4;

    // The share of the way that the bar goes in a second, at the most.
    private const float FastestBar = 1.6f;

    private static string _lastTip = "";

    private readonly Control _all = new();
    private readonly Control _sheet = new();
    private readonly ColorRect _cloth = new();
    private readonly ShaderMaterial _look = new() { Shader = GD.Load<Shader>("res://Curtains/cloth.gdshader") };
    private readonly CurtainEdge _left = new(false);
    private readonly CurtainEdge _right = new(true);
    private readonly Control _middle = new();
    private readonly TextureRect _map = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
    };

    private readonly ShaderMaterial _unknown = LandMap.Cover();
    private readonly Label _name = Words(Style.Page, true);
    private readonly Label _place = Words(Style.Lead);
    private readonly Label _tip = Words(Style.Name);
    private readonly Control _bar = new();

    // From 0 (left of the screen) over 1 (it covers all) to 2 (right of the screen).
    private float _way;
    private float _goal;
    private float _shown;
    private bool _isFilling;
    private float _covered;
    private Color _color = new("b4512f");
    private Color _wanted;
    private int _asked;
    private TaskCompletionSource? _arrival;
    private TaskCompletionSource? _full;
    private StudioOpening? _studio;

    // The bar and the logo are enough when the city is ready before the logo ends.
    private bool _hasWords = true;

    /// <summary>How much of the loading is done, from 0 to 1.</summary>
    public float Share { get; set; }

    /// <summary>The cloth is on its way.</summary>
    public bool IsMoving => _way != _goal;

    public override void _Ready()
    {
        // Over all menus and panels.
        Layer = 100;
        ProcessMode = ProcessModeEnum.Always;
        _wanted = _color;
        _all.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(Style.Quiet(_all));
        _all.AddChild(_sheet);
        _sheet.MouseFilter = Control.MouseFilterEnum.Stop;
        _cloth.Material = _look;
        _map.Material = _unknown;
        _bar.Draw += DrawBar;
        foreach (var part in (Control[])[_cloth, _left, _right, _middle])
        {
            _sheet.AddChild(Style.Quiet(part));
        }
        foreach (var part in (Control[])[_map, _name, _place, _tip, _bar])
        {
            _middle.AddChild(Style.Quiet(part));
        }
        _tip.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _all.Resized += Fit;
        Visible = false;
        Fit();
    }

    /// <summary>A new way begins. The curtain knows nothing about the next city yet.</summary>
    public void Begin()
    {
        (Share, _shown, _covered, _isFilling, _hasWords) = (0, 0, 0, false, true);
        _asked++;
        (_map.Texture, _name.Text, _place.Text) = (null, "", "");
        _lastTip = LoadingTips.Next(_lastTip, Random.Shared.Next());
        _tip.Text = Language.Texts[LoadingTips.Key(_lastTip), Terra.Sim.Core.Calendar.DaysPerSeason];
        foreach (var part in (Control[])[_map, _name, _place, _tip, _bar])
        {
            part.Modulate = Colors.Transparent;
        }
        Fit();
    }

    /// <summary>The program starts below the closed curtain.</summary>
    public void CloseAtOnce()
    {
        (_way, _goal, Visible) = (1, 1, true);
        Place();
    }

    /// <summary>The logo of the studio stands on the curtain, and then it goes away. This ends with it.</summary>
    public Task Studio { get; private set; } = Task.CompletedTask;

    /// <summary>The program starts with the logo of its studio. The bar is there from the first moment, and the words come later.</summary>
    public void ShowStudio()
    {
        var end = new TaskCompletionSource();
        (_studio, Studio, _hasWords) = (new(), end.Task, false);
        _studio.Ended += () =>
        {
            (_hasWords, _covered) = (!_isFilling, 0);
            Film.Mark("studio");
            end.TrySetResult();
        };
        _sheet.AddChild(_studio);
    }

    /// <summary>The player does not want to see the whole logo.</summary>
    public void SkipStudio() => _studio?.Skip();

    /// <summary>Comes in from the left. The task ends when it covers the screen.</summary>
    public Task Close()
    {
        (_way, Visible) = (0, true);
        return Go(1);
    }

    /// <summary>Goes away to the right.</summary>
    public async Task Open()
    {
        await Go(2);
        Visible = false;
        AudioBuses.Cover(0);
        _map.Texture = null;
        _studio?.QueueFree();
        _studio = null;
    }

    /// <summary>All is ready: the bar goes to its end. The task ends when the player sees it full.</summary>
    public Task Fill()
    {
        (Share, _isFilling) = (1, true);
        _full = new();
        return _full.Task;
    }

    /// <summary>This city comes. The curtain shows its name, its land and its color.</summary>
    public async void Tell(Start start)
    {
        var world = start.World;
        var kind = CivilizationKinds.Filled(Culture.Of(world));
        var place = LandSheet.PlaceOf(world);
        _wanted = new(kind.Palette!.Band);
        _name.Text = start.IsMenu ? "Terra Imperii" : SaveWords.Name(start.Header);
        _place.Text = start.IsMenu ? "" : place.Length > 0 ? Language.Texts[$"place.{place}"] : GameChoices.Of(world) is { } ? Language.Texts["place.new"] : "";

        // On a map to explore, the people know only the land around their first huts. The curtain tells no secret.
        LandMap.CoverUnknown(_unknown, KnownPaper.Of(Vision.Of(world), LandPreview.StartOf(world.All<SimLand>()[0].Component)), kind.Map!.Value);
        Fit();
        var asked = _asked;
        try
        {
            // The rules change their world soon, and the hand of the map still reads it then.
            var sheet = await LandSheet.Of(world.Copy([]), kind.Map.Value);
            if (IsInstanceValid(this) && asked == _asked)
            {
                _map.Texture = sheet;
            }
        }
        catch (Exception error)
        {
            // The curtain is good without the map, too.
            GD.PushWarning($"The curtain has no map: {error}");
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        var step = Mathf.Min((float)delta, LongestStep);
        _color = _color.Lerp(_wanted, Mathf.Min(1, step * 5));
        if (_way != _goal)
        {
            _way = Mathf.MoveToward(_way, _goal, step / (_goal > 1 ? SecondsOut : SecondsIn));
            Place();
            if (_way == _goal)
            {
                _arrival?.TrySetResult();
            }
        }
        _look.SetShaderParameter("cloth", _color);
        if (_way == 1)
        {
            _covered += step;
            Appear(_map, 0, _hasWords && _map.Texture is not null, step);
            Appear(_name, 0, _hasWords && _name.Text.Length > 0, step);
            Appear(_place, Between, _hasWords && _place.Text.Length > 0, step);
            Appear(_tip, Between, _hasWords, step);
            Appear(_bar, 2 * Between, true, step);
        }
        FollowBar(step);
    }

    private void FollowBar(float step)
    {
        var before = _shown;
        var gap = Share - _shown;
        _shown = Mathf.Min(Share, _shown + Mathf.Min(FastestBar * (_isFilling ? 2.5f : 1) * step, _isFilling ? 1 : (gap * 6 * step) + 0.0004f));
        if (_shown != before)
        {
            _bar.QueueRedraw();
        }
        if (_isFilling && _shown >= 1)
        {
            _full?.TrySetResult();
        }
    }

    private void Appear(Control part, float after, bool isThere, float step)
    {
        if (isThere && _covered >= after && part.Modulate.A < 1)
        {
            part.Modulate = part.Modulate with { R = 1, G = 1, B = 1, A = Mathf.MoveToward(part.Modulate.A, 1, step / SecondsToAppear) };
        }
    }

    private Task Go(float goal)
    {
        _goal = goal;
        _arrival = new();
        return _arrival.Task;
    }

    // The way of the cloth is soft at its end, and quick at its start: the player who clicked sees an answer at once.
    private void Place()
    {
        var screen = _all.Size.X;
        var whole = screen + CurtainEdge.Shadow + CurtainEdge.Wide;
        var (part, from) = (_way % 1, _way >= 1 && _way < 2 ? 1 : 0);
        var soft = _way is 0 or 1 or 2 ? _way : from + (from == 0 ? 1 - Mathf.Pow(1 - part, 2.4f) : part * part * (3 - (2 * part)));
        var x = (soft - 1) * whole;
        _sheet.Position = new(x - CurtainEdge.Wide, 0);
        AudioBuses.Cover(Visible ? Mathf.Clamp(1 - Mathf.Abs(soft - 1), 0, 1) : 0);
        _look.SetShaderParameter("way", x);
    }

    private void Fit()
    {
        var screen = _all.Size;
        var wide = screen.X + (2 * CurtainEdge.Wide);
        (_sheet.Size, _cloth.Size) = (new(wide, screen.Y), new(wide, screen.Y));
        _look.SetShaderParameter("size", _cloth.Size);
        (_left.Size, _right.Size) = (new(CurtainEdge.Wide, screen.Y), new(CurtainEdge.Wide, screen.Y));
        _right.Position = new(wide - CurtainEdge.Wide, 0);

        // On a large screen, the words grow with the map.
        var grown = Mathf.Clamp(screen.Y / UsualHeight, 1, MostGrown);
        foreach (var (words, size) in ((Label, int)[])[(_name, Style.Page), (_place, Style.Lead), (_tip, Style.Name)])
        {
            words.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(size * grown));
        }

        // The map, the name, the tip and the bar stand below each other in the middle of the screen. Each one keeps its
        // room before it comes, so nothing moves.
        var side = screen.Y * MapShare;
        var middle = wide / 2;
        var y = (screen.Y - side - (BelowMap * grown)) / 2;
        Lay(_map, middle, ref y, new(side, side), 6 * grown);

        // A name with no place below it stands in the middle of the room for both.
        var lower = _place.Text.Length > 0 ? 0 : 14 * grown;
        y += lower;
        Lay(_name, middle, ref y, new(wide, 52 * grown), -lower);
        Lay(_place, middle, ref y, new(wide, 26 * grown), 16 * grown);
        Lay(_tip, middle, ref y, new(Mathf.Min(TipWidth * grown, screen.X - 40), 60 * grown), 20 * grown);
        Lay(_bar, middle, ref y, new Vector2(BarWidth, BarHeight) * grown, 0);
        Place();
    }

    private static void Lay(Control part, float middle, ref float y, Vector2 size, float below)
    {
        part.CustomMinimumSize = part is Label ? new(size.X, 0) : Vector2.Zero;
        (part.Position, part.Size) = (new(middle - (size.X / 2), y), size);
        y += size.Y + below;
    }

    private void DrawBar()
    {
        var size = _bar.Size;
        _bar.DrawRect(new(0, 0, size.X, size.Y), new Color(Style.Shadow, 0.35f));
        _bar.DrawRect(new(0, 0, size.X * _shown, size.Y), Style.BronzeLight);
    }

    private static Label Words(int size, bool isTitle = false)
    {
        var label = Style.Text("", size, Style.Marble, isTitle);
        (label.HorizontalAlignment, label.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        return label;
    }
}
