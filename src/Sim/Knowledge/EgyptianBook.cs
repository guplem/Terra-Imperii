using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How an Egyptian city learns. Its scribes and its stone cutters are old masters, so their pieces cost
/// less than in Rome. It has no heavy plough, no arch, no fired bricks, no crane and no wheel at the water or the mill:
/// they come only from others. <c>docs/civilizations/egypt.md</c> has the facts and their sources. The numbers are a simple
/// translation of the ones of Rome, and nobody measured their pace yet.
/// </summary>
internal static class EgyptianBook
{
    public static readonly BookRow[] Rows =
    [
        new(Piece.Sickle, Statistic.SacksHarvested, 160),
        new(Piece.ThreshingFloor, Statistic.SacksHarvested, 400, Piece.Sickle),
        new(Piece.Calendar, Statistic.SacksHarvested, 900),
        new(Piece.Shaduf, Statistic.SacksHarvested, 240),
        new(Piece.WalledGarden, Statistic.BuildingsFinished, 20, Piece.Shaduf),

        new(Piece.Wedges, Statistic.StonesDug, 9),
        new(Piece.GreatStoneTemples, Statistic.StonesLaid, 80, Piece.Wedges),

        new(Piece.AxeHeads, Statistic.TreesCut, 75),
        new(Piece.DomeOven, Statistic.LoavesBaked, 200),

        new(Piece.Writing, Statistic.LessonsGiven, 12),
        new(Piece.PapyrusSheets, Statistic.LessonsGiven, 30, Piece.Writing),

        // As in Rome, who mills the grain must weigh it.
        new(Piece.Weights, Statistic.SacksMilled, 75),
        new(Piece.Accounts, Statistic.LessonsGiven, 50, Piece.Writing, Piece.Weights),

        // Nobody gathers wild plants for a living here, so the healers learn from what grows in the fields.
        new(Piece.Herbs, Statistic.SacksHarvested, 600),
    ];
}
