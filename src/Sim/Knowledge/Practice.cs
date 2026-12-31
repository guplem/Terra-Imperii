using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>What the pupils of a school can practice, and what one lesson of it counts for.</summary>
public static class Practice
{
    /// <summary>In the order of the statistics.</summary>
    public static IReadOnlyList<Statistic> All { get; } = [.. StatisticKinds.All.Where(statistic => statistic != Statistic.LessonsGiven && OfLesson(statistic) > 0)];

    /// <summary>
    /// How much of it one lesson adds. It is 0 for a statistic that brings no knowledge. Each lesson is one lesson, whatever the pupils
    /// practice, so nobody chooses that.
    /// </summary>
    public static int OfLesson(Statistic statistic) => statistic switch
    {
        Statistic.TreesCut => 8,
        Statistic.SacksHarvested => 15,
        Statistic.WildFoodGathered => 15,
        Statistic.SacksMilled => 10,
        Statistic.LoavesBaked => 25,
        Statistic.WaterDrawn => 30,
        Statistic.ClayDug => 3,
        Statistic.StonesDug => 2,
        Statistic.StonesLaid => 4,
        Statistic.BuildingsFinished => 1,
        Statistic.LessonsGiven => 1,
        _ => 0,
    };

    /// <summary>The lessons for so much of it, when nobody does the work.</summary>
    public static int Lessons(Statistic statistic, int number) => (number + OfLesson(statistic) - 1) / OfLesson(statistic);

    /// <summary>The next piece that more of this brings, or null. A piece of a closed stage is never here.</summary>
    public static BookRow? Next(World world, CityKnowledge known, Statistic statistic)
    {
        // An old game can have a part of a later piece from before. So the one with the least left comes next.
        var (next, left) = ((BookRow?)null, int.MaxValue);
        foreach (var row in Culture.PeopleOf(world, known.City).Book)
        {
            // The look at the stage takes the longest, so it comes last.
            if (row.Statistic == statistic && !known.Knows(row.Piece) && Headway.Of(world, known, row).Left is > 0 and var more && more < left
                && !Sleepers.IsHidden(world, known.City, row.Piece))
            {
                (next, left) = (row, more);
            }
        }
        return next;
    }

    /// <summary>What the pupils can practice now, because it still leads to something.</summary>
    public static IEnumerable<Statistic> Open(World world, CityKnowledge known) => All.Where(statistic => Next(world, known, statistic) is not null);

    /// <summary>What a school practices for this piece: its own number, or the one of what must come first. Null when no practice helps.</summary>
    public static Statistic? For(World world, CityKnowledge known, Piece piece)
    {
        if (known.Knows(piece) || Culture.PeopleOf(world, known.City).Row(piece) is not { } row || Sleepers.IsHidden(world, known.City, piece))
        {
            return null;
        }
        return row.Needs.Select(need => For(world, known, need)).FirstOrDefault(statistic => statistic is not null)
            ?? (All.Contains(row.Statistic) && !Headway.Of(world, known, row).IsReached ? row.Statistic : null);
    }
}
