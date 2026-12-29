namespace Terra.Sim.Deals;

/// <summary>When a promise is over.</summary>
public enum DealRhythm : byte
{
    /// <summary>It happens one time.</summary>
    Once,

    /// <summary>It lasts for one year, and a peace for as long as both said.</summary>
    Lasting,
}

/// <summary>One kind of part.</summary>
/// <param name="Rhythm">When it is over.</param>
/// <param name="Wrong">The points of the grievance when a side breaks it.</param>
public sealed record DealRow(DealRhythm Rhythm, int Wrong);

/// <summary>The table of the parts of a deal.</summary>
public static class DealKinds
{
    /// <summary>Four days in which people travel. In winter nobody does.</summary>
    internal const int DaysToKeep = 4;

    private static readonly DealRow[] Rows =
    [
        new(DealRhythm.Once, 20),
        new(DealRhythm.Lasting, 30),
        new(DealRhythm.Once, 30),
        new(DealRhythm.Once, 20),
        new(DealRhythm.Once, 20),
        new(DealRhythm.Lasting, 14),
    ];

    public static DealRow Of(DealKind kind) => Rows[(int)kind];
}
