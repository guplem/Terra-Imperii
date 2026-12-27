using Godot;

namespace Terra.Game.Shell;

/// <summary>Makes things of the engine, such as a mesh, in another thread while the city opens.</summary>
internal static class Beside
{
    // With no screen, Godot keeps its meshes in a list that two threads can damage: `RID_Owner` in
    // `servers/rendering/dummy` has no lock, and the one of a real graphics card has it. The test of the install then
    // crashed by chance. So the work happens here at once, one after the other.
    private static readonly bool IsAlone = DisplayServer.GetName() == "headless";

    /// <summary>How many threads one work can use for things of the engine.</summary>
    public static int Threads { get; } = IsAlone ? 1 : Math.Max(1, System.Environment.ProcessorCount);

    public static Task<T> Run<T>(Func<T> work) => IsAlone ? Task.FromResult(work()) : Task.Run(work);

    public static Task<T> Run<T>(Func<Task<T>> work) => IsAlone ? work() : Task.Run(work);
}
