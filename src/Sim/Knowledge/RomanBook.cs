using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How a Roman city learns. The first houses, the farm, the well, the mill and the bakery need nothing. The numbers
/// give something new about every 10 to 15 minutes: <c>bun run measure-rules --pace=20</c> shows it.
/// </summary>
internal static class RomanBook
{
    public static readonly BookRow[] Rows =
    [
        new(Piece.SeedRows, Statistic.SacksHarvested, 45),
        new(Piece.Sickle, Statistic.SacksHarvested, 230),
        new(Piece.Plough, Statistic.SacksHarvested, 430, Piece.SeedRows),
        new(Piece.ThreshingFloor, Statistic.SacksHarvested, 520, Piece.Sickle),
        new(Piece.Calendar, Statistic.SacksHarvested, 1_100),

        new(Piece.Wedges, Statistic.StonesDug, 12),
        new(Piece.Mortar, Statistic.BuildingsFinished, 8),
        new(Piece.Bricks, Statistic.ClayDug, 30, Piece.Mortar),
        new(Piece.Arch, Statistic.StonesLaid, 70, Piece.Mortar, Piece.Wedges),
        new(Piece.Crane, Statistic.StonesLaid, 180, Piece.Arch, Piece.WellPulley),

        // Everybody works with wood, so it comes with no school soon after the village became a town.
        new(Piece.Carpentry, Statistic.TreesCut, 40),
        new(Piece.AxeHeads, Statistic.TreesCut, 64),
        new(Piece.FrameSaw, Statistic.TreesCut, 160, Piece.AxeHeads),
        new(Piece.DomeOven, Statistic.LoavesBaked, 140),
        new(Piece.Millstones, Statistic.SacksMilled, 90),
        new(Piece.WaterWheel, Statistic.SacksMilled, 380, Piece.Millstones, Piece.WellPulley),
        new(Piece.WellPulley, Statistic.WaterDrawn, 300),

        new(Piece.Writing, Statistic.LessonsGiven, 20),

        // Who mills the grain of others must weigh it. So the first market needs no school.
        new(Piece.Weights, Statistic.SacksMilled, 75),
        new(Piece.Accounts, Statistic.LessonsGiven, 60, Piece.Writing, Piece.Weights),
        new(Piece.Herbs, Statistic.WildFoodGathered, 400),
    ];
}
