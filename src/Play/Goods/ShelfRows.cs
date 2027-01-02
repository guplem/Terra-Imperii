using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Goods;

/// <summary>Says what a store or a workplace holds, wants and takes, and what another goal means.</summary>
public static class ShelfRows
{
    /// <summary>A small shelf moves by one unit, and a large one by five.</summary>
    private const int SmallRoom = 40;
    private const int LargeStep = 5;

    /// <summary>What a normal adult does in a tick.</summary>
    private const int Pace = 100;

    /// <summary>A line for each good. It is empty for a home, a site and a building that holds nothing.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that wait. They count too: else a goal jumps back during a pause.</param>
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
        var coming = Coming(world, place);
        var free = new Lazy<Amounts>(() => CityGoods.Free(world));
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
            if (isNeeded && kind.HasChoice && !shelf.IsOwn && shelf.Most == 0 && stock.Held[good] == 0)
            {
                // A material for something that nobody makes now.
                continue;
            }
            if (kind.Drill is not null && !isNeeded && !isMade && stock.Held[good] == 0)
            {
                // There is only room for it, when soldiers bring it back.
                continue;
            }
            var canChoose = ShelfRules.CanChoose(world, place, good);
            var goal = Goals.Of(world, place, good, shelf);
            var isShort = stock.Held[good] < (kind.Recipe ?? now)?.In[good];
            var trouble = coming[good] > 0 ? "" : Trouble(world, texts, place, shelf, goal, isShort == true, free);
            var row = new ShelfRow(good, texts[$"good.{good}"], stock.Held[good], goal, room)
            {
                Ready = Goals.Ready(world, place, shelf),
                Coming = coming[good],
                IsMade = isMade,
                IsOwn = shelf.IsOwn,
                IsNone = shelf is { IsOwn: true, Most: 0 },
                CanChoose = canChoose,
                Step = Math.Max(room <= SmallRoom ? 1 : LargeStep, isMade && kind.RecipeFor(good) is { } recipe ? Gains.Batch(world, Ownership.FirstCity, recipe) : 1),
                Floor = isMade ? 0 : kind.In[good],
                IsMissing = trouble.Length > 0,
                IsUsed = !isStore || stock.Held[good] > 0 || goal > 0 || shelf.IsOwn,
                Rule = !isMade && goal > 0 && Storage.IsOnTable(kind, good) ? texts["goal.rule.table", goal] : Rule(texts, shelf, goal, isMade, isStore),
                Note = isStore && good == Good.Wood && shelf.IsOwn && Supply.IsOnlyForHomes(world, Ownership.FirstCity) ? texts["shelf.homes-first"] : "",
            };
            rows.Add((isNeeded ? 0 : isMade ? 1 : 2, row with { Count = Count(texts, row), State = trouble.Length > 0 ? trouble : State(texts, row) }));
        }
        return [.. rows.OrderBy(item => item.Order).Select(item => item.Row)];
    }

    /// <summary>A panel shows at most so many. The arrow opens the rest.</summary>
    public const int MostMeters = 8;

    /// <summary>The order of the meters: first what is missing, then what the player chose, then what is below its goal, then the fullest. All goods stand in the groups of the top bar.</summary>
    public static IReadOnlyList<Good> Order(IReadOnlyList<ShelfRow> rows, bool isAll) => rows.Any(row => row.IsMade)
        ? [.. rows.Select(row => row.Good)]
        : [.. (isAll ? rows.OrderBy(row => BarGroups.Of(row.Good)) : rows.Where(row => row.IsUsed).OrderByDescending(row => row.IsMissing).ThenByDescending(row => row.IsOwn).ThenByDescending(row => row.Ready < row.Goal).ThenByDescending(row => row.Held * 1000L / Math.Max(1, row.Room)))
            .Select(row => row.Good)];

    /// <summary>The good with another goal. The goal stays in steps and in its room.</summary>
    public static ShelfRow Move(ShelfRow row, int goal) => row with
    {
        Goal = goal >= row.Room ? row.Room : Math.Clamp(IsFine(row, goal) ? goal : (int)Math.Round(goal / (double)row.Step) * row.Step, Math.Min(row.Floor, row.Room), row.Room),
    };

    /// <summary>The good after one press of "+" or "-", or null when it changes nothing.</summary>
    public static ShelfRow? Next(ShelfRow row, int way)
    {
        var next = Move(row, row.Goal + (way * (IsFine(row, Math.Min(row.Goal, row.Goal + way)) ? 1 : row.Step)));

        // With no goal, a store takes what comes. One press more says that the player wants none.
        return next.Goal != row.Goal || (way < 0 && next.Goal == 0 && !row.IsNone) ? next : null;
    }

    /// <summary>The player can keep the goal of now, or give it back to the city. To keep "no goal" would mean "none", so it does nothing.</summary>
    public static bool CanTurn(ShelfRow row) => row.CanChoose && (row.IsOwn || row.Goal > 0);

    // What people bring moves by one unit while the number is small. Else one press would jump to "none".
    private static bool IsFine(ShelfRow row, int goal) => !row.IsMade && goal < 2 * LargeStep;

    /// <summary>The order for the goal of this row.</summary>
    public static FixShelf Fix(World world, Entity place, ShelfRow row, bool isForAll = false) => Goals.Order(world, place, row.Good, row.Goal, isForAll);

    /// <summary>What one piece of work needs to make this good, in a place that can make several. Else the recipe of the place says it.</summary>
    public static IReadOnlyList<GoodLine> Price(World world, Texts texts, Entity place, Good good)
    {
        if (!world.TryGet<Building>(place, out var building) || building.Kind is not { HasChoice: true } kind || kind.RecipeFor(good) is not { } recipe)
        {
            return [];
        }
        var (free, held) = (CityGoods.Free(world), world.Get<Stock>(place).Held);
        var missing = GoodKinds.All.Aggregate(Amounts.Empty, (all, material) => all.With(material, Math.Max(0, recipe.In[material] - free[material] - held[material])));
        var people = Math.Max(1, HireSystem.Workers(world, place).Count);
        return [GoodLines.Costs(texts, recipe.In, missing, texts["goal.each"], WorkWords.With(texts, recipe.Work / Pace, people), time: WorkWords.Time(texts, recipe.Work / Pace / people), label: "work")];
    }

    /// <summary>How many places of the city can take the numbers of this one.</summary>
    public static int Alike(World world, Entity place, Good good) =>
        world.TryGet<Building>(place, out var building)
            ? world.Ours<Building>().Count(item => item.Component.Role == building.Role && ShelfRules.CanChoose(world, item.Entity, good))
            : 0;

    private static string Rule(Texts texts, Shelf shelf, int goal, bool isMade, bool isStore) =>
        isMade ? goal == 0 ? texts["goal.rule.makes-none"] : texts["goal.rule.makes", goal]
        : shelf.Most == 0 ? texts["shelf.rule.nothing"]
        : goal == 0 ? texts["shelf.rule.most", shelf.Most]
        : string.Join(' ', new[] { texts[!isStore ? "goal.rule.brings" : shelf.IsOwn ? "goal.rule.own" : "goal.rule.city", goal], shelf.Most > goal ? texts["goal.rule.room", shelf.Most] : "" }.Where(text => text.Length > 0));

    private static string Count(Texts texts, ShelfRow row) => row.Goal > 0 ? $"{row.Ready}/{row.Goal}" : row.Held > 0 ? $"{row.Held}" : texts["goal.none"];

    private static string State(Texts texts, ShelfRow row) => row is { Goal: 0, Held: 0, Coming: 0 } ? texts[!row.IsNone ? "goal.no-goal" : row.IsMade ? "goal.make-none" : "goal.keep-none"]
        : row.Coming > 0 ? texts["goal.coming", row.Held, row.Coming]
        : row.Ready == row.Held ? texts["goal.here", row.Held]
        : GoodKinds.IsTool(row.Good) ? texts["goal.ready", row.Ready]
        : texts["goal.soldiers", row.Held, row.Ready - row.Held];

    // Nobody can get what the goal wants. The start of a town has few goods, so a store warns only of what the player wants there.
    private static string Trouble(World world, Texts texts, Entity place, Shelf shelf, int goal, bool isShort, Lazy<Amounts> free)
    {
        var kind = world.Get<Building>(place).Kind;
        if (isShort && shelf.Good != Good.Water && free.Value[shelf.Good] == 0)
        {
            // The next piece of work waits for it. Water comes from the land, so nobody runs out of it.
            return texts["goal.nowhere"];
        }
        if (goal == 0 || Goals.Ready(world, place, shelf) >= goal)
        {
            return "";
        }
        if (Storage.IsMade(world, place, shelf.Good))
        {
            var gone = !kind.HasChoice || kind.RecipeFor(shelf.Good) is not { } recipe ? []
                : GoodKinds.All.Where(good => recipe.In[good] > Storage.Held(world, place, good) && free.Value[good] == 0).Select(good => texts[$"good.{good}"]).ToArray();
            return gone.Length == 0 ? "" : texts["goal.lacks", string.Join(texts["and"], gone)];
        }
        return Storage.IsStore(world, place) && shelf.IsOwn && !WildKinds.Goods.Contains(shelf.Good)
            && free.Value[shelf.Good] <= Storage.Held(world, place, shelf.Good)
            && !world.Ours<Building>().Any(item => item.Entity != place && item.Component.Kind.Makes(shelf.Good)) ? texts["goal.nowhere"] : "";
    }

    // The loads that people carry here, and the ones that they fetch now.
    private static Amounts Coming(World world, Entity place) => world.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Haul && item.Component.To == place.Id && !GoodKinds.IsTool(item.Component.Good))
        .Aggregate(Amounts.Empty, (all, item) => all.With(item.Component.Good, item.Component.Amount));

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
