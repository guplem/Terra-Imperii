using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Play.Panels;

/// <summary>One good of a place as a count: its name and a number, with no bar.</summary>
/// <param name="Good">The good, or none for the coins.</param>
/// <param name="Name">Its name, with a capital letter.</param>
/// <param name="Number">Such as "0 of 2".</param>
/// <param name="More">What a tip says, such as where the rest is.</param>
public sealed record GoodCount(Good Good, string Name, string Number, string More = "")
{
    /// <summary>Something waits for more of it, and the city has none to bring.</summary>
    public bool IsShort { get; init; }

    /// <summary>All that a site needs of it is there.</summary>
    public bool IsWhole { get; init; }
}

/// <summary>What the panel of a home, a site and a demolition counts. A store and a workplace have marks that the player moves, so they have their own rows.</summary>
public static class GoodCounts
{
    /// <summary>How far a site or a demolition is. It is the only bar of these panels.</summary>
    public static MeterState Work(World world, Entity place)
    {
        var done = world.Has<Demolition>(place) ? Demolishing.Progress(world, place) : Construction.Progress(world, place);
        return new(done, 1000, Words: $"{done / 10} %");
    }

    /// <summary>What lies at the site. "!" stands at a good that the city itself lacks.</summary>
    public static IReadOnlyList<GoodCount> Site(World world, Texts texts, Entity site)
    {
        if (!world.TryGet<Building>(site, out var place) || !world.Has<Site>(site))
        {
            return [];
        }
        var there = SiteWords.There(world);
        var (lacks, comes) = (SiteWords.Lacks(world, site, there), SiteWords.Comes(world, site));
        return [.. GoodKinds.All.Where(good => place.Kind.Cost[good] > 0).Select(good =>
        {
            var (held, most) = (Storage.Held(world, site, good), Storage.Limit(world, site, good));
            var more = held >= most ? texts["site.good.all"]
                : lacks[good] > 0 && SiteWords.IsBehind(world, site, good, there, lacks) ? texts["site.good.behind", texts[$"units.{good}", lacks[good]]]
                : lacks[good] > 0 ? SiteWords.LacksWords(world, texts, good, lacks[good])
                : comes[good] > 0 ? texts["site.good.comes", texts[$"units.{good}", comes[good]]]
                : texts["site.good.soon"];
            return Of(texts, good, texts["goods.of", held, most], more) with { IsShort = lacks[good] > 0, IsWhole = held >= most };
        })];
    }

    /// <summary>The coins of a site: what the city paid, of what it will pay. It is null when nobody pays.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="site">The site.</param>
    /// <param name="left">What it still needs, or null when nobody can reach it.</param>
    public static GoodCount? Coins(World world, Texts texts, Entity site, CostEstimate? left) =>
        CoinWords.OfSite(world, site, left) is not var (paid, all) ? null
        : new(Good.None, CoinWords.Own(world, texts)["coins.name"], all > paid ? texts["goods.of", paid, all] : $"{paid}", CoinWords.Site(world, texts, site, left).Words);

    /// <summary>What a demolition gives back: a part of the building, and all that lies in it.</summary>
    public static IReadOnlyList<GoodCount> Back(World world, Texts texts, Entity place) => !world.TryGet<Building>(place, out var building) ? []
        : [.. GoodKinds.All.Select(good => (Good: good, Amount: Storage.Held(world, place, good) + building.Kind.Rest(good)))
            .Where(item => item.Amount > 0).Select(item => Of(texts, item.Good, $"{item.Amount}"))];

    /// <summary>The food and the wood of a home. Out of the cold season, no limit counts for the wood.</summary>
    public static IReadOnlyList<GoodCount> Home(World world, Texts texts, Entity home)
    {
        if (!world.TryGet<Stock>(home, out var stock) || !world.Has<Building>(home))
        {
            return [];
        }
        var (hasPeople, hasFood) = (HomeWords.People(world, home.Id).Count > 0, HomeWords.FoodDays(world, home.Id) > 0);
        var (fire, level) = HomeWords.Firewood(world, texts, home.Id);
        GoodCount[] supper = [.. ((Good[])[Good.Stew, Good.Water]).Where(good => stock.Held[good] > 0)
            .Select(good => Of(texts, good, $"{stock.Held[good]}", texts[good == Good.Water ? "home.jar.help" : Supper.IsHot(world, home) ? "home.stew.hot" : "home.stew.cold"]))];
        return [.. supper, .. GoodKinds.Foods.Where(food => food != Good.Stew).Append(Good.Wood).Select(good => (Good: good, Held: stock.Held[good], Most: Storage.Limit(world, home, good)))
            .Where(item => item.Held > 0 || item.Most > 0).Select(item =>
        {
            var isWood = item.Good == Good.Wood;
            var more = isWood ? $"{fire}. {texts["fire.help"]}" : $"{(hasPeople ? $"{HomeWords.Food(world, texts, home.Id)}. " : "")}{texts["home.pantry.help"]}";
            more = item.Held < item.Most ? $"{texts["home.wanted", texts[$"units.{item.Good}", item.Most - item.Held]]}. {more}" : more;
            return Of(texts, item.Good, item.Held > item.Most ? $"{item.Held}" : texts["goods.of", item.Held, item.Most], more) with { IsShort = isWood ? level != Level.Good : hasPeople && !hasFood };
        })];
    }

    private static GoodCount Of(Texts texts, Good good, string number, string more = "") =>
        new(good, texts[$"good.{good}"] is var name ? $"{char.ToUpperInvariant(name[0])}{name[1..]}" : "", number, more);
}
