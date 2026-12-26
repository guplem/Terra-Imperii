using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Panels;

/// <summary>What happens in a building now, in at most five words. When all goes well, it says nothing.</summary>
/// <param name="Words">The words, or nothing.</param>
/// <param name="Level">Low waits for something, and bad is a danger.</param>
/// <param name="Helper">The place that can help, or 0.</param>
/// <param name="Lacks">The goods that the city itself lacks, behind the words.</param>
public sealed record BuildingNow(string Words, Level Level, int Helper, IReadOnlyList<GoodSign> Lacks)
{
    // All other states are no problem: the city has enough, or the season is not the right one.
    private static readonly HashSet<string> Waits =
    [
        "canal-dry", "no-workers", "dug-out", "no-trees", "nothing-wild", "sheep-no-grass", "sheep-dry", "output-full", "waits-for", "store-full", "site-waits",
    ];

    public static BuildingNow Of(World world, Texts texts, int id)
    {
        var entity = new Entity(id);
        if (!world.Has<Building>(entity))
        {
            return new("", Level.Good, 0, []);
        }
        if (HomeWords.IsHome(world, id) && HomeWords.People(world, id).Count > 0)
        {
            return HomeWords.FoodDays(world, id) == 0 ? new(texts["brief.no-food"], Level.Bad, 0, [])
                : HomeWords.Firewood(world, texts, id).Level == Level.Bad ? new(texts["brief.no-wood"], Level.Bad, 0, [])
                : new("", Level.Good, 0, []);
        }
        var state = BuildingWords.StateOf(world, texts, id);
        var name = state.Key["state.".Length..];
        var key = $"brief.{name}";
        if (!texts.Has(key))
        {
            return new("", Level.Good, 0, []);
        }

        // A price in a sentence is long. Here the goods are signs.
        GoodSign[] lacks = name == "site-waits" ? [.. Signs(texts, SiteWords.Lacks(world, entity, SiteWords.There(world)))] : [];
        return new(new Saying(key, state.Values).In(texts), Waits.Contains(name) ? Level.Low : Level.Good, HelperOf(world, entity, name), lacks);
    }

    private static IEnumerable<GoodSign> Signs(Texts texts, Amounts goods) =>
        GoodKinds.All.Where(good => goods[good] > 0).Select(good => new GoodSign(good, texts[$"good.{good}"], $"{goods[good]}", true));

    // Who waits for a good looks at the place that makes it, and who is full looks at the store.
    private static int HelperOf(World world, Entity place, string state)
    {
        if (state == "output-full")
        {
            return Nearest(world, place, other => Storage.IsStore(world, other));
        }
        if (state != "waits-for" || world.Get<Building>(place).Kind.Recipe is not { } recipe)
        {
            return 0;
        }
        var held = world.Get<Stock>(place).Held;
        return GoodKinds.All.Where(good => held[good] < recipe.In[good])
            .Select(good => Nearest(world, place, other => Storage.IsReady(world, other) && Storage.IsMade(world, other, good)))
            .FirstOrDefault(maker => maker != 0);
    }

    private static int Nearest(World world, Entity from, Func<Entity, bool> fits)
    {
        var here = world.Get<Building>(from).Middle;
        return world.Ours<Building>().Where(item => item.Entity != from && fits(item.Entity))
            .OrderBy(item => Math.Abs((long)item.Component.Middle.X - here.X) + Math.Abs((long)item.Component.Middle.Z - here.Z))
            .Select(item => item.Entity.Id).FirstOrDefault();
    }
}
