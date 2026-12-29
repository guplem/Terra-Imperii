using Terra.Sim.Citizens;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How a Roman city learns. The first houses, the farm, the well, the mill and the bakery need nothing. The numbers
/// give something new about every 10 to 15 minutes to a player who builds a school in the first hour.
/// </summary>
internal static class RomanBook
{
    public static readonly BookRow[] Rows =
    [
        new(Piece.SeedRows, 8) { Skill = Skill.Farming, Practice = 14_000, TradeDays = 4 },
        new(Piece.Sickle, 10) { Skill = Skill.Farming, Practice = 20_000, TradeDays = 5 },
        new(Piece.Plough, 16, Piece.SeedRows) { Skill = Skill.Farming, Practice = 60_000, TradeDays = 8 },
        new(Piece.ThreshingFloor, 14, Piece.Sickle) { Skill = Skill.Farming, Practice = 50_000 },
        new(Piece.Calendar, 20, Piece.Writing),

        new(Piece.Wedges, 8) { Skill = Skill.Quarrying, Practice = 16_000 },
        new(Piece.Mortar, 10) { Skill = Skill.Building, Practice = 6_000, TradeDays = 5 },
        new(Piece.Bricks, 12, Piece.Mortar) { Skill = Skill.Building, Practice = 6_000, TradeDays = 6 },
        new(Piece.Arch, 18, Piece.Mortar, Piece.Wedges) { Skill = Skill.Building, Practice = 30_000, TradeDays = 8 },
        new(Piece.Crane, 24, Piece.Arch, Piece.WellPulley) { TradeDays = 10 },

        new(Piece.AxeHeads, 8) { Skill = Skill.Woodcutting, Practice = 14_000 },
        new(Piece.FrameSaw, 12, Piece.AxeHeads) { Skill = Skill.Woodcutting, Practice = 36_000, TradeDays = 5 },

        // Everybody works with wood, so it comes with no school, about half an hour after the village became a town.
        new(Piece.Carpentry, 8) { Skill = Skill.Woodcutting, Practice = 4_000, TradeDays = 5 },
        new(Piece.DomeOven, 10) { Skill = Skill.Baking, Practice = 10_000 },
        new(Piece.Millstones, 10) { Skill = Skill.Milling, Practice = 10_000, TradeDays = 5 },
        new(Piece.WaterWheel, 24, Piece.Millstones, Piece.WellPulley) { TradeDays = 10 },
        new(Piece.WellPulley, 10) { TradeDays = 6 },

        new(Piece.Writing, 10) { TradeDays = 6 },
        // Who mills the grain of others must weigh it. So a village knows it when it becomes a town, and its first market needs no school.
        new(Piece.Weights, 10) { Skill = Skill.Milling, Practice = 8_000, TradeDays = 3 },
        new(Piece.Accounts, 16, Piece.Writing, Piece.Weights),
        new(Piece.Herbs, 20, Piece.Writing) { TradeDays = 8 },
    ];
}
