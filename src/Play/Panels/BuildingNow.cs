using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Panels;

/// <summary>What happens in a building now, in at most five words. When all goes well, it says nothing.</summary>
/// <param name="Words">The words, or nothing.</param>
/// <param name="Level">Low waits for something, and bad is a danger.</param>
/// <param name="Helper">The place that can help, or 0.</param>
public sealed record BuildingNow(string Words, Level Level, int Helper = 0)
{
    private static readonly BuildingNow AllGoesWell = new("", Level.Good);

    // With more names, the line is too long.
    private const int MostNames = 2;

    // All other states are no problem: the city has enough, or the season is not the right one.
    private static readonly HashSet<string> Waits =
    [
        "canal-dry", "no-workers", "dug-out", "no-trees", "nothing-wild", "sheep-no-grass", "sheep-dry", "stable-hungry", "stable-shut", "output-full", "waits-for", "no-fire", "no-arms", "store-full",
    ];

    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="id">The building.</param>
    /// <param name="isCutOff">Nobody can walk to the site.</param>
    public static BuildingNow Of(World world, Texts texts, int id, bool isCutOff = false)
    {
        var entity = new Entity(id);
        if (!world.Has<Building>(entity))
        {
            return AllGoesWell;
        }
        if (world.Has<Site>(entity))
        {
            return OfSite(world, texts, entity, isCutOff);
        }
        if (world.TryGet<Demolition>(entity, out var demolition))
        {
            return OfPeople(world, texts, entity) is { Words.Length: > 0 } people ? people
                : demolition.Next is { } next ? new(texts["brief.replace", BuildingWords.Name(world, texts, next)], Level.Good) : AllGoesWell;
        }
        if (HomeWords.IsHome(world, id) && HomeWords.People(world, id).Count > 0)
        {
            return HomeWords.FoodDays(world, id) == 0 ? new(texts["brief.no-food"], Level.Bad)
                : HomeWords.Firewood(world, texts, id).Level == Level.Bad ? new(texts["brief.no-wood"], Level.Bad)
                : HomeChange.WaitOf(world, entity) is not ChangeWait.None and var wait ? OfChange(world, texts, entity, wait)
                : SupperWords.Of(world, texts, entity) is { } supper ? new(supper, Level.Good)
                : AllGoesWell;
        }
        var state = BuildingWords.StateOf(world, texts, id);
        var name = state.Key["state.".Length..];
        var key = $"brief.{name}";
        if (!texts.Has(key))
        {
            return AllGoesWell;
        }
        var (helper, missing) = HelperOf(world, entity, name);
        object[] values = missing == Good.None ? state.Values : [texts[$"good.{missing}"]];
        return new(new Saying(key, values).In(texts), Waits.Contains(name) ? Level.Low : Level.Good, helper);
    }

    /// <summary>The whole sentence, when it says more than the few words.</summary>
    public static string Rest(World world, Texts texts, int id)
    {
        if (world.Has<Building>(new(id)) && BuildingWords.StateOf(world, texts, id).Key is "state.site" or "state.demolition" or "state.replace")
        {
            // The bar and the line say all of it.
            return "";
        }
        if (HomeWords.IsHome(world, id) && Of(world, texts, id).Words == SupperWords.Of(world, texts, new(id)) && SupperWords.Help(world, texts, new(id)) is { } help)
        {
            return help;
        }
        var (words, whole) = (Of(world, texts, id).Words, BuildingWords.StateBesideGoods(world, texts, id));

        // The line names only one good, so "flour and water" says more.
        return words.Length > 0 && !whole.Contains(texts["and"], StringComparison.Ordinal) && whole.Split(' ').Length <= words.Split(' ').Length + 2 ? "" : whole;
    }

    // What stops the work now: the goods, the people or both. A number at each good says how much of it is missing.
    private static BuildingNow OfSite(World world, Texts texts, Entity site, bool isCutOff)
    {
        if (isCutOff)
        {
            return new(texts["brief.site-no-way"], Level.Low);
        }
        if (!Construction.IsClear(world, site))
        {
            return new(texts["brief.site-trees"], Level.Good);
        }
        if (Missing(world, site).Length == 0 || Construction.CanBuild(world, site))
        {
            return OfPeople(world, texts, site);
        }

        // Its people bring what the city has. Only a good that the city lacks stops the work.
        var (lacks, comes) = (SiteWords.Lacks(world, site, SiteWords.There(world)), SiteWords.Comes(world, site));
        if (lacks[Good.Wood] > 0 && comes.Total == 0 && world.Get<Building>(site).Role == Role.Wood && LandLook.Of(world)?.Logs.TryGetValue(site.Id, out var logs) == true)
        {
            // Its people cut the first tree. No other site does that.
            return logs == 0 ? new(texts["brief.first-logs.none"], Level.Low)
                : LacksPeople(world, site) ? new(texts["brief.first-logs.add"], Level.Low) : new(texts["brief.first-logs.cut"], Level.Good);
        }
        return LacksPeople(world, site) ? new(texts[lacks.Total == 0 ? "brief.site-people" : "brief.site-both"], Level.Low)
            : comes.Total > 0 ? Named(texts, "brief.site-brings", good => comes[good] > 0, Level.Good)
            : lacks.Total > 0 ? OfLacks(world, texts, lacks)
            : Named(texts, "brief.site-brings", good => Storage.Room(world, site, good) > 0, Level.Good);
    }

    // The new house of a home needs its goods before anybody touches the old one, so the words are those of a site.
    private static BuildingNow OfChange(World world, Texts texts, Entity home, ChangeWait wait) =>
        wait != ChangeWait.Goods ? new(texts[$"brief.change.{wait}"], Level.Good)
        : HomeChange.LacksOf(world, home) is var lacks ? OfLacks(world, texts, lacks) : AllGoesWell;

    // With no workplace for a good, its name alone would be a riddle. The other goods come alone, so this is the one to say.
    private static BuildingNow OfLacks(World world, Texts texts, Amounts lacks) =>
        GoodKinds.All.Where(good => lacks[good] > 0).Select(good => SiteWords.Maker(world, good)).FirstOrDefault(maker => maker is { } type && !SiteWords.HasMaker(world, type) && texts.Has($"brief.needs.{type}")) is { } missing
            ? new(texts[$"brief.needs.{missing}"], Level.Low)
            : Named(texts, "brief.site-goods", good => lacks[good] > 0, Level.Low);

    private static BuildingNow Named(Texts texts, string key, Func<Good, bool> isNamed, Level level)
    {
        Good[] goods = [.. GoodKinds.All.Where(isNamed)];
        return new(texts[key, goods.Length > MostNames ? texts["site.goods"] : string.Join(texts["and"], goods.Select(good => texts[$"good.{good}"]))], level);
    }

    private static BuildingNow OfPeople(World world, Texts texts, Entity place) =>
        LacksPeople(world, place) ? new(texts["brief.site-people"], Level.Low) : AllGoesWell;

    private static Good[] Missing(World world, Entity site) => [.. GoodKinds.All.Where(good => Storage.Room(world, site, good) > 0)];

    // At night nobody builds, and that is no problem.
    private static bool LacksPeople(World world, Entity place) => !Clock.IsNight(world.Now) && PlaceParts.Workers(world, place).Count == 0;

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
