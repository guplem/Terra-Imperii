using System.Collections.Concurrent;
using Godot;
using Terra.Play.Hearing;

namespace Terra.Game.Audio;

/// <summary>
/// Plays the sounds. Any code can call it: `Sounds.Play(Sound.Achievement)` for the whole screen, or
/// `Sounds.PlayAt(Sound.Axe, place)` for a place in the world. It stays silent during a capture.
/// </summary>
public sealed partial class Sounds : Node
{
    private const float Silent = -60;
    private const float SecondsToStop = 0.06f;
    private const string VoiceGroup = "voices";
    private static Sounds? _current;
    // They stay for the next city.
    private static readonly ConcurrentDictionary<Sound, AudioStream[]> Loaded = [];
    private readonly Dictionary<Sound, int> _last = [];
    private readonly Voices<AudioStreamPlayer3D> _voices;

    public Sounds() => _voices = new(VoiceLimit.Most, VoiceLimit.MostSmall, voice => FromEar(voice.GlobalPosition));

    /// <summary>It is false after <see cref="StopAll"/>, when the game closes.</summary>
    public static bool IsOn => _current is not null;

    public override void _EnterTree() => _current = this;

    public override void _ExitTree() => _current = null;

    /// <summary>Reads some sounds before the game needs them. Another thread can do it.</summary>
    public static void Read(IEnumerable<Sound> sounds)
    {
        foreach (var sound in sounds)
        {
            Loaded.GetOrAdd(sound, Load);
        }
    }

    /// <summary>A sound for the player, such as a horn. It always plays, also during a pause.</summary>
    public static void Play(Sound sound)
    {
        if (_current is not { } sounds)
        {
            return;
        }
        var player = new AudioStreamPlayer
        {
            Stream = sounds.Pick(sound),
            Bus = sound.Bus,
            Autoplay = true,
            ProcessMode = ProcessModeEnum.Always,
        };
        player.Finished += player.QueueFree;
        AddVoice(player);
        sounds.AddChild(player);

        if (sound.Dip < 0)
        {
            MusicPlayer.GiveWay(player.Stream.GetLength(), sound.Dip);
        }
    }

    /// <summary>The camera is near enough to hear a sound at this place.</summary>
    public static bool IsHeard(Sound sound, Vector3 place) => _current?.FromEar(place) < sound.Reach;

    /// <summary>
    /// A sound at a place, louder or softer by some decibels. It does nothing when the camera is too far to hear it, or when
    /// too many nearer things sound.
    /// </summary>
    public static void PlayAt(Sound sound, Vector3 place, float loud = 0)
    {
        if (_current is not { } sounds || !IsHeard(sound, place) || !sounds._voices.HasRoom(sounds.FromEar(place), sound.IsSmall, out var loser))
        {
            return;
        }
        Stop(loser);
        var player = sounds.Voice(sound);
        (player.Position, player.VolumeDb) = (place, loud);
        // No two blows of an axe are equal.
        player.PitchScale = (float)GD.RandRange(0.95, 1.05);
        player.Finished += () =>
        {
            sounds._voices.End(player);
            player.QueueFree();
        };
        sounds.AddChild(player);
        sounds._voices.Begin(player, sound.IsSmall);
    }

    /// <summary>
    /// Lets a thing sound until it leaves the world, such as a river. The sound moves with it. The result can change the
    /// loudness later with <see cref="Turn"/>. It is null when the game is silent.
    /// </summary>
    public static AudioStreamPlayer3D? Attach(Sound sound, Node3D thing)
    {
        if (_current is not { } sounds)
        {
            return null;
        }
        var voice = sounds.Voice(sound);
        voice.VolumeDb = Silent;
        thing.AddChild(voice);
        return voice;
    }

    /// <summary>
    /// Sets the loudness of an attached sound, from 0 to 1. One that nobody hears rests, and takes no place from the others.
    /// </summary>
    public static void Turn(AudioStreamPlayer3D voice, float loud)
    {
        if (_current is not { } sounds)
        {
            return;
        }
        var isHeard = loud > 0 && sounds.FromEar(voice.GlobalPosition) < voice.MaxDistance;
        voice.VolumeDb = Mathf.Max(Mathf.LinearToDb(loud), Silent);
        if (voice.StreamPaused == isHeard)
        {
            voice.StreamPaused = !isHeard;
        }
        if (isHeard)
        {
            Stop(sounds._voices.Hold(voice));
        }
        else
        {
            sounds._voices.End(voice);
        }
    }

    /// <summary>Counts a player as a voice, so that <see cref="StopAll"/> finds it.</summary>
    public static void AddVoice(Node player) => player.AddToGroup(VoiceGroup);

    /// <summary>Ends all sounds and the music, and plays no new one. It is false when the game was silent.</summary>
    public static bool StopAll(SceneTree tree)
    {
        var wasOn = IsOn;
        _current = null;
        tree.CallGroup(VoiceGroup, AudioStreamPlayer.MethodName.Stop);
        return wasOn;
    }

    private float FromEar(Vector3 place) => GetViewport().GetCamera3D()?.GlobalPosition.DistanceTo(place) ?? 0;

    // It fades for a moment, because a wave that ends at once makes a click.
    private static void Stop(AudioStreamPlayer3D? voice)
    {
        if (voice is null)
        {
            return;
        }
        var fade = voice.CreateTween();
        fade.TweenProperty(voice, "volume_db", Silent, SecondsToStop);
        fade.TweenCallback(Callable.From(voice.QueueFree));
    }

    private AudioStreamPlayer3D Voice(Sound sound)
    {
        var player = new AudioStreamPlayer3D
        {
            Stream = Pick(sound),
            Bus = sound.Bus,
            Autoplay = true,
            UnitSize = sound.Reach / 8,
            MaxDistance = sound.Reach,
        };
        AddVoice(player);
        return player;
    }

    /// <summary>A variation that is not the one before.</summary>
    private AudioStream Pick(Sound sound)
    {
        var streams = Loaded.GetOrAdd(sound, Load);
        var index = streams.Length == 1 ? 0 : GD.RandRange(0, streams.Length - 2);
        if (streams.Length > 1 && _last.TryGetValue(sound, out var last) && index >= last)
        {
            index++;
        }
        _last[sound] = index;
        return streams[index];
    }

    private static AudioStream[] Load(Sound sound)
    {
        var name = $"res://Audio/Sounds/{sound.Name}";
        if (ResourceLoader.Exists($"{name}.ogg"))
        {
            var only = GD.Load<AudioStreamOggVorbis>($"{name}.ogg");
            only.Loop = sound.Loop;
            return [only];
        }
        var found = new List<AudioStream>();
        while (ResourceLoader.Exists($"{name}-{found.Count + 1}.ogg"))
        {
            found.Add(GD.Load<AudioStream>($"{name}-{found.Count + 1}.ogg"));
        }
        return found.Count > 0 ? [.. found] : throw new InvalidOperationException($"No file for the sound {sound.Name}.");
    }
}
