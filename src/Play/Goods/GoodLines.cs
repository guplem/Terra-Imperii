using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Goods;

/// <summary>Says with pictures and numbers what a thing costs, makes and holds.</summary>
public static class GoodLines
{
    /// <summary>A price. A good that the city lacks shows how much of it is there.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="cost">The whole price.</param>
    /// <param name="missing">The part of the price that the city does not have.</param>
    /// <param name="each">What the price is for, such as "for each 2 m". It is empty for the whole thing.</param>
    /// <param name="work">The work in words, or nothing when nobody knows it.</param>
    /// <param name="parts">The parts of the work, for a tip.</param>
    /// <param name="time">The work as a number, such as "4.5 days". It stands beside the hammer in place of the words.</param>
    public static GoodLine Costs(Texts texts, Amounts cost, Amounts missing, string each = "", string work = "", string parts = "", string time = "") =>
        new("", [.. Used(cost).Select(good => missing[good] > 0
            ? new GoodSign(good, texts[$"good.{good}"], $"{cost[good] - missing[good]}/{cost[good]}", true)
            : Of(texts, good, cost[good]))])
        {
            Words = cost.Total == 0 && work.Length == 0 ? texts["goods.work"] : each,
            Work = time.Length > 0 ? time : work,
            WorkMore = parts,
            Name = $"{BuildingWords.Costs(texts, cost)} {each}".TrimEnd() + (missing.Total == 0 ? "" : $". {texts["missing", BuildingWords.Price(texts, missing)]}") + (work.Length == 0 ? "" : $"{(missing.Total == 0 ? "." : "")} {texts["work"]}: {work}"),
        };

    /// <summary>The price of a building of the menu.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="kind">The building.</param>
    /// <param name="copies">How many of them.</param>
    /// <param name="missing">The part of the price that the city does not have.</param>
    /// <param name="change">The work to put them in the place of others, or null when no place exists yet.</param>
    public static GoodLine Costs(Texts texts, BuildingKind kind, int copies, Amounts missing, CostEstimate? change = null)
    {
        var least = CostEstimates.Least(kind);
        return Costs(
            texts,
            kind.Cost.Times(copies),
            missing,
            kind.Deck is null ? "" : texts["goods.each-piece", Land.CellSize / 1000],
            change is null ? WorkWords.From(texts, least) : WorkWords.About(texts, change),
            WorkWords.Parts(texts, change ?? least),
            change is null ? texts["work.from", WorkWords.Brief(texts, least.Total)] : WorkWords.Brief(texts, change.Total));
    }

    /// <summary>The price of a building of the menu, and behind an arrow what it makes: a good, or lessons.</summary>
    public static GoodLine Offer(Texts texts, BuildingKind kind, int copies, Amounts missing, CostEstimate? change = null)
    {
        var price = Costs(texts, kind, copies, missing, change);
        var made = kind.Recipe?.Out is { } good and not Good.None ? good : kind.Gathers;
        return made != Good.None ? price with { Into = [new(made, texts[$"good.{made}"], "")], Name = $"{price.Name}. {texts["recipe.gathers", texts[$"good.{made}"]]}" }
            : kind.Recipe is null ? price
            : price with { Words = texts["goods.lessons"], MakesWords = true };
    }

    /// <summary>The work of a site, done and to go, or the true work of a ready building. It is null when nobody counted it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="building">The building.</param>
    /// <param name="left">What a site still needs, or null when nobody can reach it.</param>
    public static GoodLine? Work(World world, Texts texts, Entity building, Func<CostEstimate?> left)
    {
        if (!world.TryGet<SiteWork>(building, out var work) || (!world.Has<Site>(building) && work.Done.Total == 0))
        {
            return null;
        }
        if (!world.Has<Site>(building))
        {
            return new GoodLine(texts["work.took"], []) { Work = WorkWords.Took(texts, work), WorkMore = WorkWords.Parts(texts, work.Done) }.With(CoinWords.Site(world, texts, building, null));
        }
        var still = left();
        return new GoodLine(texts["work"], [])
        {
            Work = WorkWords.Site(texts, work.Done, still),
            WorkMore = string.Join('\n', new[] { ("work.done", work.Done), ("work.left", still) }.Where(part => part.Item2 is { Total: > 0 }).Select(part => $"{texts[part.Item1]}: {WorkWords.Parts(texts, part.Item2)}")),
        }.With(CoinWords.Site(world, texts, building, still));
    }

    /// <summary>What one piece of work makes from what, or null when the building makes nothing.</summary>
    public static GoodLine? Recipe(World world, Texts texts, BuildingKind kind)
    {
        if (BuildingWords.Recipe(world, texts, kind) is not { } name)
        {
            return null;
        }
        var title = texts["goods.makes"];
        if (kind.Recipes.Count > 1)
        {
            return new(title, [.. kind.Recipes.Select(made => new GoodSign(made.Out, texts[$"good.{made.Out}"], ""))]) { Name = name };
        }
        if (kind.Recipe is not { } recipe)
        {
            // The number depends on the field or on the trees.
            return new(title, [new(kind.Gathers, texts[$"good.{kind.Gathers}"], "")]) { Name = name };
        }
        GoodSign[] from = [.. Used(recipe.In).Select(good => Of(texts, good, recipe.In[good]))];
        if (recipe.Out == Good.None)
        {
            return new(title, from) { Words = texts["goods.lesson"], MakesWords = true, Name = name };
        }
        GoodSign[] made = [Of(texts, recipe.Out, Gains.Batch(world, Ownership.FirstCity, recipe))];
        return from.Length == 0 ? new(title, made) { Name = name } : new(title, from) { Into = made, Name = name };
    }

    /// <summary>
    /// What is in a site, a store or a workplace, and how much fits. It is empty for a building that holds nothing. A home
    /// has its own lines.
    /// </summary>
    public static IReadOnlyList<GoodLine> Inside(World world, Texts texts, Entity building)
    {
        if (!world.TryGet<Building>(building, out var place))
        {
            return [];
        }
        var held = world.TryGet<Stock>(building, out var stock) ? stock.Held : Amounts.Empty;
        int Limit(Good good) => Storage.Limit(world, building, good);
        if (world.Has<Site>(building))
        {
            var stored = SiteWords.There(world);
            var lacks = SiteWords.Lacks(world, building, stored);
            bool IsBehind(Good good) => SiteWords.IsBehind(world, building, good, stored, lacks);
            var comes = SiteWords.Comes(world, building);
            string More(Good good) => held[good] >= Limit(good) ? texts["site.good.all"]
                : lacks[good] > 0 ? texts[IsBehind(good) ? "site.good.behind" : "site.good.lacks", texts[$"units.{good}", lacks[good]]]
                : comes[good] > 0 ? texts["site.good.comes", texts[$"units.{good}", comes[good]]]
                : texts["site.good.soon"];
            GoodSign[] there = [.. Used(place.Kind.Cost).Select(good => Of(texts, good, held[good], Limit(good)) with { More = More(good) })];

            // What the city lacks has a line of its own. A warning beside "0 of 30" would look as if the city had no stone.
            GoodSign[] missing = [.. Used(lacks).Select(good => Of(texts, good, lacks[good], isMissing: true) with { More = More(good) })];
            return [.. new GoodLine[] { new(texts["goods.at-site"], there), new(texts[Used(lacks).Any(IsBehind) ? "goods.still-missing" : "goods.city-lacks"], missing) }.Where(line => line.Signs.Count > 0)];
        }
        var goesAway = world.Has<Demolition>(building);
        if (place.Kind.ShelfLimit > 0 || goesAway)
        {
            // The same groups as in the top bar, each on a line of its own. All that people build with is one of them.
            var rows = Used(held).GroupBy(good => BarGroups.Of(good) is var group && BarGroups.IsAlone(group) ? BarGroup.Materials : group)
                .OrderBy(row => row.Key).Select(row => row.OrderBy(BarGroups.Of).Select(good => Of(texts, good, held[good], Limit(good))));
            GoodLine[] all = [.. rows.Select((row, i) => new GoodLine(i == 0 ? texts["goods.inside"] : "", [.. row]))];
            return all.Length > 0 || goesAway ? all : [new(texts["goods.inside"], []) { Words = texts["goods.nothing"] }];
        }
        var recipe = place.Kind.Recipe;
        List<GoodLine> lines = [];
        void Add(string title, IEnumerable<Good> goods, string words = "")
        {
            GoodSign[] signs = [.. goods.Select(good => Of(texts, good, held[good], Limit(good), held[good] < (recipe?.In[good] ?? 0) || (good == Good.Wood && WorkFire.LacksWood(world, building))))];
            if (signs.Length > 0 || words.Length > 0)
            {
                lines.Add(new(texts[title], signs) { Words = words });
            }
        }
        bool IsNeeded(Good good) => place.Kind.In[good] > 0 || (good == Good.Wood && WorkFire.IsNeeded(place.Kind));
        bool IsMade(Good good) => place.Kind.Makes(good);
        Add("goods.needs", GoodKinds.All.Where(IsNeeded));
        Add("goods.makes", GoodKinds.All.Where(good => !IsNeeded(good) && IsMade(good)), recipe is { Out: Good.None } ? texts["goods.lessons"] : "");

        // A place for tools has several kinds with one place for all, so an empty kind says nothing beside another one.
        var hasTool = GoodKinds.Tools.Any(tool => held[tool] > 0);
        bool IsEmptyKind(Good good) => GoodKinds.Of(good).Tool is { } tool && held[good] == 0 && (hasTool || !tool.IsByHand);
        Add("goods.keeps", GoodKinds.All.Where(good => !IsNeeded(good) && !IsMade(good) && !IsEmptyKind(good) && (held[good] > 0 || Limit(good) > 0)));
        if (Spring(world, texts, building) is { } spring)
        {
            lines.Add(spring);
        }
        return lines;
    }

    /// <summary>What a workplace says beside the bars of its goods: the lessons of a school, and the wool that still grows.</summary>
    public static IReadOnlyList<GoodLine> BesideShelves(World world, Texts texts, Entity building)
    {
        var lessons = world.TryGet<Building>(building, out var place) && place.Kind.Recipe is { Out: Good.None }
            ? new GoodLine(texts["goods.makes"], []) { Words = texts["goods.lessons"] }
            : null;
        return [.. new[] { lessons, Spring(world, texts, building) }.OfType<GoodLine>()];
    }

    private static GoodLine? Spring(World world, Texts texts, Entity building) =>
        world.TryGet<Flock>(building, out var flock) && Flocks.Wool(flock) is var wool and > 0 ? new(texts["goods.spring"], [Of(texts, Good.Wool, wool)]) : null;

    /// <summary>What lies on a cart, and how much of it fits.</summary>
    public static GoodLine Cart(World world, Texts texts, Entity cart) =>
        world.TryGet<Carrier>(cart, out var carrier) && carrier.Load != Good.None
            ? new("", [Of(texts, carrier.Load, carrier.Amount, carrier.Kind.Capacity(carrier.Load))]) { Name = CartWords.Load(world, texts, cart.Id) }
            : new("", []) { Words = texts["cart.empty"] };

    /// <summary>What each carrier of a trade brings, and what goes away with them.</summary>
    public static IReadOnlyList<GoodLine> Trade(Texts texts, Load brings, Load takes) =>
        [.. new[] { Of(texts, "goods.brings", brings), Of(texts, "goods.takes", takes) }.OfType<GoodLine>()];

    /// <summary>One load behind a word, or null for no load.</summary>
    public static GoodLine? Of(Texts texts, string title, Load load) =>
        load.Amount == 0 ? null : new(texts[title], [Of(texts, load.Good, load.Amount)]);

    private static IEnumerable<Good> Used(Amounts amounts) => GoodKinds.All.Where(good => amounts[good] > 0);

    // A home keeps its wood in spring, when it has no limit. "6 of 0" would be nonsense.
    private static GoodSign Of(Texts texts, Good good, int amount, int limit = 0, bool isMissing = false) =>
        new(good, texts[$"good.{good}"], limit > 0 && amount <= limit ? texts["goods.of", amount, limit] : $"{amount}", isMissing);
}
