using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>What a city has of a thing, against what it needs.</summary>
public enum SupplyLevel : byte
{
    Low,
    Fine,

    /// <summary>More would only lie around.</summary>
    Plenty,
}

/// <summary>
/// What the city has enough of, and what it lacks. The work follows it: people go first to what is short, and nobody
/// cuts a tree for a log that nobody needs.
/// </summary>
public static class Supply
{
    /// <summary>The logs that stay for the next buildings.</summary>
    private const int SpareLogs = 40;

    /// <summary>The stones for the next buildings. Each home adds one more, because a larger city builds more.</summary>
    private const int SpareStones = 40;

    /// <summary>The blocks for the next temple, while the city plans one. See <see cref="PlansBlocks"/>.</summary>
    private const int SpareBlocks = 24;

    // For the next three bars, and the smith makes the next tools from two. When each worker has an iron tool, no bar goes away, so all
    // people of the iron stop and do other work. What lies here then is work for nothing, so it is little.
    private const int SpareOre = 6;
    private const int SpareCharcoal = 6;
    private const int SpareMetal = 2;

    /// <summary>Below one part of so many of its goal, a city has too little wood in any season.</summary>
    private const int LowShare = 3;

    /// <summary>In hundredths of a day. A little more than the notice, so that the farmers come before the hunger.</summary>
    internal const int LittleFood = 300;
    private const int MuchFood = 800;

    /// <summary>How the city stands with what these workplaces make. All others, such as a school or a weaver, are always fine: they get their first person early.</summary>
    public static SupplyLevel Of(World world, int city, BuildingType type) => BuildingKinds.RoleOf(type) switch
    {
        Role.Wood => OfWood(world, city),
        Role.Stone => OfDug(world, city, Good.Stone),
        Role.Clay => OfDug(world, city, Good.Clay),
        Role.Kiln => OfDug(world, city, Good.Bricks),
        Role.Blocks => OfDug(world, city, Good.Block),
        Role.Ore => OfDug(world, city, Good.Ore),
        Role.Charcoal => OfDug(world, city, Good.Charcoal),
        Role.Smelter => OfDug(world, city, Good.Metal),
        Role.Potter => OfPots(world, city),
        Role.Gather => WildNeeds.Level(world, city),
        Role.Hunt => HuntPlan.Level(world, city),
        var role when role == Role.Water || MakesFood(world, city, type) => OfFood(world, city),
        _ => SupplyLevel.Fine,
    };

    /// <summary>People die without wood and food. Stone can wait, and everything else is never short.</summary>
    public static Urgency UrgencyOf(Role role) => role switch
    {
        Role.Wood => Urgency.Wood,
        Role.Stone or Role.Clay or Role.Blocks or Role.Kiln or Role.Ore or Role.Charcoal or Role.Smelter or Role.Gather or Role.Hunt or Role.Store => Urgency.None,
        _ => Urgency.Food,
    };

    /// <summary>It is a step between the field and the meal of these people.</summary>
    public static bool MakesFood(World world, int city, BuildingType type) => Culture.PeopleOf(world, city).MakesFood(type);

    /// <summary>The city can use more work in this workplace. A field that grows needs nobody.</summary>
    public static bool IsNeeded(World world, Entity workplace)
    {
        var type = world.Get<Building>(workplace).Type;
        return Of(world, Ownership.Of(world, workplace), type) != SupplyLevel.Plenty && (BuildingKinds.RoleOf(type) != Role.Farm || HasFieldWork(world, workplace))
            && Digging.HasLeft(world, world.Get<Building>(workplace));
    }

    /// <summary>Nobody makes more of it when the city has plenty. The fields and the kitchens go on, because the food of the next year begins now.</summary>
    internal static bool StopsAtPlenty(BuildingType type) => GoodOf(type) is not null || BuildingKinds.RoleOf(type) == Role.Potter;

    /// <summary>Ripe grain waits, or an empty plot in the warm half of the year. While the grain grows, the farmers do other work.</summary>
    public static bool HasFieldWork(World world, Entity farm) => world.TryGet<Field>(farm, out var field)
        && Enumerable.Range(0, field.Cells.Count).Select(i => world.TryGet<Plot>(field.Plot(i), out var plot) ? plot.Stage(world) : PlotStage.Bare)
            .Any(stage => stage == PlotStage.Ripe || (stage == PlotStage.Bare && !Clock.IsWinter(world.Now)));

    /// <summary>
    /// The choice that counts now. Hunger and cold go before each choice: nobody wants a hungry city, only fewer hands there
    /// in a good time.
    /// </summary>
    public static Importance ImportanceNow(World world, int city, BuildingType type) =>
        Importances.Of(world, city, type) is var importance && importance == Importance.Low
        && (BuildingKinds.RoleOf(type) == Role.Wood ? Pantry.MissingFuel(world, city) > 0 : IsForFood(world, city, type) && IsHungry(world, city))
            ? Importance.Normal
            : importance;

    /// <summary>
    /// A higher importance brings people to this work now. What is short has its people first already, nobody makes more of what
    /// the city has plenty of, and in a hunger only the food counts.
    /// </summary>
    public static bool CanMatter(World world, int city, BuildingType type) =>
        Of(world, city, type) == SupplyLevel.Fine && (!IsHungry(world, city) || IsForFood(world, city, type));

    /// <summary>The food ends soon, so it goes before each choice of the player.</summary>
    internal static bool IsHungry(World world, int city) => OfFood(world, city) == SupplyLevel.Low;

    /// <summary>The same when so much food goes away.</summary>
    internal static bool IsHungryWithout(World world, int city, int food) =>
        Pantry.FoodDays(world, 0, city) - (food * 100L / Math.Max(1, Ownership.All<Needs>(world, city).Count * Needs.FoodPerDay)) < LittleFood;

    /// <summary>The work gives food or water: a step between the field and the meal, or what people gather and hunt.</summary>
    public static bool IsForFood(World world, int city, BuildingType type) => BuildingKinds.RoleOf(type) is Role.Gather or Role.Hunt or Role.Water || MakesFood(world, city, type);

    /// <summary>What a city wants to have of a good for its buildings when each site has its goods, before the player fixes a number.</summary>
    public static int Usual(World world, int city, Good good) => ForFires(world, city, good) + SpareOf(world, city, good);

    // For all others, it is twice what the largest building of the open stages takes, and what the animals eat. So a village keeps
    // no goods for a city, and nobody waits for bricks before there is a kiln.
    private static int SpareOf(World world, int city, Good good) => good switch
    {
        Good.Wood => SpareLogs,
        Good.Stone => SpareStones,
        Good.Block => PlansBlocks(world, city) ? SpareBlocks : 0,
        Good.Bricks when !HasAny(world, city, Role.Kiln) => 0,
        Good.Ore => HasAny(world, city, Role.Ore) ? SpareOre : 0,
        Good.Charcoal => HasAny(world, city, Role.Charcoal) ? SpareCharcoal : 0,
        Good.Metal => HasAny(world, city, Role.Smelter) ? SpareMetal : 0,
        _ => (2 * Culture.PeopleOf(world, city).MostCost(good, StageRules.Last(world, city))) + Fodder(world, city, good),
    };

    /// <summary>
    /// The city still needs its first building of blocks, or its mayor saves for the next one. A mayor places only what lies in the
    /// stores, and the player places a site first. Without a plan, only a site asks for blocks, and the people of the large quarry do other work.
    /// </summary>
    public static bool PlansBlocks(World world, int city) =>
        (Culture.Home(world, city) is { } home && world.Has<Cities.Planning.CityPlan>(home)) || !Ownership.All<Building>(world, city).Any(item => item.Component.Kind.Cost[Good.Block] > 0);

    // All fires together: the homes for a winter, and the ovens and kilns for a day. The homes come first: see WorkFire.
    private static int ForFires(World world, int city, Good good) => ForHomes(world, city, good) + (good == Good.Wood ? WorkFire.Wood(world, city) : 0);

    // The wood of one winter. It is not a wish of the player, because people die without it.
    private static int ForHomes(World world, int city, Good good) =>
        Ownership.All<Household>(world, city).Count * (good == Good.Wood ? Pantry.LogsPerWinter : good == Good.Stone ? 1 : 0);

    /// <summary>There is more wood than two winters need, so a log can become a tool. A field without a tool is slow, but a cold home kills.</summary>
    internal static bool HasLogForATool(World world, int city) => Spare(world, city, Good.Wood) > 2 * ForHomes(world, city, Good.Wood);

    /// <summary>
    /// What the city works for: the sum of the least numbers of its stores. The stores with numbers of the city share what the
    /// player did not ask for in another store. When the player fixed all stores, only these numbers count, on top of the wood of the homes.
    /// </summary>
    public static int Goal(World world, int city, Good good)
    {
        var (own, stores, free) = Asked(world, city, good);

        // What lies in the homes is for the fire, and no store gets it. So the wood of the homes comes on top.
        var fixedByPlayer = own + (good == Good.Wood ? ForFires(world, city, good) : 0);
        return stores > 0 && free == 0 ? fixedByPlayer : own == 0 ? Usual(world, city, good) : Math.Max(fixedByPlayer, Usual(world, city, good));
    }

    /// <summary>The player fixed how much of it all the stores keep.</summary>
    public static bool IsOwn(World world, int city, Good good) => Asked(world, city, good) is { Stores: > 0, Free: 0 };

    /// <summary>The player wants less wood in all stores than the homes burn in a winter, so the city works for the homes only.</summary>
    public static bool IsOnlyForHomes(World world, int city) =>
        Asked(world, city, Good.Wood) is { Stores: > 0, Free: 0 } asked && asked.Own < ForHomes(world, city, Good.Wood);

    /// <summary>The part of the goal that a store with the numbers of the city keeps. It is zero for goods with no goal, such as bread.</summary>
    public static int Part(World world, Entity store, Good good)
    {
        if (!HasGoal(good) || !Storage.IsStore(world, store) || !world.Get<Building>(store).Kind.Stores(good))
        {
            return 0;
        }
        // For a store of the player, it is what the city would choose.
        var isOwn = ShelfRules.IsOwn(world, store, good);
        var city = Ownership.Of(world, store);
        var (least, one) = isOwn ? (ShelfRules.OwnLeast(world, store, good), 1) : (0, 0);
        return Math.Min(Storage.Capacity(world, store, good), PartOf(world, city, store, good, least, one));
    }

    // A store with no home near it keeps the equal part. The others share the rest by their homes, because who lives there takes from it.
    private static int PartOf(World world, int city, Entity store, Good good, int lessOwn, int moreFree)
    {
        var (own, stores, free) = Asked(world, city, good);
        if (stores < 2 || !world.TryGet<StoreNeed>(store, out var its) || its.Homes == 0)
        {
            return Share(world, city, good, lessOwn, moreFree);
        }
        var (homes, housed) = (0L, 0L);
        foreach (var (other, need) in world.All<StoreNeed>())
        {
            if (need.Homes > 0 && Ownership.Of(world, other) == city && world.Get<Building>(other).Kind.Stores(good) && (other == store || !ShelfRules.IsOwn(world, other, good)))
            {
                (homes, housed) = (homes + need.Homes, housed + 1);
            }
        }
        var (part, all) = (Math.Max(0L, Usual(world, city, good) - own + lessOwn) * housed * its.Homes, homes * (free + moreFree));
        return (int)((part + all - 1) / all);
    }

    /// <summary>The same for all stores with the numbers of the city, before anybody looks at their room.</summary>
    internal static int Share(World world, int city, Good good, int lessOwn = 0, int moreFree = 0)
    {
        if (!HasGoal(good))
        {
            return 0;
        }
        var (own, _, free) = Asked(world, city, good);
        (own, free) = (own - lessOwn, free + moreFree);
        return free == 0 ? 0 : (Math.Max(0, Usual(world, city, good) - own) + free - 1) / free;
    }

    internal static bool HasGoal(Good good) => good is Good.Wood or Good.Stone or Good.Straw or Good.Clay or Good.Block or Good.Bricks or Good.Ore or Good.Charcoal or Good.Metal;

    // What the player asked for in all stores, the number of the stores, and those with the numbers of the city.
    private static (int Own, int Stores, int Free) Asked(World world, int city, Good good)
    {
        var (own, stores, free) = (0, 0, 0);
        foreach (var (store, building) in Ownership.All<Building>(world, city))
        {
            if (!building.Kind.Stores(good) || !Storage.IsStore(world, store))
            {
                continue;
            }
            stores++;
            if (!ShelfRules.IsOwn(world, store, good))
            {
                free++;
            }
            else
            {
                own += ShelfRules.OwnLeast(world, store, good);
            }
        }
        return (own, stores, free);
    }

    /// <summary>The material of the builders that this workplace gives until the city has enough of it, or null for all others.</summary>
    public static Good? GoodOf(BuildingType type) => BuildingKinds.RoleOf(type) switch
    {
        Role.Wood => Good.Wood,
        Role.Stone => Good.Stone,
        Role.Clay => Good.Clay,
        Role.Kiln => Good.Bricks,
        Role.Blocks => Good.Block,
        Role.Ore => Good.Ore,
        Role.Charcoal => Good.Charcoal,
        Role.Smelter => Good.Metal,
        _ => null,
    };

    /// <summary>The units that stay when each site has what it needs. It is below zero when a site has to wait.</summary>
    public static int Spare(World world, int city, Good good) =>
        Pantry.Count(world, city, good) - Ownership.All<Site>(world, city).Sum(item => Storage.Room(world, item.Entity, good));

    private static SupplyLevel OfWood(World world, int city)
    {
        var (spare, goal, coming) = (Spare(world, city, Good.Wood), Goal(world, city, Good.Wood), Coming(world, city));
        var (season, missing) = (Clock.SeasonOf(world.Now), Pantry.MissingFuel(world, city));
        // The homes come before all: a full shelf or a wish for less work must not leave them cold.
        return season >= Season.Autumn && missing > coming ? SupplyLevel.Low
            : spare + coming >= goal || (spare > 0 && HasWinterLogs(world, city, spare, coming) && HasNoRoom(world, city, Good.Wood, coming)) ? SupplyLevel.Plenty
            : spare < goal / LowShare ? SupplyLevel.Low
            : SupplyLevel.Fine;
    }

    // The homes and the sites have their logs, so no more of them must lie outside. In spring there is still much time.
    private static bool HasWinterLogs(World world, int city, int spare, int coming) =>
        Clock.SeasonOf(world.Now) == Season.Spring || Pantry.MissingFuel(world, city) + Pantry.Wood(world, city) <= spare + coming;

    // The trees that somebody already goes to cut, and the ones that fall now. Without them, each of ten cutters brings
    // four logs too many.
    private static int Coming(World world, int city) => Ownership.All<Errand>(world, city)
        .Sum(item => item.Component.Kind == ErrandKind.Chop && world.TryGet<Tree>(new(item.Component.To), out var tree) ? Timber.Logs(tree) : 0)
        + world.All<Falling>().Sum(item => item.Component.City == city ? Fells.Logs(world.Get<Stump>(item.Entity)) : 0);

    private static SupplyLevel OfDug(World world, int city, Good good)
    {
        var spare = Spare(world, city, good);
        return spare < 0 ? SupplyLevel.Low : spare >= Goal(world, city, good) ? SupplyLevel.Plenty : SupplyLevel.Fine;
    }

    // When each home, each store and each table has its own, the potter stops until a pot at home breaks.
    private static SupplyLevel OfPots(World world, int city)
    {
        var wanted = Ownership.All<Household>(world, city).Count;
        foreach (var (store, _) in Ownership.All<Building>(world, city))
        {
            wanted += Storage.IsStore(world, store) || Shops.IsCounter(world, store) ? Storage.Limit(world, store, Good.Pot) : 0;
        }
        return Pantry.Count(world, city, Good.Pot) >= wanted ? SupplyLevel.Plenty : SupplyLevel.Fine;
    }

    private static SupplyLevel OfFood(World world, int city)
    {
        var days = Pantry.FoodDays(world, 0, city);
        return days < LittleFood ? SupplyLevel.Low
            : days < MuchFood || AsksForFood(world, city) ? SupplyLevel.Fine
            : SupplyLevel.Plenty;
    }

    // The player wants more food in a store than the city has. Then each step from the field to the meal goes on.
    private static bool AsksForFood(World world, int city)
    {
        if (Ownership.All<Shelves>(world, city).Count == 0)
        {
            return false;
        }
        var people = Culture.PeopleOf(world, city);
        foreach (var role in people.FoodChain)
        {
            var kind = people.Of(people.First(role));
            foreach (var (store, shelves) in Ownership.All<Shelves>(world, city))
            {
                if (Storage.IsStore(world, store) && GoodKinds.All.Any(good => shelves.Has(good) && kind.Makes(good) && Storage.Wants(world, store, good)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Whatever comes now stays in the open field. A city without a store for it has no shelf that could be full.
    private static bool HasNoRoom(World world, int city, Good good, int coming)
    {
        var (hasStore, room) = (false, 0);
        foreach (var (store, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Stores(good) && Storage.IsStore(world, store))
            {
                (hasStore, room) = (true, room + Math.Max(0, Storage.Room(world, store, good)));
            }
        }
        return hasStore && coming + Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good ? item.Component.Amount : 0) >= room;
    }

    private static bool HasAny(World world, int city, Role role)
    {
        // As below, with no new memory.
        var all = world.All<Building>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Role == role && Ownership.Of(world, all[i].Entity) == city)
            {
                return true;
            }
        }
        return false;
    }

    private static int Fodder(World world, int city, Good good)
    {
        // The board asks this often, so there is no new memory here.
        var (all, sum) = (world.All<Building>(), 0);
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Role == Role.Stable && Ownership.Of(world, all[i].Entity) == city)
            {
                sum += all[i].Component.Kind.Fodder[good];
            }
        }
        return sum;
    }
}
