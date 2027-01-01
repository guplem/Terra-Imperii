using Godot;
using Terra.Game.Shell;
using Terra.Play.Hearing;
using Terra.Play.Keys;

namespace Terra.Game.Audio;

/// <summary>
/// The mute key: M at the start for the music, and with Shift for all sound. The choice stays for the next start. The game
/// is also silent while its window has no focus. `say` gets the key of a text, not the words.
/// </summary>
public sealed partial class SoundSwitch(Action<string> say) : Node
{
    private const string Section = "audio";
    private const int Lessons = 3;
    private static SoundSwitch? _current;

    // A video always has its sound: the person can work in another window meanwhile.
    private readonly bool _isMovie = Engine.GetWriteMoviePath().Length > 0;
    private bool _musicOff;
    private bool _allOff;
    private bool _away;

    public SoundSwitch()
        : this(_ => { })
    {
    }

    /// <summary>How loud the player wants each channel.</summary>
    public static SoundChoice Loudness { get; private set; } = SoundChoice.Read(key => Settings.Text(Section, key));

    public static bool IsMusicOff => _current?._musicOff ?? false;

    public static bool IsAllOff => _current?._allOff ?? false;

    /// <summary>The same as the key, for a menu.</summary>
    public static void TurnMusic() => _current?.Turn(false);

    /// <summary>The same as Shift and the key.</summary>
    public static void TurnAll() => _current?.Turn(true);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _current = this;
        (_musicOff, _allOff) = (Settings.Is(Section, "music_off"), Settings.Is(Section, "all_off"));
        AudioBuses.SetLoudness(Loudness);
        Apply();
    }

    /// <summary>The opening of the studio sounds before the first city, and it must be as loud as the player wants.</summary>
    public static void Restore()
    {
        AudioBuses.SetLoudness(Loudness);
        Mute(Settings.Is(Section, "music_off"), Settings.Is(Section, "all_off"));
    }

    /// <summary>A city begins. In the first games, the player reads which key stops the sound. The options have it too.</summary>
    public static void Greet()
    {
        if (_current is not null && Lesson.Take("music", Lessons))
        {
            _current.Say();
        }
    }

    private void Say() => say(_allOff ? "sound.start-all-off" : _musicOff ? "sound.start-music-off" : "sound.start");

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key || !Keyboard.Is(key, KeyActions.Music))
        {
            return;
        }
        Turn(key.ShiftPressed);
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Changes the loudness of a channel at once. Who makes one louder wants to hear it, so the sound comes back.</summary>
    public static void Change(SoundChoice choice)
    {
        var before = Loudness;
        Loudness = choice;
        AudioBuses.SetLoudness(choice);
        if (_current is { _allOff: true } all && (choice.All > before.All || choice.Music > before.Music || choice.Sounds > before.Sounds || choice.Nature > before.Nature))
        {
            all.Turn(true);
        }
        if (_current is { _musicOff: true } music && choice.Music > before.Music)
        {
            music.Turn(false);
        }
    }

    /// <summary>The choice stays for the next start.</summary>
    public static void Keep() => Settings.Set(Section, Loudness.Write);

    public override void _ExitTree() => _current = _current == this ? null : _current;

    private void Turn(bool isAll)
    {
        if (isAll)
        {
            _allOff = !_allOff;
            say(_allOff ? "sound.all-off" : "sound.all-on");
        }
        else
        {
            _musicOff = !_musicOff;
            say(_allOff ? "sound.start-all-off" : _musicOff ? "sound.music-off" : "sound.music-on");
        }
        Apply();
        if (!_allOff && !_musicOff)
        {
            // Without this, the music could seem broken for the minutes of a rest.
            MusicPlayer.EndRest();
        }
        Settings.Set(Section, isAll ? "all_off" : "music_off", isAll ? _allOff : _musicOff);
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn)
        {
            _away = what == NotificationApplicationFocusOut;
            Apply();
        }
    }

    private void Apply() => Mute(_musicOff && !_isMovie, (_allOff || _away) && !_isMovie);

    private static void Mute(bool music, bool all)
    {
        AudioServer.SetBusMute(AudioServer.GetBusIndex(AudioBuses.Music), music);
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Master"), all);
    }
}
