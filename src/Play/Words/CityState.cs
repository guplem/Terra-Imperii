using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Moods;
using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>
/// The health of the city in four numbers. The colors come from the notices of the rules, so the bar at the top and the
/// messages never disagree.
/// </summary>
/// <param name="FoodDays">For how long the food lasts, in hundredths of a day.</param>
/// <param name="FuelDays">For how many days of winter the wood lasts, in hundredths of a day.</param>
/// <param name="Mood">The average mood.</param>
/// <param name="People">All people, without those who leave for ever.</param>
/// <param name="Beds">The beds of all ready homes.</param>
/// <param name="Face">Red when somebody is in danger, also when most people are happy.</param>
public sealed record CityState(int FoodDays, Level Food, int FuelDays, Level Fuel, int Mood, Level Face, int People, int Beds, Level Homes)
{
    public static CityState Of(World world)
    {
        var beds = world.Ours<Building>().Where(item => Storage.IsReady(world, item.Entity)).Sum(item => item.Component.Kind.Home?.Beds ?? 0);

        // Who leaves for ever has no bed here any more, also on the way out.
        var people = world.Ours<Citizen>().Count(item => !world.Has<Leaving>(item.Entity));
        var mood = HistorySystem.AverageMood(world);
        var isDanger = world.All<Terra.Sim.Notices.Notice>().Any(item => item.Component is
        { Severity: Severity.Danger, Kind: NoticeKind.Thirsty or NoticeKind.Freezing or NoticeKind.Unhappy or NoticeKind.NoPay } or { Kind: NoticeKind.LittleFood, Count: > 0 });
        return new(
            Pantry.FoodDays(world), Worst(NoticeKind.LittleFood),
            Pantry.FuelDays(world), Worst(NoticeKind.Freezing) == Level.Bad ? Level.Bad : LevelOf(RuleNotices.MissingLogs(world)),
            mood, isDanger ? Level.Bad : MoodWords.LevelOf(mood),
            people, beds, Worst(NoticeKind.NoHome) != Level.Good ? Level.Bad : people >= beds || Worst(NoticeKind.HomesFull) != Level.Good ? Level.Low : Level.Good);

        Level Worst(NoticeKind kind) => LevelOf(RuleNotices.Find(world, kind));

        static Level LevelOf(Terra.Sim.Notices.Notice? notice) => notice switch
        {
            null => Level.Good,
            { Severity: Severity.Danger } => Level.Bad,
            _ => Level.Low,
        };
    }
}
