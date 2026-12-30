using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>Why a site has no goods yet: the city lacks them, or somebody only has to carry them.</summary>
public static class SiteWords
{
    /// <summary>What can still go to a site: the goods that carriers may take, and the loads that are already on the way.</summary>
    public static Amounts There(World world) => world.Ours<Hands>().Aggregate(CityGoods.Free(world), (all, item) =>
        item.Component.Load == Good.None ? all : all.With(item.Component.Load, item.Component.Amount));

    /// <summary>
    /// The goods that the city itself lacks for this site. Older sites take their part first, so one stone is never a promise
    /// for two sites.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="site">The site.</param>
    /// <param name="there">See <see cref="There"/>. One look is enough for all sites.</param>
    public static Amounts Lacks(World world, Entity site, Amounts there)
    {
        var lacks = Amounts.Empty;
        foreach (var good in GoodKinds.All)
        {
            var older = world.Ours<Site>().Where(item => SiteOrder.IsBefore(world, item.Entity, site)).Sum(item => Math.Max(0, Storage.Room(world, item.Entity, good)));
            var missing = Storage.Room(world, site, good) - Math.Max(0, there[good] - older);
            if (missing > 0)
            {
                lacks = lacks.With(good, missing);
            }
        }
        return lacks;
    }

    /// <summary>The workplace that gives the material of a site, or null for a good that nobody digs or cuts.</summary>
    public static BuildingType? Maker(World world, Good good) => MakerOf(world, good)?.Type;

    // Also one that the city learned from another people.
    private static Design? MakerOf(World world, Good good) => good switch
    {
        Good.Stone => OpenDesigns.For(world, Role.Stone),
        Good.Clay => OpenDesigns.For(world, Role.Clay),
        Good.Wood => OpenDesigns.For(world, Role.Wood),
        Good.Block => OpenDesigns.For(world, Role.Blocks),
        Good.Bricks => OpenDesigns.For(world, Role.Kiln),
        _ => null,
    };

    /// <summary>What a site with these lacks waits for the longest.</summary>
    internal static Good Slowest(Amounts lacks) => lacks[Good.Block] > 0 ? Good.Block : lacks[Good.Bricks] > 0 ? Good.Bricks : Good.Stone;

    /// <summary>The city has the workplace of <see cref="Maker"/>, ready or not.</summary>
    public static bool HasMaker(World world, BuildingType maker) => world.Ours<Building>().Any(item => item.Component.Role == BuildingKinds.RoleOf(maker));

    /// <summary>
    /// What the city lacks for a site, and the workplace that gives it, because a lack with no way out would be a riddle. People also
    /// bring logs and small stones with no workplace, so the words name only a good that comes from one place.
    /// </summary>
    public static string LacksWords(World world, Texts texts, Good good, int amount)
    {
        var words = texts["site.good.lacks", texts[$"units.{good}", amount]];
        return good is not (Good.Clay or Good.Block or Good.Bricks) || MakerOf(world, good) is not { } maker ? words
            : $"{words} {(HasMaker(world, maker.Type) ? texts["site.good.from", BuildingWords.Name(texts, maker)] : texts["site.good.from-new", BuildingWords.Name(texts, maker), texts.PathTo(world, maker)])}";
    }

    /// <summary>The way in the menu to the workplace of <see cref="Maker"/>, or nothing.</summary>
    internal static string PathToMaker(World world, Texts texts, Good good) => MakerOf(world, good) is { } maker ? texts.PathTo(world, maker) : "";

    /// <summary>The city has more of this good than it leaves for this site, because older sites come first.</summary>
    public static bool IsBehind(World world, Entity site, Good good, Amounts there, Amounts lacks) =>
        lacks[good] > Storage.Room(world, site, good) - Math.Max(0, there[good]);

    /// <summary>The goods that somebody carries to this site now, and not more than fits.</summary>
    public static Amounts Comes(World world, Entity site)
    {
        var comes = Amounts.Empty;
        foreach (var (_, errand) in world.Ours<Errand>())
        {
            if (errand.Kind == ErrandKind.Haul && errand.To == site.Id && errand.Good != Good.None)
            {
                comes = comes.With(errand.Good, Math.Clamp(Storage.Room(world, site, errand.Good) - comes[errand.Good], 0, errand.Amount));
            }
        }
        return comes;
    }

    /// <summary>
    /// The end of the key and the goods, for a site that nobody can build yet: <c>site-waits</c> for a real lack,
    /// <c>site-comes</c> when somebody carries all of them, <c>site-part</c> for the goods that somebody carries while
    /// the others lie ready, and <c>site-soon</c> when all lie ready.
    /// </summary>
    public static (string Key, string Goods) Waits(World world, Texts texts, Entity site)
    {
        var lacks = Lacks(world, site, There(world));
        if (lacks.Total > 0)
        {
            return ("site-waits", BuildingWords.Price(texts, lacks));
        }
        var comes = Comes(world, site);
        var isAll = GoodKinds.All.All(good => comes[good] == Storage.Room(world, site, good));
        return comes.Total == 0 ? ("site-soon", BuildingWords.StillNeeds(world, texts, site))
            : (isAll ? "site-comes" : "site-part", BuildingWords.Price(texts, comes));
    }
}
