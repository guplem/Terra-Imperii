namespace Terra.Sim.Deals;

/// <summary>When a promise is over.</summary>
public enum DealRhythm : byte
{
    /// <summary>It happens one time.</summary>
    Once,

    /// <summary>It happens in each season but the winter, for one year.</summary>
    EachSeason,

    /// <summary>It lasts for one year.</summary>
    Lasting,

    /// <summary>It goes on until one side ends it.</summary>
    Open,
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

    /// <summary>The payments of a tribute in one year.</summary>
    public const int Payments = 3;

    private static readonly DealRow[] Rows =
    [
        new(DealRhythm.Once, 20),
        new(DealRhythm.EachSeason, 24),
        // A trade that ends is an old and small matter. See Outcomes.
        new(DealRhythm.Open, 0),
        new(DealRhythm.Lasting, 30),
        new(DealRhythm.Once, 30),
        new(DealRhythm.Once, 20),
        new(DealRhythm.Once, 20),
        new(DealRhythm.Lasting, 14),
    ];

    public static DealRow Of(DealKind kind) => Rows[(int)kind];
}
