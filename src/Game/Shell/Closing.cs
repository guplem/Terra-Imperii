using Godot;
using Terra.Game.Audio;

namespace Terra.Game.Shell;

/// <summary>Closes the game when its sounds are gone. Use it instead of `GetTree().Quit()` where the game can have sound.</summary>
internal static class Closing
{
    // A computer with no working sound must close too.
    private const ulong MostMicroseconds = 500_000;

    // In the first moments of a city, the pictures of the panels need some seconds on a slow computer. A game that does not
    // wait for them ends with a crash.
    private const ulong MostForWork = 8_000_000;

    private static readonly List<Task> _works = [];

    /// <summary>
    /// Works in another thread while the city lives. The end of the game waits for it, because a thread that still makes a
    /// picture or a mesh crashes when the engine goes away. Call it in the main thread.
    /// </summary>
    public static Task<T> Work<T>(Func<T> work)
    {
        var task = Task.Run(work);
        _works.RemoveAll(old => old.IsCompleted);
        _works.Add(task);
        return task;
    }

    /// <summary>The game waits for its last sound. Nothing new may begin.</summary>
    public static bool HasBegun { get; private set; }

    /// <summary>
    /// The thread of the sound returns a stopped sound in its next step, and only a frame of the game can free it. A game
    /// that quits before that frame leaves the sounds in the memory.
    /// </summary>
    /// <param name="tree">The tree of the game.</param>
    /// <param name="code">Not 0 after an error.</param>
    /// <param name="last">The last act of this program, such as the start of the new version.</param>
    public static async void Quit(SceneTree? tree, int code = 0, Action? last = null)
    {
        // Some callers ask in each frame. A second call must not end the wait of the first one.
        // A node of an old city has no tree, and it must not close the new one.
        if (HasBegun || tree is null)
        {
            return;
        }
        HasBegun = true;

        // A video ends with the last frame of its trip.
        if (Sounds.StopAll(tree) && Engine.GetWriteMoviePath().Length == 0)
        {
            var end = Time.GetTicksUsec() + MostMicroseconds;

            // The first step can already run at the moment of the stop, so only the second one is sure.
            for (var step = 0; step < 2; step++)
            {
                var from = Time.GetTicksUsec();
                do
                {
                    await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                }
                while (AudioServer.GetTimeSinceLastMix() * 1_000_000 >= Time.GetTicksUsec() - from && Time.GetTicksUsec() < end);
            }
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        // Nothing of the city begins another work now.
        tree.Paused = true;
        for (var end = Time.GetTicksUsec() + MostForWork; _works.Exists(work => !work.IsCompleted) && Time.GetTicksUsec() < end;)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
        last?.Invoke();
        tree.Quit(code);
    }
}
