namespace Terra.Sim.Terrain;

/// <summary>What a tree costs and gives.</summary>
public static class Timber
{
    /// <summary>The logs of a large tree.</summary>
    internal const int MostLogs = 5;

    internal const int NormalWork = 18_000;

    /// <summary>The work to cut the tree down. An average adult does 100 in a tick.</summary>
    public static int Work(Tree tree) => NormalWork * tree.SizePermille / 1000;

    public static int Logs(Tree tree) => tree.SizePermille switch
    {
        < 900 => 3,
        < 1100 => 4,
        _ => MostLogs,
    };
}
