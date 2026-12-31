using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Play.Wishes;

/// <summary>The wishes in words. The people speak with their own names.</summary>
public static class WishWords
{
    /// <summary>The row on the screen, such as "Livia and the neighbors want a shrine nearby".</summary>
    public static string Line(World world, Texts texts, Wish wish) =>
        texts[wish is ComfortWish comfort ? $"wish.comfort.{comfort.Good}" : $"wish.{wish.Needs}", Speaker(world, texts, wish)];

    /// <summary>What it is, why, and what the player can do.</summary>
    public static string Words(World world, Texts texts, Wish wish) => wish switch
    {
        PeopleWish people => texts[$"wish.{people.Build}.words", people.Waiting(world), Speaker(world, texts, people)],
        ComfortWish { Store: not 0 } comfort => texts["wish.comfort.sell", comfort.Homes.Count, texts[$"wish.good.{comfort.Good}"]],
        ComfortWish { Needs: { } need } comfort => texts[BuildingKinds.RoleOf(need) == Role.Market ? "wish.comfort.market" : "wish.comfort.make", comfort.Homes.Count, texts[$"wish.good.{comfort.Good}"], texts[$"building.{need}"]],
        _ => "",
    };

    /// <summary>The thanks of the people when they have it.</summary>
    public static string Thanks(World world, Texts texts, PeopleWish wish) => texts[$"wish.{wish.Build}.thanks", Speaker(world, texts, wish)];

    private static string Speaker(World world, Texts texts, Wish wish) =>
        wish.Speaker(world) is var person and not 0 ? PersonWords.Name(world, texts, person) : texts["wish.somebody"];
}
