using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Sim.History;

/// <summary>Writes the history of the first city: a sample in each quarter of a day, and a mark for each large trouble.</summary>
public sealed class HistorySystem : ISystem
{
    // The notices look at the tick 50 of each 100, so they are fresh here.
    private const int Look = 100;
    private const int Turn = 60;

    // After this time, each person had a turn of the mood.
    private const int FirstLook = MoodSystem.Interval;

    public void Tick(World world)
    {
        // A city of an old save has no history, so it begins now. In a new city, everybody first needs a mood.
        var isFirst = CityHistory.Of(world) is not { Samples.Items.Count: > 0 };
        if (isFirst ? world.Now >= FirstLook : world.Now % CityHistory.Interval == 0)
        {
            CityHistory.Add(world, Now(world));
        }
        if (world.Now % Look == Turn)
        {
            foreach (var (_, notice) in world.All<Notice>())
            {
                (MarkKind Kind, int Count)? trouble = notice switch
                {
                    { Kind: NoticeKind.LittleFood, Count: > 0 } => (MarkKind.Hunger, notice.Count),
                    { Kind: NoticeKind.Freezing, Severity: Severity.Danger } => (MarkKind.HardWinter, notice.Count),

                    // This notice counts all people with no home, and only some of them freeze.
                    { Kind: NoticeKind.NoHome, Severity: Severity.Danger } => (MarkKind.HardWinter, FreezingOutside(world)),
                    _ => null,
                };
                if (trouble is { Count: > 0 } happened)
                {
                    CityHistory.Add(world, new Mark(happened.Kind, world.Now, world.Now, default, happened.Count));
                }
            }
        }
    }

    /// <summary>The city at this moment. The page also shows it as the end of each line.</summary>
    public static Sample Now(World world)
    {
        const int city = Ownership.FirstCity;
        int children = 0, adults = 0, old = 0, workers = 0, free = 0, idle = 0;
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, city))
        {
            // The log counts these people as gone.
            if (world.Has<Leaving>(person))
            {
                continue;
            }
            var age = Body.Age(citizen, world.Now);
            _ = age < Body.AdultAge ? children++ : age > LifeSystem.OldAge ? old++ : adults++;
            workers += world.Has<Job>(person) ? 1 : 0;
            free += Idleness.IsFree(world, person) ? 1 : 0;
            idle += Idleness.IsIdle(world, person) ? 1 : 0;
        }
        // No chart shows the arms, so the samples stay small.
        var stock = GoodKinds.All.Where(good => !GoodKinds.IsArm(good)).Aggregate(Amounts.Empty, (all, good) => all.With(good, Pantry.Count(world, city, good)));
        return new(
            world.Now, children, adults, old, CityLog.Of(world), stock, GoodsLog.Of(world), Pantry.FoodDays(world), Pantry.FuelDays(world),
            workers, free, idle, AverageMood(world), new(Reasons(world)));
    }

    /// <summary>The moods of the people of the samples, so without those who leave for ever.</summary>
    public static IReadOnlyList<(Entity Entity, Mood Component)> Moods(World world) =>
        [.. Ownership.All<Mood>(world, Ownership.FirstCity).Where(item => !world.Has<Leaving>(item.Entity))];

    /// <summary>The mood of the city. The bar at the top shows the same one.</summary>
    public static int AverageMood(World world) => Moods(world) is { Count: > 0 } moods ? moods.Sum(item => item.Component.Value) / moods.Count : 0;

    private static int FreezingOutside(World world) => Ownership.All<Needs>(world, Ownership.FirstCity)
        .Count(item => PeopleProblems.IsFreezing(item.Component) && !world.Has<Resident>(item.Entity) && !world.Has<Leaving>(item.Entity));

    private static IEnumerable<MoodReason> Reasons(World world) =>
        Moods(world).SelectMany(item => item.Component.Reasons.Items)
            .GroupBy(reason => reason.Cause).OrderBy(group => group.Key).Select(group => new MoodReason(group.Key, group.Sum(reason => reason.Value)));
}
