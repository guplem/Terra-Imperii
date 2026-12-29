using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Play.Wishes;

/// <summary>The wishes in words. The people speak with their own names.</summary>
public static class WishWords
{
    /// <summary>Such as "Water near home".</summary>
    public static string Title(Texts texts, Wish wish) => wish switch
    {
        AchievementWish achievement => achievement.Line.Name,
        ComfortWish comfort => texts[$"wish.comfort.{comfort.Good}"],
        _ => texts[$"wish.{Build(wish)}"],
    };

    /// <summary>What it is, why, and what the player can do.</summary>
    public static string Words(World world, Texts texts, Wish wish)
    {
        if (wish is ComfortWish comfort)
        {
            var good = texts[$"wish.good.{comfort.Good}"];
            return comfort.Missing is { } missing ? texts["wish.comfort.make", comfort.Homes.Count, good, texts[$"building.{missing}"]] : texts["wish.comfort.sell", comfort.Homes.Count, good];
        }
        if (wish is not PeopleWish people)
        {
            return wish is AchievementWish { Line: var line } ? line.State.Length > 0 ? $"{line.Text} {line.State}." : line.Text : "";
        }
        if (people.New != 0)
        {
            return texts["wish.ready", texts[$"building.{people.Build}"]];
        }
        if (people.Site(world) is not { } site)
        {
            return texts[$"wish.{people.Build}.words", people.Waiting(world), Speaker(world, texts, people)];
        }
        var name = texts[$"building.{people.Build}"];
        if (Construction.CanBuild(world, site) || BuildingWords.StillNeeds(world, texts, site).Length == 0)
        {
            return texts["goal.building", name];
        }
        var (wait, goods) = SiteWords.Waits(world, texts, site);
        return texts[$"notice.{wait}", name, goods];
    }

    /// <summary>The thanks of the people when they have it.</summary>
    public static string Thanks(World world, Texts texts, PeopleWish wish) => texts[$"wish.{wish.Build}.thanks", Speaker(world, texts, wish)];

    private static BuildingType Build(Wish wish) => ((PeopleWish)wish).Build;

    private static string Speaker(World world, Texts texts, PeopleWish wish) =>
        wish.Speaker(world) is var person and not 0 ? PersonWords.Name(world, texts, person) : texts["wish.somebody"];
}
