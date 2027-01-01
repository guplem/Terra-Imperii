using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Cheats;

/// <summary>
/// What the cheats do. They are the one place where things come from nothing, because the player asked for it. All numbers
/// are whole and nothing is chance, so each computer of a shared city gets the same.
/// </summary>
public static class CheatRules
{
    public const int Wood = 200;
    public const int Stone = 200;
    public const int Coins = 1_000;

    /// <summary>The days of food of one <see cref="CheatKind.Food"/>: one season.</summary>
    public const int FoodDays = Calendar.TicksPerYear / 4 / Calendar.TicksPerDay;

    /// <summary>This game has cheats.</summary>
    public static bool IsOn(World world) => GameChoices.Of(world) is { Cheats: true };

    /// <summary>What the city used until now, or null.</summary>
    public static CheatedCity? Of(World world, int city = Ownership.FirstCity) =>
        world.All<CheatedCity>().Select(item => item.Component).FirstOrDefault(item => item.City == city);

    /// <summary>The bread of one season for each person of the city.</summary>
    public static int Bread(World world, int city = Ownership.FirstCity)
    {
        var need = 0L;
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, city))
        {
            need += Body.IsAdult(citizen, world.Now) ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5;
        }
        var loaf = Needs.FoodIn(Good.Bread);
        return (int)(((need * FoodDays) + loaf - 1) / loaf);
    }

    /// <summary>Does the cheat. A city where it changes nothing gets a refusal, and keeps its achievements.</summary>
    internal static Refusal Do(World world, CheatKind kind, string by, int city)
    {
        var refusal = kind switch
        {
            CheatKind.Wood => Give(world, city, Good.Wood, Wood),
            CheatKind.Stone => Give(world, city, Good.Stone, Stone),
            CheatKind.Food => Give(world, city, Good.Bread, Bread(world, city)),
            CheatKind.Coins => Pay(world, city),
            CheatKind.Build => Finish(world, city),
            CheatKind.Knowledge => Learn(world, city),
            _ => Vision.Of(world).IsAbsolute ? Refusal.NothingThere : Refusal.None,
        };
        if (refusal == Refusal.None)
        {
            Remember(world, city, kind == CheatKind.Map);
            world.Set(world.Create(), new CheatNews(world.Now, kind, by));
        }
        return refusal;
    }

    private static void Remember(World world, int city, bool seesAll)
    {
        foreach (var (entity, known) in world.All<CheatedCity>())
        {
            if (known.City == city)
            {
                world.Set(entity, known with { SeesAll = known.SeesAll || seesAll });
                return;
            }
        }
        world.Set(world.Create(), new CheatedCity(city, world.Now, seesAll));
    }

    // Into the stores while they have room, and the rest on the ground, so people carry it as all other goods.
    private static Refusal Give(World world, int city, Good good, int amount)
    {
        var stores = Ownership.All<Building>(world, city).Where(item => Storage.IsStore(world, item.Entity)).OrderBy(item => item.Entity.Id).ToArray();
        var left = amount;
        foreach (var (store, _) in stores)
        {
            var fit = Math.Min(left, Storage.Room(world, store, good));
            if (fit > 0)
            {
                Storage.Change(world, store, good, fit);
                left -= fit;
            }
        }
        if (left == 0)
        {
            return amount > 0 ? Refusal.None : Refusal.NothingThere;
        }
        Position? at = stores.Length > 0 ? stores[0].Component.Entrance.Center
            : Ownership.All<Citizen>(world, city).OrderBy(item => item.Entity.Id).Select(item => (Position?)world.Get<Position>(item.Entity)).FirstOrDefault();
        if (at is not { } place)
        {
            return Refusal.Gone;
        }
        Piles.Drop(world, place, good, left, city);
        return Refusal.None;
    }

    private static Refusal Pay(World world, int city)
    {
        CoinRules.Allow(world, city);
        const long coins = Coins * CoinRules.Hundred;
        CoinRules.Change(world, city, chest => chest with { Coins = chest.Coins + coins, Struck = chest.Struck + coins });
        return Refusal.None;
    }

    // As the last builder does it: the goods lie there, and the last work makes the building ready.
    private static Refusal Finish(World world, int city)
    {
        var sites = Ownership.All<Building>(world, city).Where(item => world.Has<Site>(item.Entity)).OrderBy(item => item.Entity.Id).ToArray();
        foreach (var (site, building) in sites)
        {
            foreach (var (tree, felling) in world.All<Felling>().ToArray())
            {
                if (felling.Site == site.Id)
                {
                    world.Destroy(tree);
                }
            }
            var held = world.Get<Stock>(site).Held;
            foreach (var good in GoodKinds.All)
            {
                held = held.With(good, Math.Max(0, building.Kind.Cost[good] - held[good]));
            }
            world.Set(site, new Stock(held));
            Construction.Build(world, site, LandGifts.WorkToBuild(world, building));
        }
        return sites.Length > 0 ? Refusal.None : Refusal.NothingThere;
    }

    // The piece that the player wishes, or else the first one of the book that the city can learn now.
    private static Refusal Learn(World world, int city)
    {
        if (Next(world, city) is not { } piece)
        {
            return Refusal.NothingThere;
        }
        Discovery.Learn(world, city, piece, Way.Practice, default);
        return Refusal.None;
    }

    /// <summary>The piece of knowledge that the cheat would give now, or null.</summary>
    public static Piece? Next(World world, int city = Ownership.FirstCity)
    {
        if (KnowledgeRules.Of(world, city) is not { } known)
        {
            return null;
        }
        var wished = known.Study is { } study ? Practice.Next(world, known, study) : null;
        return (wished ?? Culture.PeopleOf(world, city).Book.FirstOrDefault(row =>
            !known.Knows(row.Piece) && !Sleepers.IsHidden(world, city, row.Piece) && KnowledgeRules.CanLearn(world, known, row)))?.Piece;
    }
}
