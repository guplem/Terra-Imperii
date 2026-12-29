using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What the keeper of a home does and carries.</summary>
public static class KeeperWords
{
    /// <summary>The keeper of the home now, or 0.</summary>
    public static int Of(World world, int home) => world.TryGet<Keeper>(new(home), out var keeper) ? keeper.Person : 0;

    /// <summary>The player chose this keeper.</summary>
    public static bool IsChosen(World world, int home) => world.TryGet<Keeper>(new(home), out var keeper) && keeper.Chosen != 0 && keeper.Chosen == keeper.Person;

    /// <summary>The same, with the orders that still wait.</summary>
    public static bool IsChosen(World world, IEnumerable<Order> waiting, int home) =>
        waiting.OfType<ChooseKeeper>().LastOrDefault(order => order.Home == home) is { } last ? last.Person != 0 : IsChosen(world, home);

    /// <summary>The good that shows what the keeper brings home now, or none.</summary>
    public static Good Brings(World world, Entity keeper) =>
        Basket.Of(world, keeper) is { Total: > 0 } basket ? GoodKinds.All.First(good => basket[good] > 0) : Good.None;

    /// <summary>The goods with their numbers, such as "8 loaves, 2 bowls of berries, 1 log".</summary>
    public static string Units(Texts texts, Amounts goods) => Join(goods, good => texts[$"units.{good}", goods[good]]);

    /// <summary>The step of a walk for the home, such as "Goes to fetch bread, wood" or "Brings 8 loaves, 1 log home".</summary>
    public static string Doing(World world, Texts texts, Entity person, Errand errand)
    {
        var basket = Basket.Of(world, person);
        if (basket.Total == 0 || errand.From != 0)
        {
            return texts["doing.fetch", Join(errand.List ?? Amounts.Empty, good => texts[$"good.{good}"])];
        }
        return errand.To == 0 ? texts["doing.put"] : texts["doing.bring", Units(texts, basket), PersonWords.Where(world, texts, person.Id, errand.To)];
    }

    // Only commas, because the name of a good can have an "and" in it.
    private static string Join(Amounts goods, Func<Good, string> name) =>
        string.Join(", ", GoodKinds.All.Where(good => goods[good] > 0).Select(name));
}
