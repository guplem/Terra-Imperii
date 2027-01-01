using Godot;
using Terra.Game.Shell;
using Terra.Play.Hearing;

namespace Terra.Game.Audio;

/// <summary>
/// Plays the pieces that <see cref="MusicPlan"/> chooses. It lives outside of the scene, so the music goes on when another
/// city comes.
/// </summary>
public sealed partial class MusicPlayer : Node
{
    private const float FadeSeconds = 4f;
    private const float Silent = -60f;

    private static MusicPlayer? _current;
    private static bool _isHeld;

    private readonly AudioStreamPlayer _player = new() { Bus = AudioBuses.Music };
    private readonly MusicDip _dip = new();
    private readonly MusicPlan _plan = new(MusicLibrary.PiecesOf, Random.Shared.NextDouble);
    private string? _loading;
    private Tween? _fade;

    // The scene of the city gives it. It must not keep an old city in the memory.
    private Func<double>? _hour;

    /// <summary>The file of the piece that plays now, or null in a silence. For a test.</summary>
    public static string? Piece => _current is { _player: { Playing: true } player } ? player.Stream.ResourcePath : null;

    /// <summary>How many times the music of a people began anew, and did not only go on. For a test.</summary>
    public static int Openings { get; private set; }

    /// <summary>
    /// The scene of a city begins. The same people keeps its piece or its silence. For another one, the current piece fades
    /// away first.
    /// </summary>
    /// <param name="tree">The game.</param>
    /// <param name="civilization">The name in the music library.</param>
    /// <param name="isMenu">The start menu, which the theme opens.</param>
    /// <param name="hour">The hour of the day in this city.</param>
    public static void Enter(SceneTree tree, string civilization, bool isMenu, Func<double> hour)
    {
        if (_current is null)
        {
            _current = new MusicPlayer();

            // The root is busy while its first scene appears.
            tree.Root.CallDeferred(Node.MethodName.AddChild, _current);
        }
        _current._hour = hour;
        Callable.From(() => _current?.Change(civilization, isMenu)).CallDeferred();
    }

    /// <summary>The scene of the city goes away, and its horns with it.</summary>
    public static void Leave()
    {
        if (_current is { } music)
        {
            music._hour = null;
            music._dip.EndCalls();
        }
    }

    /// <summary>The studio plays its own melody first. No piece begins meanwhile.</summary>
    public static void Hold(bool isHeld) => _isHeld = isHeld;

    /// <summary>A call for the player sounds, such as a horn. The music goes down by some decibels until its end.</summary>
    public static void GiveWay(double seconds, float depth) => _current?._dip.Call(seconds, depth, SoundSwitch.Loudness.Sounds);

    /// <summary>The player wants to hear the music. So a silence between two pieces ends now.</summary>
    public static void EndRest() => _current?._plan.EndRest();

    public override void _Ready()
    {
        // The music goes on when the player pauses the game.
        ProcessMode = ProcessModeEnum.Always;
        Sounds.AddVoice(_player);
        AddChild(_player);
        _player.Finished += End;
    }

    public override void _Process(double delta)
    {
        AudioBuses.LowerMusic(_dip.Update(delta));

        // A rest can end while the game closes.
        if (Closing.HasBegun || _isHeld)
        {
            return;
        }
        switch (_plan.Update(delta, _hour?.Invoke() ?? 0, _dip.IsUnderCall))
        {
            case MusicStep.Load:
                // On another thread, so the start of the piece never stops a frame.
                TakeLoaded();
                _loading = MusicLibrary.FileOf(_plan.People, _plan.Piece);
                _ = ResourceLoader.LoadThreadedRequest(_loading);
                break;
            case MusicStep.Begin:
                Begin();
                break;
            default:
                break;
        }
    }

    public override void _ExitTree()
    {
        _current = null;
        TakeLoaded();
    }

    private void Change(string civilization, bool isMenu)
    {
        Openings += civilization == _plan.People ? 0 : 1;
        if (!_plan.Enter(civilization, isMenu, _player.Playing))
        {
            return;
        }
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(_player, "volume_db", Silent, FadeSeconds).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        _fade.TweenCallback(Callable.From(() =>
        {
            _player.Stop();
            _plan.EndFade();
        }));
    }

    private void End()
    {
        // The end of a piece can come before the end of its fade. The new people must not wait for a long rest then.
        if (_fade?.IsValid() == true)
        {
            _fade.Kill();
            _plan.EndFade();
            return;
        }
        _plan.EndPiece();
    }

    // Godot keeps a piece that it loaded until somebody takes it. Without this, it stays in the memory for ever.
    private AudioStream? TakeLoaded()
    {
        var piece = _loading;
        _loading = null;
        return piece is null ? null : ResourceLoader.LoadThreadedGet(piece) as AudioStream;
    }

    private void Begin()
    {
        var piece = _loading;
        if (TakeLoaded() is not { } stream)
        {
            GD.PushWarning($"The music {piece} does not load. Run `bun run play`, which imports it.");
            _plan.EndPiece();
            return;
        }
        _player.Stream = stream;
        _player.VolumeDb = 0;
        _player.Play();
    }
}
