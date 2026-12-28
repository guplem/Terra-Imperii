using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;

namespace Terra.Sim.Civilizations;

/// <summary>
/// A hamlet becomes a town and then a city. Only the number of the people opens a stage: a home, food, wood and a good mood bring
/// each of them, so the city earned all of it. The rule is the same for each city.
/// </summary>
public sealed class StageSystem(Ways ways) : ISystem
{
    private const int Interval = 100;

    // The achievements look at another tick.
    private const int Turn = 35;

    public void Tick(World world)
    {
        Begin(world);
        if (world.Now % Interval != Turn)
        {
            return;
        }
        foreach (var city in Ownership.Cities(world))
        {
            var reached = StageRules.Reached(world, city)!;
            var stages = Culture.PeopleOf(world, city).Stages;
            if (reached.Stage + 1 < stages.Count && StageRules.People(world, city) >= stages[reached.Stage + 1].People)
            {
                Rise(world, city, reached.Stage + 1);
            }
            else if (StageFeast.IsNow(world, city) && reached.Feast is null && new StageFeast(world, ways).FindPlace(city) is { } place)
            {
                world.Set(Culture.Home(world, city)!.Value, reached with { Feast = place });
            }
        }
    }

    /// <summary>
    /// Gives each city the stage that it earned before, with no feast. The first tick does it, and the opening of a save: the player
    /// can look at an old city in a pause.
    /// </summary>
    public static void Begin(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            if (StageRules.Reached(world, city) is null)
            {
                StageRules.Open(world, StageRules.Earned(world, city), city);
            }
        }
    }

    private static void Rise(World world, int city, int stage)
    {
        var slept = Sleepers.Of(world, city);
        world.Set(Culture.Home(world, city)!.Value, new StageReached(stage, world.Now, StageFeast.Date(world.Now)));
        Sleepers.Wake(world, city, slept);
        if (city == Ownership.FirstCity)
        {
            CityHistory.Add(world, new Mark(MarkKind.Stage, world.Now, world.Now, default, stage));
        }
        News.Report(world, NoticeKind.NewStage, Severity.Info, Ownership.Middle(world, city), stage, city: city);
    }
}
