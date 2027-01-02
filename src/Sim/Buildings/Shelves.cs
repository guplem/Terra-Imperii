using Terra.Sim.Asks;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Sim.Buildings;

/// <summary>What the player fixed for the goods of one building. Without it, each good has the numbers of the city.</summary>
/// <param name="Own">One for each good with numbers of the player, and zero for all others.</param>
/// <param name="Least">Below it, somebody brings the good.</param>
/// <param name="Most">The building takes no more. A number over its room means "as much as fits".</param>
public sealed record Shelves(Amounts Own, Amounts Least, Amounts Most)
{
    public static Shelves None { get; } = new(Amounts.Empty, Amounts.Empty, Amounts.Empty);

    public bool Has(Good good) => Own[good] > 0;

    public Shelves With(Good good, int least, int most) =>
        new(Own.With(good, 1 - Own[good]), Least.With(good, least - Least[good]), Most.With(good, most - Most[good]));

    public Shelves Without(Good good) => new(Own.With(good, -Own[good]), Least.With(good, -Least[good]), Most.With(good, -Most[good]));
}

/// <summary>The two numbers of one good in one place. Every place has them: a store, a workshop, a site and a home.</summary>
/// <param name="good">The good.</param>
/// <param name="least">Below it, somebody brings the good. It is zero when nobody brings it on purpose.</param>
/// <param name="most">The place takes no more.</param>
/// <param name="room">What fits in the place.</param>
/// <param name="isOwn">The player chose the numbers.</param>
public readonly struct Shelf(Good good, int least, int most, int room, bool isOwn)
{
    public Good Good => good;

    public int Least => least;

    public int Most => most;

    public int Room => room;

    public bool IsOwn => isOwn;
}

/// <summary>
/// Reads and changes the least and the most of each place. A least calls goods, and it never holds them back: a home, a site
/// and a workshop can always take from a store. So no number of the player stops a family or a building.
/// </summary>
public static class ShelfRules
{
    /// <summary>The largest number in an order. It means "as much as fits", also when the store gets more room later.</summary>
    public const int AsMuchAsFits = 1_000;

    /// <summary>What a store takes of each fresh food, as long as the player asks for nothing else.</summary>
    public const int FreshFood = 15;

    /// <summary>With pots, a store takes at most so much of each fresh food.</summary>
    public const int FreshFoodInPots = 60;

    /// <summary>More pots in one store would keep nothing more.</summary>
    public static readonly int MostPots = (FreshFoodInPots - FreshFood) / GoodKinds.Of(Good.Pot).KeepsFresh;

    /// <summary>What the tables of a market have of each thing that a family keeps, such as pots. All others stay in the stores.</summary>
    private const int ThingsOnTable = 8;

    /// <summary>What a store takes of the clay. It is enough for five ovens, and more of it only dries there.</summary>
    public const int MostClay = 40;

    /// <summary>What a store takes of the flour. An oven uses less in a day. The grain is food already, and flour with no oven feeds nobody.</summary>
    public const int MostFlour = 16;

    /// <summary>The most of a place with the numbers of the city.</summary>
    internal static int UsualMost(World world, Entity place, Good good)
    {
        var kind = GoodKinds.Of(good);
        return Math.Min(Storage.Capacity(world, place, good), kind.IsFresh && (Storage.IsStore(world, place) || Storage.IsOnTable(world.Get<Building>(place).Kind, good)) ? Fresh(world, place)
            : kind.IsComfort && Storage.IsOnTable(world.Get<Building>(place).Kind, good) ? ThingsOnTable
            : Storage.IsStore(world, place) ? MostInAStore(world.Get<Building>(place).Kind, good)
            : AskRules.Calls(world, place, good));
    }

    /// <summary>
    /// The most of the good in a store when the player asks for nothing. For some goods it is less than the room, and all others have no limit. A
    /// special store has no better use for more flour or pots, but the yard takes as much clay as fits: the pits stop at the goal of
    /// the city, so nobody digs more for it.
    /// </summary>
    public static int MostInAStore(BuildingKind store, Good good)
    {
        var kind = GoodKinds.Of(good);
        return kind.IsFresh ? FreshFood
            : kind.KeepsFresh > 0 ? MostPots
            : good == Good.Clay && store.Keeps.Count == 0 ? MostClay
            : good == Good.Flour ? MostFlour
            : int.MaxValue;
    }

    // Each pot on the shelf keeps a little more of the food that comes only for some time.
    private static int Fresh(World world, Entity place) =>
        Math.Min(FreshFoodInPots, FreshFood + (world.TryGet<Stock>(place, out var stock) ? stock.Held[Good.Pot] * GoodKinds.Of(Good.Pot).KeepsFresh : 0));

    public static Shelf Of(World world, Entity place, Good good) =>
        Of(world, place, good, world.TryGet<Shelves>(place, out var own) ? own : null);

    /// <summary>The same as if the place had these numbers of the player. The screen asks for an order that still waits.</summary>
    public static Shelf Of(World world, Entity place, Good good, Shelves? own)
    {
        var room = Storage.Capacity(world, place, good);
        if (world.TryGet<Household>(place, out var household))
        {
            return new(good, Pantry.Least(household, good, world.Now), room, room, false);
        }
        var isOwn = own is not null && own.Has(good);
        var need = Need(world, place, good);
        var most = isOwn ? Math.Min(room, Math.Max(own!.Most[good], own.Most[good] > 0 ? Math.Max(need, Batch(world, place, good)) : need)) : UsualMost(world, place, good);
        var least = !world.Has<Site>(place) && Storage.IsMade(world, place, good) ? 0
            : isOwn ? Math.Max(own!.Least[good], need)
            : Storage.IsStore(world, place) ? Supply.Part(world, place, good)
            : Storage.IsOnTable(world.Get<Building>(place).Kind, good) ? most / 2
            : most;
        return new(good, Math.Min(least, most), most, room, isOwn);
    }

    /// <summary>
    /// The player can fix the numbers: for each good of a store, and for what a workshop needs and makes. The tools and the arms
    /// belong to the people who work there, and what lies in a home is private.
    /// </summary>
    public static bool CanChoose(World world, Entity place, Good good) =>
        good != Good.None && world.TryGet<Building>(place, out var building) && Storage.IsReady(world, place) && Storage.Capacity(world, place, good) > 0
            && (building.Kind.ShelfLimit > 0 || Storage.IsOnTable(building.Kind, good) || building.Kind.In[good] > 0 || building.Kind.Fodder[good] > 0 || Storage.IsMade(world, place, good));

    /// <summary>The player fixed the numbers of this good here.</summary>
    internal static bool IsOwn(World world, Entity place, Good good) => world.TryGet<Shelves>(place, out var own) && own.Has(good);

    /// <summary>The least that the player fixed, or zero.</summary>
    internal static int OwnLeast(World world, Entity place, Good good) => IsOwn(world, place, good) ? Of(world, place, good).Least : 0;

    // The work stops when the next batch has no room. So a small most still leaves room for one, and only zero stops the work.
    private static int Batch(World world, Entity place, Good good) =>
        good != Good.None && world.Get<Building>(place).Kind.RecipeFor(good) is { } recipe ? Knowledge.Gains.Batch(world, Ownership.Of(world, place), recipe) : 0;

    // A workshop always gets what one piece of work needs. Else a small number would stop it for ever.
    private static int Need(World world, Entity place, Good good) => world.Get<Building>(place).Kind.In[good];

    internal static Refusal Choose(World world, Entity place, Good good, (int Least, int Most)? numbers, bool isForAll)
    {
        if (!world.TryGet<Building>(place, out var building))
        {
            return Refusal.Gone;
        }
        if (!CanChoose(world, place, good))
        {
            return Refusal.WrongPlace;
        }
        var places = isForAll
            ? Ownership.All<Building>(world, Ownership.Of(world, place)).Where(item => item.Component.Role == building.Role && CanChoose(world, item.Entity, good)).Select(item => item.Entity).ToArray()
            : [place];
        foreach (var one in places)
        {
            var before = world.TryGet<Shelves>(one, out var own) ? own : Shelves.None;
            var after = numbers is { } now ? before.With(good, now.Least, now.Most) : before.Without(good);
            if (after.Own.Total > 0)
            {
                world.Set(one, after);
            }
            else if (before.Own.Total > 0)
            {
                world.Remove<Shelves>(one);
            }
            AskRules.Choose(world, one);
        }
        return Refusal.None;
    }
}
