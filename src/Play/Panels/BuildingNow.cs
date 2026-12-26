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
        "canal-dry", "no-workers", "dug-out", "no-trees", "nothing-wild", "sheep-no-grass", "sheep-dry", "stable-hungry", "stable-shut", "output-full", "waits-for", "no-fire", "store-full", "site-waits",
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
        GoodSign[] lacks = [];
        if (name == "site-waits")
        {
            var there = SiteWords.There(world);
            var goods = SiteWords.Lacks(world, entity, there);
            lacks = [.. Signs(texts, goods)];

            // The city can have the goods for an older site. Then "the city lacks them" would be false.
            key = GoodKinds.All.Any(good => goods[good] > 0 && SiteWords.IsBehind(world, entity, good, there, goods)) ? "brief.site-behind" : key;
        }
        var (helper, missing) = HelperOf(world, entity, name);
        object[] values = missing == Good.None ? state.Values : [texts[$"good.{missing}"]];
        return new(new Saying(key, values).In(texts), Waits.Contains(name) ? Level.Low : Level.Good, helper, lacks);
    }

    /// <summary>The whole sentence, when it says more than the few words.</summary>
    public static string Rest(World world, Texts texts, int id)
    {
        var (words, whole) = (Of(world, texts, id).Words, BuildingWords.StateBesideGoods(world, texts, id));

        // The line names only one good, so "flour and water" says more.
        return words.Length > 0 && !whole.Contains(texts["and"], StringComparison.Ordinal) && whole.Split(' ').Length <= words.Split(' ').Length + 2 ? "" : whole;
    }

    private static IEnumerable<GoodSign> Signs(Texts texts, Amounts goods) =>
        GoodKinds.All.Where(good => goods[good] > 0).Select(good => new GoodSign(good, texts[$"good.{good}"], $"{goods[good]}", true));

    // Who is full looks at the store. Who waits looks at the place that makes the good. The line names only this good, because
    // the meters show all of them.
    private static (int Place, Good Good) HelperOf(World world, Entity place, string state)
    {
        if (state == "output-full")
        {
            return (Nearest(world, place, other => Storage.IsStore(world, other)), Good.None);
        }
        if (state == "no-fire")
        {
            return (Nearest(world, place, other => Storage.IsReady(world, other) && Storage.IsMade(world, other, Good.Wood)), Good.None);
        }
        if (state != "waits-for" || world.Get<Building>(place).Kind.Recipe is not { } recipe)
        {
            return (0, Good.None);
        }
        var held = world.Get<Stock>(place).Held;
        return GoodKinds.All.Where(good => held[good] < recipe.In[good])
            .Select(good => (Place: Nearest(world, place, other => Storage.IsReady(world, other) && Storage.IsMade(world, other, good)), Good: good))
            .OrderBy(item => item.Place == 0).First();
    }

    private static int Nearest(World world, Entity from, Func<Entity, bool> fits)
    {
        var here = world.Get<Building>(from).Middle;
        return world.Ours<Building>().Where(item => item.Entity != from && fits(item.Entity))
            .OrderBy(item => Math.Abs((long)item.Component.Middle.X - here.X) + Math.Abs((long)item.Component.Middle.Z - here.Z))
            .Select(item => item.Entity.Id).FirstOrDefault();
    }
}
