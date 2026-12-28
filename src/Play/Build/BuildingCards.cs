using Terra.Play.Cities;
using Terra.Play.Knowledge;
using Terra.Play.Money;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Build;

/// <summary>
/// Makes the card of a building for the menu. Each number comes from the rules, so a changed rule changes the card too. Only
/// the purpose (<c>about.*</c>) and the place (<c>card.where.*</c>) are written by hand.
/// </summary>
public static class BuildingCards
{
    /// <summary>A longer list of goods is hard to read, so one word stands for all of them.</summary>
    private const int MostGoods = 4;

    private const int MostGains = 2;

    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the people of the city.</param>
    /// <param name="design">The building.</param>
    /// <param name="change">The buildings that it takes the place of, or null for a new one.</param>
    /// <param name="work">The work of that change. Without a place, the card says the work with all goods beside the site.</param>
    public static BuildingCard Of(World world, Texts texts, Design design, Replacing? change = null, CostEstimate? work = null)
    {
        var kind = BuildMenu.KindOf(world, design);
        var copies = Math.Max(1, change?.Fits.Count ?? 1);
        var missing = BuildMenu.Missing(world, design, copies);
        var cost = work ?? CostEstimates.Least(kind);
        var (block, note) = Reasons(world, texts, design, change, missing, cost);
        CardRow?[] rows =
        [
            Needs(texts, kind, copies, missing),
            Build(world, texts, kind, copies, cost),
            Makes(world, texts, kind),
            Gives(world, texts, kind),
            Row(texts, CardPart.Work, Work(world, texts, kind)),
            Row(texts, CardPart.Use, Use(world, texts, kind)),
            texts.Has($"card.where.{kind.Role}") ? Row(texts, CardPart.Where, new CardItem(texts[$"card.where.{kind.Role}"])) : null,
            Better(world, texts, design, kind),
        ];
        return new(
            BuildingWords.Name(texts, design),
            block,
            (design.People is { } people ? texts.In(people) : texts)[$"about.{design.Type}"],
            [.. rows.OfType<CardRow>()],
            note)
        {
            IsLocked = KnowledgeRules.Check(world, design, Ownership.FirstCity) is Refusal.NotKnown or Refusal.LaterStage,
        };
    }

    /// <summary>The jobs of a building, such as "3 jobs", or null when nobody works there.</summary>
    public static CardItem? Work(World world, Texts texts, BuildingKind kind) =>
        PlaceParts.IsBench(kind) ? new(texts["card.bench", 1]) { Sign = CardSign.Person }
        : Shops.Jobs(world, kind, Ownership.FirstCity) is var jobs and > 0 ? new(texts["card.jobs", jobs]) { Sign = CardSign.Person } : null;

    /// <summary>
    /// How many people use the building at one time and do not work there, or null. Drinking has no limit, and a home says its
    /// beds.
    /// </summary>
    public static CardItem? Use(World world, Texts texts, BuildingKind kind) =>
        Users(world, kind) is var places and > 0 ? new(texts[kind.Role == Role.School ? "card.pupils" : "card.visitors", places]) { Sign = CardSign.People } : null;

    private static int Users(World world, BuildingKind kind) => PlaceParts.UsePlaces(world, kind, Ownership.FirstCity);

    /// <summary>What the use gives: knowledge to the city, or joy to the visitor. Null for a building with no such places.</summary>
    public static CardItem? UseGives(World world, Texts texts, BuildingKind kind) =>
        kind.Role == Role.School ? new(texts["card.knowledge"]) { Sign = CardSign.Knowledge }
        : PastimeKinds.In(Culture.Of(world), kind) is not null && kind.Guests!.Joy is > 0 and var joy ? new(texts["card.joy", joy]) { Sign = CardSign.Mood }
        : null;

    private static (string Block, string Note) Reasons(World world, Texts texts, Design design, Replacing? change, Amounts missing, CostEstimate cost)
    {
        if (StageWords.Missing(world, texts, design) is { } later)
        {
            return (later, "");
        }
        if (KnowledgeWords.Missing(world, texts, design) is { } unknown)
        {
            return (unknown, texts["knowledge.open"]);
        }
        if (change is { Fits.Count: 0, Refused: [var first, ..] })
        {
            return (texts[Response.KeyOf(first.Reason)], "");
        }
        var lacks = BuildMenu.LacksMaterial(world, design) is { } material ? texts[$"missing.{material}"] : "";
        string?[] notes =
        [
            change is null ? null : texts["replace.fits", change.Fits.Count, change.Fits.Count + change.Refused.Count],
            missing.Total > 0 && lacks.Length == 0 ? texts["missing.wait"] : null,
            CoinWords.TooDear(world, texts, cost),
        ];
        return (lacks, string.Join('\n', notes.OfType<string>()));
    }

    private static CardRow? Needs(Texts texts, BuildingKind kind, int copies, Amounts missing)
    {
        var cost = kind.Cost.Times(copies);
        List<CardItem> goods = [.. GoodKinds.All.Where(good => cost[good] > 0).Select(good => new CardItem(
            $"{(missing[good] > 0 ? $"{cost[good] - missing[good]}/{cost[good]}" : $"{cost[good]}")} {texts[$"good.{good}"]}") { Good = good, IsMissing = missing[good] > 0 })];
        if (goods.Count > 0 && kind.Open)
        {
            goods.Add(new(Piece(texts)));
        }
        if (kind.GivesBack.Total > 0)
        {
            goods.Add(new(texts["card.back", texts.List([.. GoodKinds.All.Where(good => kind.GivesBack[good] > 0).Select(good => texts[$"good.{good}"])])]));
        }
        return Row(texts, CardPart.Needs, goods);
    }

    private static CardRow? Build(World world, Texts texts, BuildingKind kind, int copies, CostEstimate cost) => Row(
        texts,
        CardPart.Build,
        new(kind.Open ? $"{WorkWords.Time(texts, cost.Total)} {Piece(texts)}" : WorkWords.Alone(texts, cost.Total)) { Sign = CardSign.Hammer },
        new(WorkWords.Builders(texts, copies)) { Sign = CardSign.Person },
        CoinWords.Work(world, texts, cost) is { } coins ? new(coins) { Sign = CardSign.Coin } : null);

    // The price of a road, a canal and a bridge is the one of a single cell.
    private static string Piece(Texts texts) => texts["goods.each-piece", Land.CellSize / 1000];

    private static CardRow? Makes(World world, Texts texts, BuildingKind kind)
    {
        CardItem Of(Good good) => new(texts[$"good.{good}"]) { Good = good };
        List<CardItem> made = kind.Role switch
        {
            // Each plot gives one sack.
            Role.Farm => [new(texts["card.harvest", texts[$"units.{kind.Gathers}", kind.MostPlots]]) { Good = kind.Gathers }],
            Role.Gather => [.. WildKinds.Goods.Select(Of)],
            Role.School => [UseGives(world, texts, kind)!],
            Role.Herd => [.. kind.Recipes.Select(recipe => new CardItem(texts["card.in-spring", texts[$"good.{recipe.Out}"]]) { Good = recipe.Out })],
            _ when kind.Recipes.Count > MostGoods && kind.Recipes.All(recipe => GoodKinds.IsTool(recipe.Out)) => [new(texts["card.tools"]) { Good = kind.Recipes[0].Out }],
            _ => [.. kind.Recipes.Select(recipe => recipe.Out).Append(kind.Gathers).Where(good => good != Good.None).Select(Of)],
        };
        var from = GoodKinds.All.Where(good => kind.In[good] > 0).ToList();
        if (WorkFire.IsNeeded(kind) && !from.Contains(Good.Wood))
        {
            from.Add(Good.Wood);
        }
        if (made.Count > 0 && from.Count > 0)
        {
            made.Add(new(texts["card.with", texts.List([.. from.Select(good => texts[$"good.{good}"])])]));
        }
        return Row(texts, CardPart.Makes, made);
    }

    private static CardRow? Gives(World world, Texts texts, BuildingKind kind)
    {
        List<CardItem> gives = [];
        if (kind.Home is { } home)
        {
            gives.Add(new(texts["card.beds", home.Beds]) { Sign = CardSign.Bed });
            if (home.Comfort > 0)
            {
                gives.Add(new(texts["card.mood", home.Comfort]) { Sign = CardSign.Mood });
            }
        }
        if (kind.Role != Role.School && UseGives(world, texts, kind) is { } joy)
        {
            gives.Add(joy);
        }
        if (kind.ShelfLimit > 0)
        {
            if (kind.ShelfLimitOf(Good.Wood) != kind.ShelfLimit)
            {
                gives.Add(new(texts["card.room.building", Room(world, kind.ShelfLimitOf(Good.Wood))]));
                gives.Add(new(texts["card.room.other", Room(world, kind.ShelfLimit)]));
            }
            else
            {
                gives.Add(new(texts["card.room", Room(world, kind.ShelfLimit)]));
            }
            gives.Add(new(texts["card.room.tool", Storage.ToolsOnARack]));
        }
        return Row(texts, CardPart.Gives, gives);
    }

    /// <summary>
    /// What it gives more than the simpler building of the same role in this city: the two largest gains, because a list of all is
    /// hard to read. Where both give the same, there is no row: a player must never pay for a promise.
    /// </summary>
    private static CardRow? Better(World world, Texts texts, Design design, BuildingKind kind)
    {
        var people = Culture.PeopleOf(world);
        if (people.All(kind.Role).Where(type => type != design.Type && people.Of(type).Stage < kind.Stage).Select(type => (BuildingType?)type).LastOrDefault() is not { } simple)
        {
            return null;
        }
        var before = people.Of(simple);
        var (beds, mood) = ((kind.Home?.Beds ?? 0) - (before.Home?.Beds ?? 0), (kind.Home?.Comfort ?? 0) - (before.Home?.Comfort ?? 0));
        var sacks = kind.Role == Role.Farm ? kind.MostPlots - before.MostPlots : 0;
        var visitors = Users(world, kind) - Users(world, before);
        mood += (kind.Guests?.Joy ?? 0) - (before.Guests?.Joy ?? 0);
        var jobs = Shops.Jobs(world, kind, Ownership.FirstCity) - Shops.Jobs(world, before, Ownership.FirstCity);
        var room = Room(world, kind.ShelfLimit) - Room(world, before.ShelfLimit);
        var isThrifty = WorkFire.IsNeeded(kind) && kind.LogTicks > before.LogTicks && before.LogTicks > 0;
        string?[] more =
        [
            beds > 0 ? texts["better.beds", beds] : null,
            mood > 0 ? texts["better.mood", mood] : null,
            sacks > 0 ? texts["better.harvest", sacks] : null,
            More(world, kind, before) is (var good, var percent and > 0) ? texts["better.output", percent, texts[$"good.{good}"]] : null,
            visitors > 0 ? texts["better.visitors", visitors] : null,
            room > 0 ? texts["better.room", room] : null,
            jobs > 0 ? texts["better.jobs", jobs] : null,
            isThrifty ? texts["better.fire", 100 - (before.LogTicks * 100 / kind.LogTicks)] : null,
        ];
        string[] all = [.. more.OfType<string>().Take(MostGains)];
        return Row(
            texts,
            CardPart.Better,
            all.Length == 0 ? null : new($"{texts.List(all)} {texts[$"than.{simple}"]}"),
            kind.Deck is { TakesWheels: true } && before.Deck is { TakesWheels: false } ? new(texts["better.wheels"]) : null);
    }

    // The good of which all its workers together make more than those of the other one, and how many percent more.
    private static (Good Good, long Percent)? More(World world, BuildingKind kind, BuildingKind before)
    {
        long Pace(BuildingKind place, Recipe recipe) => 1_000_000L * recipe.Amount * Math.Max(1, Shops.Jobs(world, place, Ownership.FirstCity)) / recipe.Work;
        return kind.Recipe is { Out: not Good.None } now && before.RecipeFor(now.Out) is { } old ? (now.Out, (Pace(kind, now) * 100 / Pace(before, old)) - 100) : null;
    }

    private static int Room(World world, int shelf) => shelf * Gains.Percent(world, Ownership.FirstCity, Gain.Shelves) / 100;

    private static CardRow? Row(Texts texts, CardPart part, params IEnumerable<CardItem?> items) =>
        items.OfType<CardItem>().ToArray() is { Length: > 0 } all ? new(part, texts[$"card.{part}"], all) : null;
}
