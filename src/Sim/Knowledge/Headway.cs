using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>How far a city is with the number of one piece. Its parts stay apart, because the player reads each one.</summary>
/// <param name="Number">What the piece needs.</param>
/// <param name="Work">What truly happened. The page of the statistics has the same number.</param>
/// <param name="School">What the lessons added.</param>
/// <param name="Before">What an old game had of this piece, from the time when each piece had a bar of its own.</param>
public readonly record struct Headway(int Number, int Work, int School, int Before)
{
    /// <summary>Never more than the number.</summary>
    public int Done => (int)Math.Min(Number, (long)Work + School + Before);

    public int Left => Number - Done;

    public bool IsReached => Left == 0;

    public static Headway Of(World world, CityKnowledge known, BookRow row) =>
        new(row.Number, Statistics.Of(world, known.City).Total[row.Statistic], known.School[row.Statistic], known.Begun.Of(row.Piece) * row.Number / Begun.Whole);
}
