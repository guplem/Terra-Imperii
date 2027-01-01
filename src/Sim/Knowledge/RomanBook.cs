using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How a Roman city learns. The first houses, the farm, the well, the mill and the bakery need nothing. The numbers
/// give something new about every 13 minutes, and the longest wait is about half an hour, because the harvest comes once in a year: <c>bun run measure-rules --pace=20</c> shows it.
/// </summary>
internal static class RomanBook
{
    public static readonly BookRow[] Rows =
    [
        new(Piece.SeedRows, Statistic.SacksHarvested, 45),
        new(Piece.Sickle, Statistic.SacksHarvested, 250),
        new(Piece.Plough, Statistic.SacksHarvested, 430, Piece.SeedRows),
        new(Piece.ThreshingFloor, Statistic.SacksHarvested, 520, Piece.Sickle),
        new(Piece.Calendar, Statistic.SacksHarvested, 900),

        new(Piece.Wedges, Statistic.StonesDug, 12),
        new(Piece.Mortar, Statistic.BuildingsFinished, 8),
        new(Piece.Bricks, Statistic.ClayDug, 30, Piece.Mortar),
        new(Piece.Arch, Statistic.StonesLaid, 70, Piece.Mortar, Piece.Wedges),
        new(Piece.Smelting, Statistic.StonesDug, 150, Piece.Bricks),
        new(Piece.Crane, Statistic.StonesLaid, 120, Piece.Arch, Piece.WellPulley),

        // Everybody works with wood, so it comes with no school after about an hour and a half.
        new(Piece.Carpentry, Statistic.TreesCut, 48),
        new(Piece.AxeHeads, Statistic.TreesCut, 64),
        new(Piece.FrameSaw, Statistic.TreesCut, 160, Piece.AxeHeads),
        new(Piece.DomeOven, Statistic.LoavesBaked, 110),
        new(Piece.Millstones, Statistic.SacksMilled, 90),
        new(Piece.WaterWheel, Statistic.SacksMilled, 320, Piece.Millstones, Piece.WellPulley),
        new(Piece.WellPulley, Statistic.WaterDrawn, 260),

        new(Piece.Writing, Statistic.LessonsGiven, 20),

        // Who mills the grain of others must weigh it. So the first market needs no school.
        new(Piece.Weights, Statistic.SacksMilled, 75),
        new(Piece.Accounts, Statistic.LessonsGiven, 50, Piece.Writing, Piece.Weights),
        new(Piece.Herbs, Statistic.WildFoodGathered, 230),
    ];
}
