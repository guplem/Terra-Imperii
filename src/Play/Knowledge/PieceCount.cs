using Terra.Play.Cities;
using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Work;

namespace Terra.Play.Knowledge;

/// <summary>The one number that brings a piece, such as "Trees cut: 128 of 160".</summary>
/// <param name="Statistic">What it counts.</param>
/// <param name="Name">The same name as on the page of the statistics.</param>
/// <param name="Number">Such as "128 of 160".</param>
/// <param name="Way">The parts of the bar.</param>
/// <param name="Parts">Where the number comes from, when work is not all of it: "96 cut", "32 from the school".</param>
/// <param name="Lesson">What one lesson adds, and how many are enough. Nothing when the number is reached.</param>
/// <param name="Idle">Nobody does this work now, or null.</param>
public sealed record PieceCount(
    Statistic Statistic, string Name, string Number, Headway Way, IReadOnlyList<(CountSource Source, string Words)> Parts, string Lesson, string? Idle)
{
    /// <summary>The places of a work, and what somebody does there. A building site has no role of its own.</summary>
    private static readonly Dictionary<Statistic, (Role[] Places, Deed[] Deeds)> Works = new()
    {
        [Statistic.TreesCut] = ([Role.Wood], [Deed.Chop]),
        [Statistic.SacksHarvested] = ([Role.Farm], [Deed.Harvest]),
        [Statistic.WildFoodGathered] = ([Role.Gather], [Deed.Gather]),
        [Statistic.SacksMilled] = ([Role.Mill], [Deed.Grind]),
        [Statistic.LoavesBaked] = ([Role.Kitchen], [Deed.Bake]),
        [Statistic.WaterDrawn] = ([Role.Water], [Deed.DrawWater]),
        [Statistic.ClayDug] = ([Role.Clay], [Deed.Dig]),
        [Statistic.StonesDug] = ([Role.Stone, Role.Blocks], [Deed.Dig]),
        [Statistic.StonesLaid] = ([], [Deed.Build]),
        [Statistic.BuildingsFinished] = ([], [Deed.Build]),
        [Statistic.LessonsGiven] = ([Role.School], [Deed.Teach]),
    };

    public static PieceCount Of(World world, Texts texts, CityKnowledge known, BookRow row)
    {
        var way = Headway.Of(world, known, row);
        List<(CountSource, string)> parts = [];
        if (way.School + way.Before > 0)
        {
            Add(CountSource.Work, way.Work, texts[$"counted.{row.Statistic}", StatisticWords.Number(texts, way.Work)]);
            Add(CountSource.School, way.School, texts["counted.school", StatisticWords.Number(texts, way.School)]);
            Add(CountSource.Before, way.Before, texts["counted.before", StatisticWords.Number(texts, way.Before)]);
        }
        var canPractice = !way.IsReached && Practice.All.Contains(row.Statistic);
        return new(
            row.Statistic, texts[$"statistic.{row.Statistic}"], Say(texts, way), way, parts,
            canPractice ? $"{EachLesson(texts, row.Statistic)} {texts["lesson.enough", Practice.Lessons(row.Statistic, way.Left)]}" : way.IsReached ? "" : EachLesson(texts, row.Statistic),
            way.IsReached || IsDone(world, row.Statistic) ? null : texts[$"idle.{row.Statistic}"]);

        void Add(CountSource source, int number, string words)
        {
            if (number > 0)
            {
                parts.Add((source, words));
            }
        }
    }

    public static string Say(Texts texts, Headway way) => texts["knowledge.of", StatisticWords.Number(texts, way.Done), StatisticWords.Number(texts, way.Number)];

    /// <summary>Such as "Each lesson counts as 8 trees."</summary>
    public static string EachLesson(Texts texts, Statistic statistic) => texts[$"lesson.{statistic}", Practice.OfLesson(statistic)];

    /// <summary>Somebody has this work, or does it in this moment.</summary>
    private static bool IsDone(World world, Statistic statistic)
    {
        var (places, deeds) = Works[statistic];
        return world.Ours<Building>().Any(item => (places.Length == 0 ? world.Has<Site>(item.Entity) : places.Contains(item.Component.Role) && Storage.IsReady(world, item.Entity))
                && PlaceParts.Workers(world, item.Entity).Count > 0)
            || world.Ours<Doing>().Any(item => deeds.Contains(item.Component.Act.Deed));
    }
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
