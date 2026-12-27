using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;

namespace Terra.Play.Panels;

/// <summary>One good as a meter.</summary>
/// <param name="Good">The good.</param>
/// <param name="Name">Its name.</param>
/// <param name="Meter">What is there and what fits.</param>
/// <param name="More">What a tip says, such as where the rest is.</param>
public sealed record GoodMeter(Good Good, string Name, MeterState Meter, string More);

/// <summary>The meters of a home and of a site. A store and a workplace have marks that the player moves, so they have their own rows.</summary>
public static class GoodMeters
{
    /// <summary>What lies at the site. "!" stands at a good that the city itself lacks.</summary>
    public static IReadOnlyList<GoodMeter> Site(World world, Texts texts, Entity site)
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
                : lacks[good] > 0 ? texts[SiteWords.IsBehind(world, site, good, there, lacks) ? "site.good.behind" : "site.good.lacks", texts[$"units.{good}", lacks[good]]]
                : comes[good] > 0 ? texts["site.good.comes", texts[$"units.{good}", comes[good]]]
                : texts["site.good.soon"];
            return new GoodMeter(good, texts[$"good.{good}"], new(held, most, IsShort: lacks[good] > 0), more);
        })];
    }

    /// <summary>The work of a site: what is done, and the time that is still to go for two people.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="site">The site.</param>
    /// <param name="left">What it still needs, or null when nobody can reach it.</param>
    public static MeterState SiteWork(World world, Texts texts, Entity site, CostEstimate? left) =>
        new(Construction.Progress(world, site), 1000, IsShort: left is null, Words: left is null ? texts["work.no-way.brief"] : WorkWords.Brief(texts, left.Total));

    /// <summary>The food and the wood of a home. Out of the cold season, no limit counts for the wood.</summary>
    public static IReadOnlyList<GoodMeter> Home(World world, Texts texts, Entity home)
    {
        if (!world.TryGet<Stock>(home, out var stock) || !world.Has<Building>(home))
        {
            return [];
        }
        var (hasPeople, hasFood) = (HomeWords.People(world, home.Id).Count > 0, HomeWords.FoodDays(world, home.Id) > 0);
        var (fire, level) = HomeWords.Firewood(world, texts, home.Id);
        return [.. GoodKinds.Foods.Append(Good.Wood).Select(good => (Good: good, Held: stock.Held[good], Most: Storage.Limit(world, home, good)))
            .Where(item => item.Held > 0 || item.Most > 0).Select(item =>
        {
            var isWood = item.Good == Good.Wood;
            var isShort = isWood ? level != Level.Good : hasPeople && !hasFood;
            var more = isWood ? $"{fire}. {texts["fire.help"]}" : $"{(hasPeople ? $"{HomeWords.Food(world, texts, home.Id)}. " : "")}{texts["home.pantry.help"]}";
            more = item.Held < item.Most ? $"{texts["home.wanted", texts[$"units.{item.Good}", item.Most - item.Held]]}. {more}" : more;
            var least = hasPeople && item.Most > 0 ? ShelfRules.Of(world, home, item.Good).Least : 0;
            return new GoodMeter(item.Good, texts[$"good.{item.Good}"], new(item.Held, Math.Max(item.Most, item.Held), least < item.Most ? least : 0, IsShort: isShort, Words: item.Held > item.Most ? $"{item.Held}" : null), more);
        })];
    }
}
