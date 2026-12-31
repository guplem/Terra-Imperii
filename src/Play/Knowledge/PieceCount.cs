using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;

namespace Terra.Play.Knowledge;

/// <summary>The one number that brings a piece, such as "Trees cut: 128 of 160".</summary>
/// <param name="Statistic">What it counts.</param>
/// <param name="Name">The same name as on the page of the statistics.</param>
/// <param name="Number">Such as "128 of 160".</param>
/// <param name="Way">The parts of the bar.</param>
/// <param name="Parts">Where the number comes from, when work is not all of it: "96 cut", "32 from the school".</param>
/// <param name="Lesson">How many lessons are enough, and their goods. Nothing when the number is reached.</param>
/// <param name="Idle">Nobody does this work now, and why, or null.</param>
public sealed record PieceCount(
    Statistic Statistic, string Name, string Number, Headway Way, IReadOnlyList<(CountSource Source, string Words)> Parts, string Lesson, string? Idle)
{
    public static PieceCount Of(World world, Texts texts, CityKnowledge known, BookRow row)
    {
        var way = Headway.Of(world, known, row);
        return new(
            row.Statistic, texts[$"statistic.{row.Statistic}"], Say(texts, way), way, PartsOf(texts, row.Statistic, way),
            way.IsReached ? "" : Practice.All.Contains(row.Statistic) ? Lessons(world, texts, Practice.Lessons(row.Statistic, way.Left)) : EachLesson(texts, row.Statistic),
            way.IsReached ? null : WorkPause.Of(world, texts, row.Statistic));
    }

    /// <summary>Where the number comes from, or nothing when work is all of it.</summary>
    internal static IReadOnlyList<(CountSource Source, string Words)> PartsOf(Texts texts, Statistic statistic, Headway way)
    {
        List<(CountSource, string)> parts = [];
        if (way.School + way.Before > 0)
        {
            Add(CountSource.Work, way.Work, texts[$"counted.{statistic}", StatisticWords.Number(texts, way.Work)]);
            Add(CountSource.School, way.School, texts["counted.school", StatisticWords.Number(texts, way.School)]);
            Add(CountSource.Before, way.Before, texts["counted.before", StatisticWords.Number(texts, way.Before)]);
        }
        return parts;

        void Add(CountSource source, int number, string words)
        {
            if (number > 0)
            {
                parts.Add((source, words));
            }
        }
    }

    // The panel of the school says what each lesson counts for. Here the player asks what the whole way costs.
    private static string Lessons(World world, Texts texts, int lessons)
    {
        var lesson = Culture.PeopleOf(world).Of(Culture.PeopleOf(world).First(Role.School)).Recipe!.In;
        return texts["lesson.enough", lessons, BuildingWords.Price(texts, GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, lesson[good] * lessons)))];
    }

    public static string Say(Texts texts, Headway way) => texts["knowledge.of", StatisticWords.Number(texts, way.Done), StatisticWords.Number(texts, way.Number)];

    /// <summary>Such as "Each lesson counts as 8 trees."</summary>
    public static string EachLesson(Texts texts, Statistic statistic) => texts[$"lesson.{statistic}", Practice.OfLesson(statistic)];
}

/// <summary>Where a part of the number comes from.</summary>
public enum CountSource : byte
{
    /// <summary>It truly happened.</summary>
    Work,
    School,

    /// <summary>An old game had it.</summary>
    Before,
}
