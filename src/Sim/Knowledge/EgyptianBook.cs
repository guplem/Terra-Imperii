using Terra.Sim.Citizens;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How an Egyptian city learns. Its scribes, its healers and its stone cutters are old masters, so their pieces cost
/// less than in Rome. It has no iron plough, no arch, no fired bricks, no crane and no wheel at the water or the mill:
/// they come only from others. <c>docs/civilizations/egypt.md</c> has the facts and their sources.
/// </summary>
internal static class EgyptianBook
{
    public static readonly BookRow[] Rows =
    [
        new(Piece.Sickle, 8) { Skill = Skill.Farming, Practice = 16_000, TradeDays = 5 },
        new(Piece.ThreshingFloor, 12, Piece.Sickle) { Skill = Skill.Farming, Practice = 40_000 },
        new(Piece.Calendar, 12, Piece.Writing),
        new(Piece.Shaduf, 10) { Skill = Skill.Farming, Practice = 24_000, TradeDays = 5 },
        new(Piece.WalledGarden, 12, Piece.Shaduf) { Skill = Skill.Building, Practice = 8_000, TradeDays = 6 },

        new(Piece.Wedges, 6) { Skill = Skill.Quarrying, Practice = 12_000 },
        new(Piece.GreatStoneTemples, 18, Piece.Wedges, Piece.Writing) { Skill = Skill.Building, Practice = 30_000, TradeDays = 8 },

        new(Piece.AxeHeads, 10) { Skill = Skill.Woodcutting, Practice = 18_000 },
        new(Piece.DomeOven, 8) { Skill = Skill.Baking, Practice = 8_000 },

        new(Piece.Writing, 6) { TradeDays = 6 },
        new(Piece.PapyrusSheets, 12, Piece.Writing) { TradeDays = 6 },

        // As in Rome, who mills the grain must weigh it.
        new(Piece.Weights, 12) { Skill = Skill.Milling, Practice = 8_000, TradeDays = 3 },
        new(Piece.Accounts, 12, Piece.Writing, Piece.Weights),
        new(Piece.Herbs, 14, Piece.Writing) { TradeDays = 8 },
    ];
}
