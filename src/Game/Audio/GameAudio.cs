using Godot;

namespace Terra.Game.Audio;

/// <summary>
/// All that the player hears: the music of a civilization, and the sounds of the world. Add it before the
/// world, so that a river can call `Sounds.Attach` when it appears. The sounds end with the city, and the music goes on.
/// </summary>
/// <param name="civilization">The name in the music library.</param>
/// <param name="isMenu">The city lives behind the start menu.</param>
/// <param name="hour">The hour of the day in the city.</param>
/// <param name="say">Shows a short text on the screen.</param>
public sealed partial class GameAudio(string civilization, bool isMenu, Func<double> hour, Action<string> say) : Node
{
    public GameAudio()
        : this("roman", false, () => 0, _ => { })
    {
    }

    public override void _Ready()
    {
        AudioBuses.Prepare();
        AddChild(new SoundSwitch(say));
        AddChild(new Sounds());
        MusicPlayer.Enter(GetTree(), civilization, isMenu, hour);
    }

    public override void _ExitTree() => MusicPlayer.Leave();
}
