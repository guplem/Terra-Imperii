using System.Globalization;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Play.Achievements;

/// <summary>One achievement on the page.</summary>
/// <param name="Achievement">Which one it is.</param>
/// <param name="Name">Such as "The first child".</param>
/// <param name="Text">What to do for it.</param>
/// <param name="State">How much of it is there, such as "38 of 50 people", or when it was done. It can be empty.</param>
/// <param name="Share">From 0 to 1.</param>
/// <param name="IsDone">It stays done, also when the city becomes smaller.</param>
public sealed record AchievementLine(Achievement Achievement, string Name, string Text, string State, float Share, bool IsDone)
{
    /// <summary>What the city has and what it needs.</summary>
    public MeterState Way { get; init; } = new(0, 1);

    /// <summary>All of it is there, and only its season is missing.</summary>
    public bool IsLater { get; init; }
}

/// <summary>The achievements in words.</summary>
public static class AchievementWords
{
    // More names do not fit below the line, and the player builds one after the other. "And 1 more" is as long as the last name.
    private const int MostIdle = 3;

    public static string Name(Texts texts, Achievement achievement) => texts[$"achievement.{achievement}"];

    public static string Name(Texts texts, Branch branch) => texts[$"branch.{branch}"];

    /// <summary>A branch in this city.</summary>
    public static IReadOnlyList<AchievementLine> City(World world, Texts texts, Branch branch)
    {
        var earned = world.All<Earned>().ToLookup(item => item.Component.Achievement, item => item.Component.At);
        return [.. AchievementKinds.Of(world, branch).Select(kind =>
        {
            var (name, text) = (Name(texts, kind.Achievement), Help(texts, kind.Achievement, Culture.PeopleOf(world).FoodChain.Select(role => AchievementKinds.PlaceFor(world, role))));
            if (earned[kind.Achievement].Select(at => (long?)at).FirstOrDefault() is { } at)
            {
                return new AchievementLine(kind.Achievement, name, text, CityWords.Date(texts, at), 1, true);
            }

            // The rules look only every 10 seconds, so the count can be full before the achievement comes.
            var (has, needs, isTime) = kind.Look(world);
            if (kind.Achievement == Achievement.AllCrafts)
            {
                text += Idle(world, texts);
            }

            // "0 of 1" says nothing.
            var state = needs == 1 ? "" : texts[$"achievement.{kind.Achievement}.{(isTime ? "progress" : "later")}", Math.Min(has, needs), needs];

            // A full bar with no medal needs its reason in sight.
            var isLater = !isTime && has >= needs;
            return new(kind.Achievement, name, text, state, Math.Clamp(has / (float)needs, 0, 1), false)
            {
                Way = new(Math.Min(has, needs), needs, Words: isLater ? texts[$"achievement.{kind.Achievement}.when"] : null),
                IsLater = isLater,
            };
        })];
    }

    /// <summary>A branch in all games of the player.</summary>
    public static IReadOnlyList<AchievementLine> All(Profile profile, Texts texts, Branch branch) =>
    [
        .. AchievementKinds.Of(branch).Select(kind =>
        {
            var first = profile.Of(kind.Achievement);
            return new AchievementLine(
                kind.Achievement, Name(texts, kind.Achievement), Help(texts, kind.Achievement, Simplest(PeopleKinds.Of(Civilization.Rome))),
                first is null ? "" : texts["achievements.first", Day(first.At), first.City], first is null ? 0 : 1, first is not null);
        }),
    ];

    // The number alone does not say where to look. A player with 11 of 12 workplaces wants the name of the last one.
    private static string Idle(World world, Texts texts)
    {
        string[] names = [.. AchievementKinds.IdleCrafts(world).Select(type => texts[$"building.{type}"].ToLowerInvariant())];
        return names switch
        {
            [] => "",
            [var only] => texts["achievement.AllCrafts.idle", only],
            { Length: <= MostIdle + 1 } => texts["achievement.AllCrafts.idle", $"{string.Join(", ", names[..^1])}{texts["and"]}{names[^1]}"],
            _ => texts["achievement.AllCrafts.idle", texts["achievement.AllCrafts.others", string.Join(", ", names[..MostIdle]), names.Length - MostIdle]],
        };
    }

    private static IEnumerable<BuildingType> Simplest(PeopleKind people) => people.FoodChain.Select(people.First);

    // The value {0} is the way from the field to the meal, because each people has its own. A city with a bakery reads "bakery"
    // and not "clay oven", because both count.
    private static string Help(Texts texts, Achievement achievement, IEnumerable<BuildingType> foodPlaces) =>
        texts[$"achievement.{achievement}.help", string.Join(", ", foodPlaces.Select(type => texts[$"building.{type}"].ToLowerInvariant()))];

    /// <summary>The title and the text of the message for one achievement, or for many that came together.</summary>
    public static (string Title, string Text) Message(Texts texts, IReadOnlyList<Achievement> news) => news is [var only]
        ? (Name(texts, only), texts[$"achievement.{only}.done"])
        : (texts["achievements.many", news.Count], string.Join(" · ", news.Select(item => Name(texts, item))));

    /// <summary>The text of a win with one branch, or with many at once, as in an old city.</summary>
    public static string Win(Texts texts, string city, IReadOnlyList<Branch> branches) =>
        texts[branches.Count == 1 ? "win.text" : "win.text.many", city, string.Join(texts["and"], branches.Select(branch => Name(texts, branch)))];

    private static string Day(long at) => DateTimeOffset.FromUnixTimeSeconds(at).ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
}
