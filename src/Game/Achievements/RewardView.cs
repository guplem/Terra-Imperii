using Godot;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Moments;
using Terra.Game.Play;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Achievements;
using Terra.Sim.Achievements;

namespace Terra.Game.Achievements;

/// <summary>
/// Makes an achievement feel like a reward: the ring of light, the sound, a small shake, and a plate with a medal. The
/// plate never stops the game. A win opens one page of the menu, when the hands of the player are free.
/// </summary>
internal sealed partial class RewardView(PlayState play, Rewards rewards, PauseMenu menu, string city, Func<Vector2, float> height) : CanvasLayer
{
    private const float Top = 104;
    private const float Width = 330;
    private const float LeastWidth = 220;
    private const float AroundWords = 120;
    private const float SideWidth = 330;
    private const double Stays = 7;
    private const double BeforeWin = 2.5;
    private const float LeaveSlowness = 6;

    private readonly List<Achievement> _waiting = [];
    private MarblePlate? _plate;
    private MarblePlate? _here;
    private Tween? _life;
    private double _sinceReward;

    public RewardView()
        : this(null!, null!, null!, "", _ => 0)
    {
    }

    /// <summary>A plate is on the screen. A robot asks it.</summary>
    public bool IsShowing => _plate is { IsOpen: true };

    public override void _Ready()
    {
        Layer = 2;
        Visible = Arguments.HasPanels;

        // What the disk refused the last time comes to the profile now. The first time of each achievement stays.
        Remember([.. Rewards.Of(play.World)]);
    }

    public override void _ExitTree()
    {
        PlayerProfile.Keeper.Finish();
        if (PlayerProfile.Keeper.Problem is { } problem)
        {
            GD.PushWarning($"The profile was not saved: {problem.Message}");
        }
    }

    /// <summary>Looks at the world after a tick.</summary>
    public void Follow()
    {
        var news = rewards.Look(play.World);
        Remember(news);
        _waiting.AddRange(news);
    }

    public override void _Process(double delta)
    {
        if (Passage.IsBusy)
        {
            return;
        }
        _sinceReward += delta;
        var isReading = menu.IsOpen || play.IsPageOpen;
        if (_plate is not null && _plate.IsOpen == isReading)
        {
            // The rest of its time comes after the page.
            _plate.IsOpen = !isReading;
            Point(!isReading);
            if (isReading)
            {
                _life?.Pause();
            }
            else
            {
                _life?.Play();
            }
        }
        if (isReading)
        {
            // A menu hides the plate, and the plate would hide a page of the city with its close button. So all news waits,
            // and the time before a win begins again.
            _sinceReward = 0;
        }
        else if (!Visible)
        {
            // A film with no panels shows only the world, so it also has no ring and no shake.
            _waiting.Clear();
        }
        else if (_waiting.Count > 0 && _plate is null)
        {
            _sinceReward = 0;
            Celebrate([.. _waiting]);
            _waiting.Clear();
        }
        else if (_plate is null && _sinceReward >= BeforeWin && IsFree && rewards.NewWins(play.World) is { Count: > 0 } branches && menu.ShowWin(branches, city))
        {
            rewards.Saw(branches);
        }
    }

    // The player holds nothing, draws nothing and leads nobody.
    private bool IsFree => play.Mode == Mode.Normal && Input.GetMouseButtonMask() == 0 && play.Problem is null;

    private void Remember(IReadOnlyList<Achievement> news)
    {
        if (news.Count > 0)
        {
            PlayerProfile.Keeper.Give(Profile.Of(news, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), city, play.World.All<Won>().Select(item => item.Component.Branch)));
        }
    }

    private void Celebrate(IReadOnlyList<Achievement> news)
    {
        var eye = GetViewport().GetCamera3D().GlobalPosition;
        var at = play.Mode == Mode.Leading ? new(eye.X, eye.Z) : play.Camera.Target;
        Moments.Moments.Show(Moment.Achievement, new(at.X, height(at), at.Y));

        // A player who looks from far feels it too.
        Moments.Moments.Shake(Moment.Achievement.Shake, Moment.Achievement.Seconds / 2);

        // The page of the win speaks for its branch, so a plate for the same thing would be a second message. A player who
        // leads somebody gets the page only later.
        if (play.Mode != Mode.Leading)
        {
            var wins = rewards.NewWins(play.World);
            news = [.. news.Where(item => !wins.Contains(AchievementKinds.Of(item).Branch))];
        }
        if (news.Count == 0)
        {
            return;
        }
        var texts = play.Texts;
        var (title, text) = AchievementWords.Message(texts, news);
        var medal = new Medal(76, true);

        // Large letters leave a narrow middle, and the hint and the notices at both sides must stay free.
        var width = Mathf.Clamp(GetViewport().GetVisibleRect().Size.X - (2 * SideWidth) - AroundWords, LeastWidth, Width);
        var words = Style.Column(
            3,
            Style.Text(texts["achievements.reward"], Style.Body, Style.SoftInk),
            Style.Text(title, Style.Head, Style.TerracottaDark, true),
            Style.Paragraph(text, width, Style.Body));
        words.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var plate = _plate = Style.Quiet(new MarblePlate(14));
        plate.AddChild(Style.Row(16, medal, words));
        AddChild(plate);
        plate.ResetSize();
        plate.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        plate.GrowHorizontal = Control.GrowDirection.Both;
        plate.Position = new((plate.GetViewportRect().Size.X - plate.Size.X) / 2, Mathf.Max(Top, TopBar.End + 44));

        // One time, a small plate below its button says where all of them are.
        var here = _here = play.Mode != Mode.Leading && Lesson.Take("achievements", 1) ? BelowTheButton(texts["achievements.here"]) : null;
        Point(true);

        plate.Visible = false;
        plate.IsOpen = true;
        medal.Scale = Vector2.One * 0.3f;
        var tween = _life = plate.CreateTween();
        tween.TweenProperty(medal, "scale", Vector2.One, 0.7f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(Stays);
        tween.TweenCallback(Callable.From(() =>
        {
            // It goes more slowly than it hides from a page, because nobody asked for it.
            plate.Slowness = LeaveSlowness;
            plate.IsOpen = false;
            Point(false);
            (_plate, _here, _life) = (null, null, null);
        }));
        tween.TweenInterval(1);
        tween.TweenCallback(Callable.From(() =>
        {
            plate.QueueFree();
            here?.QueueFree();
        }));
    }

    private void Point(bool isOn)
    {
        _here?.IsOpen = isOn;
        play.Pointing = isOn && _here is not null ? _here.GetRect() : default;
    }

    private MarblePlate BelowTheButton(string text)
    {
        var plate = Style.Quiet(new MarblePlate(6) { Name = "AchievementsHere" });
        plate.AddChild(Style.Row(Style.Tight, new Glyph(Sign.Less, 14, Style.TerracottaDark), Style.Text(text, Style.Body)));
        AddChild(plate);
        plate.ResetSize();
        plate.Position = new(Mathf.Clamp(TopBar.Laurel - (plate.Size.X / 2), 0, plate.GetViewportRect().Size.X - plate.Size.X), TopBar.End + 6);
        plate.Visible = false;
        return plate;
    }
}
