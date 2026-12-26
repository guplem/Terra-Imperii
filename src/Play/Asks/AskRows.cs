using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Asks;

/// <summary>Says what the player asked a place for, what else is possible there, and what it costs.</summary>
public static class AskRows
{
    /// <summary>The number of a new line. One click more is better than a number that empties the stores.</summary>
    private const int First = 5;

    /// <summary>What a normal adult does in a tick.</summary>
    private const int Pace = 100;

    /// <summary>The choices for a good that people make here, from the least to the most.</summary>
    public static IReadOnlyList<AskForm> Forms { get; } = [AskForm.Once, AskForm.Keep, AskForm.Always];

    /// <summary>A line for each wish, with the orders that still wait. Else a click seems to do nothing during a pause.</summary>
    public static IReadOnlyList<AskRow> Of(World world, Texts texts, IReadOnlyList<Order> waiting, Entity place)
    {
        if (!world.Has<Building>(place) || !world.Has<Stock>(place) || world.Has<Demolition>(place))
        {
            return [];
        }
        var (lines, keeps) = (new AskLines(AskRules.Of(world, place)), new Dictionary<Good, int>());
        foreach (var order in waiting)
        {
            switch (order)
            {
                case AskFor ask when ask.Place == place.Id:
                    lines = lines.With(new(ask.Good, ask.Form, ask.Amount, 0));
                    keeps[ask.Good] = ask.Amount;
                    break;
                case StopAsking stop when stop.Place == place.Id:
                    lines = lines.Without(stop.Good, stop.IsBring);
                    break;
            }
        }
        return [.. lines.Items.Select(line => Row(world, texts, place, line, keeps.TryGetValue(line.Good, out var kept) ? kept : null))];
    }

    /// <summary>What a new line can be: first what people make here, and then what carriers can bring. A good that has a line is not here.</summary>
    public static IReadOnlyList<(Good Good, bool IsBring)> Choices(World world, IReadOnlyList<AskRow> rows, Entity place) => rows.Count >= AskRules.MostLines ? []
        : [.. AskRules.CanMake(world, place).Select(good => (good, false))
            .Concat(GoodKinds.All.Where(good => AskRules.CanBring(world, place, good) && IsKnown(world, good)).Select(good => (good, true)))
            .Where(choice => !rows.Any(row => row.Good == choice.good && row.IsBring == choice.Item2))];

    /// <summary>The order for a new line.</summary>
    public static AskFor Begin(World world, Entity place, Good good, bool isBring) =>
        new(place.Id, good, isBring ? AskForm.Bring : AskForm.Once, Math.Clamp(First, 1, Math.Max(1, isBring ? Storage.Room(world, place, good) : RoomFor(world, place, good))));

    /// <summary>The order for another number of the same line. It never goes below what is done, because the line would vanish.</summary>
    public static AskFor Change(Entity place, AskRow row, int step) => new(place.Id, row.Good, row.Form, Math.Clamp(row.Amount + step, LeastOf(row), Math.Max(LeastOf(row), row.Room)));

    public static AskFor Change(Entity place, AskRow row, AskForm form) => new(place.Id, row.Good, form, form == AskForm.Always ? 0 : Math.Max(1, Math.Min(row.Amount, form == AskForm.Once && row.Form != form ? row.Free : row.Room)));

    /// <summary>What a new line of this kind says before the click: its name, and where the city has the goods for it.</summary>
    public static (string Name, string Where) Offer(World world, Texts texts, Entity place, Good good, bool isBring)
    {
        var recipe = isBring ? null : world.Get<Building>(place).Kind.RecipeFor(good);
        var goods = isBring ? [good] : GoodKinds.All.Where(material => recipe?.In[material] > 0);
        return (texts[isBring ? "ask.new.bring" : "ask.new.make", texts[$"good.{good}"]], string.Join('\n', goods.Select(material => Where(world, texts, place, material))));
    }

    /// <summary>The price of a new line, before the click.</summary>
    public static IReadOnlyList<GoodLine> Price(World world, Texts texts, Entity place, Good good) =>
        Of(world, texts, [Begin(world, place, good, false)], place).FirstOrDefault(row => row.Good == good && !row.IsBring) is { } row ? Price(world, texts, place, row) : [];

    /// <summary>
    /// The materials and the work that are still to go, or nothing when carriers only bring something. Each has its own line, so
    /// a longer time moves no button.
    /// </summary>
    public static IReadOnlyList<GoodLine> Price(World world, Texts texts, Entity place, AskRow row)
    {
        if (row.IsBring || !world.TryGet<Building>(place, out var building) || building.Kind.RecipeFor(row.Good) is not { } recipe)
        {
            return [];
        }

        // "Always" has no end, so its price is the one of a single unit.
        var units = row.Form == AskForm.Always ? recipe.Amount : Math.Max(0, row.Meter.Most - row.Meter.Held);
        var batches = (units + recipe.Amount - 1) / recipe.Amount;
        if (batches == 0)
        {
            return [];
        }
        var cost = recipe.In.Times(batches);
        var there = CityGoods.Free(world);
        var held = world.Get<Stock>(place).Held;
        var missing = GoodKinds.All.Aggregate(Amounts.Empty, (all, good) => all.With(good, Math.Max(0, cost[good] - there[good] - held[good])));
        var people = Math.Max(1, HireSystem.Workers(world, place).Count);
        return
        [
            GoodLines.Costs(texts, cost, missing, row.Form == AskForm.Always ? texts["ask.each"] : ""),
            new(texts["work"], []) { Work = WorkWords.With(texts, recipe.Work * batches / Pace, people) },
        ];
    }

    /// <summary>The nearest thing to a remedy: a place of the city that makes the material that is missing.</summary>
    public static Entity? Maker(World world, Entity place, AskRow row)
    {
        if (!world.TryGet<Building>(place, out var building))
        {
            return null;
        }
        var there = CityGoods.Free(world);
        var lacks = row.IsBring ? (there[row.Good] == 0 ? row.Good : Good.None)
            : building.Kind.RecipeFor(row.Good) is { } recipe
                ? GoodKinds.All.FirstOrDefault(good => recipe.In[good] > there[good] + world.Get<Stock>(place).Held[good]) : Good.None;
        return lacks == Good.None ? null
            : world.Ours<Building>().Where(item => item.Entity != place && item.Component.Kind.Makes(lacks) && Storage.IsReady(world, item.Entity)).Select(item => (Entity?)item.Entity).FirstOrDefault();
    }

    private static string Where(World world, Texts texts, Entity place, Good good)
    {
        var here = world.Get<Stock>(place).Held[good];
        var stores = world.Ours<Stock>().Where(item => item.Entity != place && Storage.IsStore(world, item.Entity)).Sum(item => item.Component.Held[good]);
        return texts["ask.where", Cap(texts[$"good.{good}"]), here, stores, Math.Max(0, CityGoods.Free(world)[good] - stores)];
    }

    private static AskRow Row(World world, Texts texts, Entity place, AskLine line, int? kept)
    {
        var good = texts[$"good.{line.Good}"];
        var most = Storage.Capacity(world, place, line.Good);
        var amount = line.Form switch
        {
            AskForm.Keep => Math.Min(most, kept ?? ShelfRules.Of(world, place, line.Good).Most),
            AskForm.Always => most,
            _ => line.Amount,
        };

        // The arms in the hands of soldiers count as if they were here, because nobody makes others for them.
        var held = line.Ends ? line.Done : Math.Clamp(most - AskRules.RoomToMake(world, place, line.Good) - (most - ShelfRules.Of(world, place, line.Good).Most), 0, amount);
        var wait = AskRules.WaitOf(world, place, line);

        // Carriers fetch what the city has. A shelf that is full is the goal of "keep" and of "always". Both are no trouble.
        var there = CityGoods.Free(world);
        Good[] lacks = wait == AskWait.Materials ? [.. Lacks(world, place, line.Good)] : [];
        var gone = lacks.Where(lack => there[lack] == 0).ToArray();
        var isTrouble = gone.Length > 0 || wait == AskWait.Nowhere || (wait == AskWait.Full && line.Ends);
        return new(line.Good, Cap(good), line.Form, amount, new(held, amount, IsShort: isTrouble))
        {
            Sentence = texts[$"ask.says.{line.Form}", texts[$"units.{line.Good}", amount], held, good],
            Wait = wait switch
            {
                AskWait.None => "",
                AskWait.Turn => texts["ask.wait.Turn"],
                AskWait.Full => texts["ask.wait.Full"],
                AskWait.Nowhere => texts["ask.wait.Nowhere", good],
                _ => texts[gone.Length > 0 ? "ask.wait.Nowhere" : "ask.wait.Materials", string.Join(texts["and"], (gone.Length > 0 ? gone : lacks).Select(lack => texts[$"good.{lack}"]))],
            },
            Room = line.IsBring ? line.Done + Math.Max(1, Storage.Room(world, place, line.Good)) : line.Form == AskForm.Once ? line.Done + Math.Max(1, RoomFor(world, place, line.Good)) : most,
            Free = RoomFor(world, place, line.Good),
            IsNow = wait == AskWait.None,
        };
    }

    // The least number that keeps the line. What is done stays done.
    private static int LeastOf(AskRow row) => row.Form is AskForm.Once or AskForm.Bring ? row.Meter.Held + 1 : 1;

    private static int RoomFor(World world, Entity place, Good good) => Math.Max(AskRules.RoomToMake(world, place, good), 0);

    private static IEnumerable<Good> Lacks(World world, Entity place, Good good) =>
        world.Get<Building>(place).Kind.RecipeFor(good) is { } recipe
            ? GoodKinds.All.Where(material => world.Get<Stock>(place).Held[material] < recipe.In[material])
            : [];

    // A long list of goods that nobody ever saw helps nobody. The city has it, or somebody makes it.
    private static bool IsKnown(World world, Good good) => CityGoods.Free(world)[good] > 0 || world.Ours<Building>().Any(item => item.Component.Kind.Makes(good));

    private static string Cap(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..];
}
