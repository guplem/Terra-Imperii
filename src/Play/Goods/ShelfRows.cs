using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Goods;

/// <summary>Says what a store or a workplace holds, wants and takes, and what a move of a mark means.</summary>
public static class ShelfRows
{
    /// <summary>A small shelf moves by one unit, and a large one by five.</summary>
    private const int SmallRoom = 40;
    private const int LargeStep = 5;

    /// <summary>A line for each good. It is empty for a home, a site and a building that holds nothing.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that wait. They count too: else a mark jumps back during a pause.</param>
    /// <param name="place">The building.</param>
    public static IReadOnlyList<ShelfRow> Of(World world, Texts texts, IReadOnlyList<Order> waiting, Entity place)
    {
        if (!world.TryGet<Building>(place, out var building) || !world.TryGet<Stock>(place, out var stock) || !Storage.IsReady(world, place) || building.Kind.Home is not null)
        {
            return [];
        }
        var isStore = Storage.IsStore(world, place);
        var kind = building.Kind;
        var now = AskRules.Now(world, place);
        List<(int Order, ShelfRow Row)> rows = [];
        if (kind.NeedsTool)
        {
            rows.Add((2, ToolWords.Row(world, texts, place)));
        }
        foreach (var good in GoodKinds.All)
        {
            if (kind.NeedsTool && GoodKinds.IsTool(good))
            {
                continue;
            }
            var room = Storage.Capacity(world, place, good);
            if (room == 0 && stock.Held[good] == 0)
            {
                continue;
            }
            var shelf = ShelfRules.Of(world, place, good, Waiting(world, waiting, place, good));
            var (isNeeded, isMade) = (kind.In[good] > 0, Storage.IsMade(world, place, good));
            if (isNeeded && kind.Recipes.Count > 1 && !shelf.IsOwn && shelf.Most == 0 && stock.Held[good] == 0)
            {
                // A material for something that nobody asked for.
                continue;
            }
            var canChoose = ShelfRules.CanChoose(world, place, good);
            rows.Add((isNeeded ? 0 : isMade ? 1 : 2, new(good, texts[$"good.{good}"], stock.Held[good], shelf.Least, shelf.Most, room)
            {
                IsMade = isMade,
                IsOwn = shelf.IsOwn,
                CanChoose = canChoose,
                HasLeast = !isMade,
                Step = Math.Max(room <= SmallRoom ? 1 : LargeStep, isMade && kind.RecipeFor(good) is { } recipe ? Gains.Batch(world, Ownership.FirstCity, recipe) : 1),
                Floor = kind.In[good],
                IsMissing = stock.Held[good] < (kind.Recipe ?? now)?.In[good],
                IsUsed = !isStore || stock.Held[good] > 0 || shelf.Least > 0 || shelf.IsOwn,
                Rule = Rule(texts, shelf, isMade, isStore),
                Note = isStore && good == Good.Wood && shelf.IsOwn && Supply.IsOnlyForHomes(world, Ownership.FirstCity) ? texts["shelf.homes-first"] : "",
            }));
        }
        return [.. rows.OrderBy(item => item.Order).Select(item => item.Row)];
    }

    /// <summary>A panel shows at most so many. The arrow opens the rest.</summary>
    public const int MostMeters = 8;

    /// <summary>The order of the meters: first what is missing, then what the player chose, then the fullest. All goods stand in the groups of the top bar.</summary>
    public static IReadOnlyList<Good> Order(IReadOnlyList<ShelfRow> rows, bool isAll) => rows.Any(row => row.IsMade)
        ? [.. rows.Select(row => row.Good)]
        : [.. (isAll ? rows.OrderBy(row => BarGroups.Of(row.Good)) : rows.Where(row => row.IsUsed).OrderByDescending(row => row.IsMissing).ThenByDescending(row => row.IsOwn).ThenByDescending(row => row.Held * 1000L / Math.Max(1, row.Room)))
            .Select(row => row.Good)];

    /// <summary>The numbers after the player moved one mark. The other mark gives way, so the least is never over the most.</summary>
    /// <param name="row">The good.</param>
    /// <param name="isMost">The mark of the most, and not of the least.</param>
    /// <param name="share">Where the mouse is on the bar, from 0 to 1.</param>
    public static ShelfRow Move(ShelfRow row, bool isMost, float share)
    {
        var number = share >= 1 ? row.Room : Math.Clamp((int)Math.Round(share * row.Room / row.Step) * row.Step, Math.Min(row.Floor, row.Room), row.Room);
        return isMost
            ? row with { Most = number, Least = Math.Min(row.Least, number) }
            : row with { Least = number, Most = Math.Max(row.Most, number) };
    }

    /// <summary>The order for these numbers. A most at the end of the bar means "as much as fits", also when the store grows.</summary>
    public static FixShelf Fix(Entity place, ShelfRow row, bool isForAll = false) =>
        new(place.Id, row.Good, row.Least, row.Most >= row.Room ? ShelfRules.AsMuchAsFits : row.Most, isForAll);

    /// <summary>How many places of the city can take the numbers of this one.</summary>
    public static int Alike(World world, Entity place, Good good) =>
        world.TryGet<Building>(place, out var building)
            ? world.Ours<Building>().Count(item => item.Component.Role == building.Role && ShelfRules.CanChoose(world, item.Entity, good))
            : 0;

    private static string Rule(Texts texts, Shelf shelf, bool isMade, bool isStore) =>
        isMade ? texts["shelf.rule.makes", shelf.Most]
        : shelf.Most == 0 ? texts["shelf.rule.nothing"]
        : shelf.Least == 0 ? texts[isStore ? "shelf.rule.goal" : "shelf.rule.most", shelf.Most]
        : texts[!isStore ? "shelf.rule" : shelf.IsOwn ? "shelf.rule.goal.least" : "shelf.rule.goal.city", shelf.Least, shelf.Most];

    // The last order that waits for this good: its numbers, or null for the ones of the city.
    private static Shelves? Waiting(World world, IReadOnlyList<Order> waiting, Entity place, Good good)
    {
        var now = world.TryGet<Shelves>(place, out var own) ? own : null;
        foreach (var order in waiting)
        {
            now = order switch
            {
                FixShelf fix when fix.Good == good && IsFor(fix.Place, fix.IsForAll) => (now ?? Shelves.None).With(good, fix.Least, fix.Most),
                FreeShelf free when free.Good == good && IsFor(free.Place, free.IsForAll) => now?.Without(good),
                _ => now,
            };
        }
        return now;

        bool IsFor(int target, bool isForAll) => target == place.Id
            || (isForAll && world.TryGet<Building>(new(target), out var other) && other.Role == world.Get<Building>(place).Role);
    }
}
