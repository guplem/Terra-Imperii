using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Buildings;

/// <summary>What fits in a building, what it still wants, and what others can take from it.</summary>
public static class Storage
{
    /// <summary>The most tools of each kind in a general store. All others are at the work, so more are only spare ones.</summary>
    public const int ToolsOnARack = 16;

    /// <summary>What a new place to train has: the arms of its kind that the city lacks for all such places.</summary>
    internal static Stock NewRack(World world, int city, DrillKind drill) =>
        new(Amounts.Of([.. GoodKinds.All.Where(GoodKinds.IsArm).Select(good => (good, Math.Clamp(ArmsWanted(world, city, good) - Owned(world, city, good), 0, drill.Made[good])))]));

    /// <summary>The units of an arm that the city wants for all its places to train and for its armories.</summary>
    internal static int ArmsWanted(World world, int city, Good good) => Racks.Wanted(world, city, good) + Ownership.All<Building>(world, city)
        .Sum(item => item.Component.Kind.Drill is { } drill && !world.Has<Site>(item.Entity)
            ? drill.Made[good] > 0 && ShelfRules.IsOwn(world, item.Entity, good) ? ShelfRules.Of(world, item.Entity, good).Most : drill.Made[good] : 0);

    /// <summary>Every unit of a good that the city has: in its buildings, on the ground, in hands and on carts.</summary>
    internal static int Owned(World world, int city, Good good) => Ownership.All<Stock>(world, city).Sum(item => item.Component.Held[good])
        + Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good ? item.Component.Amount : 0)
        + Ownership.All<Citizens.Hands>(world, city).Sum(item => item.Component.Holds(good))
        + Ownership.All<Transport.Carrier>(world, city).Sum(item => item.Component.Holds(good));

    /// <summary>
    /// The most units of the good that the building or the site takes. The player can set it lower than the room. In a place to
    /// train, that number only stops the work on new arms: an arm that comes back from a soldier always finds its place.
    /// </summary>
    public static int Limit(World world, Entity entity, Good good) =>
        (!GoodKinds.IsArm(good) || IsStore(world, entity)) && ShelfRules.IsOwn(world, entity, good) ? ShelfRules.Of(world, entity, good).Most : ShelfRules.UsualMost(world, entity, good);

    /// <summary>The units of the good that fit, whatever the player wants.</summary>
    public static int Capacity(World world, Entity entity, Good good)
    {
        var kind = world.Get<Building>(entity).Kind;
        if (world.Has<Site>(entity))
        {
            return kind.Cost[good];
        }
        if (world.Has<Demolition>(entity))
        {
            return 0;
        }
        if (world.TryGet<Household>(entity, out var household))
        {
            // The keeper brings one jar for the pot, and a bowl that somebody did not eat comes back.
            return good == Good.Water ? 1 : good == Good.Stew ? household.People * Needs.Full / Needs.FoodIn(good) : Pantry.Limit(household, good, world.Now);
        }
        if (kind.Role == Role.Square)
        {
            // A square has no shelves. It takes only what a deal needs.
            return world.TryGet<Gathered>(entity, out var gathered) ? gathered.Calls[good] : 0;
        }
        if (kind.ShelfLimit > 0)
        {
            // Who counts well finds more room on the shelves. The rack of a general store stays as it is.
            return kind.Keeps.Count == 0 && GoodKinds.IsTool(good) ? kind.ShelfLimitOf(good) : Gains.Of(world, entity, Gain.Shelves, kind.ShelfLimitOf(good));
        }
        if (IsOnTable(kind, good) && Shops.IsCounter(world, entity))
        {
            return kind.Counter;
        }
        if (GoodKinds.IsArm(good))
        {
            return kind.Drill?.Room[good] ?? 0;
        }
        if (kind.NeedsTool && GoodKinds.IsTool(good))
        {
            // The old tools stay until better ones are there, so each material has its own room.
            return GoodKinds.Of(good).Tool!.Use == kind.Tool ? kind.Jobs : 0;
        }
        if (kind.Gathers != Good.None && kind.Gathers == good)
        {
            return GoodKinds.Of(good).Crop is null ? kind.OutputLimit : Gains.Of(world, entity, Gain.Barn, kind.OutputLimit);
        }
        return IsOutput(kind, good) ? kind.OutputLimit : (kind.In[good] * kind.Batches) + kind.Fodder[good] + (good == Good.Wood && WorkFire.IsNeeded(kind) ? WorkFire.Logs : 0);
    }

    public static int Room(World world, Entity entity, Good good) =>
        world.TryGet<Stock>(entity, out var stock) ? Limit(world, entity, good) - stock.Held[good]
        : world.TryGet<Carrier>(entity, out var carrier) ? carrier.Room(good) : 0;

    /// <summary>What still fits in a store, also over the most of the player. A trade that the player wanted always finds this place.</summary>
    internal static int Space(World world, Entity store, Good good) => Capacity(world, store, good) - world.Get<Stock>(store).Held[good];

    /// <summary>The units of the good at any place that holds goods: a building, a pile or a cart.</summary>
    public static int Held(World world, Entity place, Good good) =>
        world.TryGet<Stock>(place, out var stock) ? stock.Held[good]
        : world.TryGet<Pile>(place, out var pile) ? (pile.Good == good ? pile.Amount : 0)
        : world.TryGet<Carrier>(place, out var carrier) ? carrier.Holds(good) : 0;

    /// <summary>
    /// The building asks for the good, because it has less than its least. A store with the numbers of the city asks for
    /// nothing: it gets what lies outside. Only a number of the player also calls goods from other stores.
    /// </summary>
    public static bool Wants(World world, Entity entity, Good good)
    {
        if (world.TryGet<Household>(entity, out var household))
        {
            return IsReady(world, entity) && Pantry.Wants(household, good, world.Get<Stock>(entity).Held[good], world.Now);
        }
        var kind = world.Get<Building>(entity).Kind;
        if (world.Has<Site>(entity))
        {
            return kind.Cost[good] > 0;
        }
        if (kind.Role == Role.Square)
        {
            return Room(world, entity, good) > 0;
        }
        if (HasNoUse(kind, good))
        {
            return false;
        }
        if (kind.Drill is not null && GoodKinds.IsArm(good) && world.Get<Stock>(entity).Held[good] >= Racks.Stay(world, entity, good))
        {
            // The others lie in the armory. Else its people and those of this place would carry them back and forth.
            return false;
        }
        var isOwn = ShelfRules.IsOwn(world, entity, good);
        if (IsOnTable(kind, good))
        {
            return IsReady(world, entity) && world.Get<Stock>(entity).Held[good] < ShelfRules.Of(world, entity, good).Least;
        }
        return kind.ShelfLimit > 0
            ? isOwn && world.Get<Stock>(entity).Held[good] < ShelfRules.OwnLeast(world, entity, good)
            : !IsOutput(kind, good) && Limit(world, entity, good) > 0
                && (!isOwn || GoodKinds.IsArm(good) || world.Get<Stock>(entity).Held[good] < ShelfRules.OwnLeast(world, entity, good))
                && (kind.Recipe?.Deed != Deed.Teach || Schools.MayTake(world, entity, good))
                && !(good == Good.Wood && WorkFire.TakesLogs(kind) && WorkFire.HomesComeFirst(world, Ownership.Of(world, entity)));
    }

    // A workplace with no shelf for the good. The plan asks this for each good of each building, so it comes before all that looks into the world.
    private static bool HasNoUse(BuildingKind kind, Good good) => kind.ShelfLimit == 0 && kind.Drill is null && good != Good.Wood && kind.In[good] == 0 && kind.Fodder[good] == 0
        && !GoodKinds.IsTool(good) && !IsOnTable(kind, good);

    /// <summary>
    /// Anybody can take the good away: a finished good of a workplace, or anything in a store or in an empty home.
    /// A school gives back what the people need.
    /// </summary>
    public static bool Offers(World world, Entity entity, Good good)
    {
        var kind = world.Get<Building>(entity).Kind;
        if (kind.Role == Role.Square && IsReady(world, entity))
        {
            // The goods of a deal that ended are free again. The others wait for one neighbor.
            return world.Get<Stock>(entity).Held[good] > Squares.Kept(world, entity, good);
        }
        return world.Has<Demolition>(entity) || (!world.Has<Site>(entity) && (kind.ShelfLimit > 0 || (IsOnTable(kind, good) && Shops.IsCounter(world, entity)) || IsOutput(kind, good) || IsEmptyHome(world, entity)
            || (kind.Drill is not null && GoodKinds.IsArm(good) && world.Get<Stock>(entity).Held[good] > Racks.Stay(world, entity, good))
            || (kind.Recipe?.Deed == Deed.Teach && Schools.IsShort(world, good, Ownership.Of(world, entity)))

            // The logs beside an oven keep a family warm when the city has no others.
            || (good == Good.Wood && WorkFire.TakesLogs(kind) && WorkFire.HomesNeedIt(world, Ownership.Of(world, entity)))));
    }

    /// <summary>The work of the building makes the good.</summary>
    public static bool IsMade(World world, Entity entity, Good good) => world.Get<Building>(entity).Kind.Makes(good);

    public static bool IsStore(World world, Entity entity) =>
        world.TryGet<Building>(entity, out var building) && building.Kind.ShelfLimit > 0 && IsReady(world, entity);

    /// <summary>The building is open: nobody builds it or takes it down.</summary>
    public static bool IsReady(World world, Entity entity) => !world.Has<Site>(entity) && !world.Has<Demolition>(entity);

    /// <summary>The goods for one batch are here, and the batch has room. A lesson also needs pupils, wool needs a sheep, a
    /// quarry needs stone in the ground, and an oven needs a fire.</summary>
    public static bool CanCraft(World world, Entity entity) =>
        HasGoods(world, entity) && !WorkFire.LacksWood(world, entity) && AskRules.Now(world, entity)!.Deed switch
        {
            Deed.Teach => Schools.CanTeach(world, entity),
            Deed.Shear => Flocks.CanShear(world, entity),
            Deed.Dig => Digging.HasLeft(world, world.Get<Building>(entity)),
            _ => true,
        };

    internal static bool HasGoods(World world, Entity entity)
    {
        var recipe = AskRules.Now(world, entity);
        return recipe != null && IsReady(world, entity) && HasRoom(world, entity, recipe) && HasMaterials(world, entity, recipe);
    }

    /// <summary>The next batch has room here. For a batch that began, nobody counts the arms of the whole city in each tick.</summary>
    internal static bool HasRoom(World world, Entity entity, Recipe recipe) =>
        (world.Has<WorkDone>(entity) ? Room(world, entity, recipe.Out) : AskRules.RoomToMake(world, entity, recipe.Out)) >= Gains.Batch(world, Ownership.Of(world, entity), recipe);

    internal static bool HasMaterials(World world, Entity entity, Recipe recipe)
    {
        var held = world.Get<Stock>(entity).Held;
        foreach (var good in GoodKinds.All)
        {
            if (held[good] < recipe.In[good])
            {
                return false;
            }
        }
        return true;
    }

    internal static void Change(World world, Entity entity, Good good, int change) =>
        world.Set(entity, new Stock(world.Get<Stock>(entity).Held.With(good, change)));

    // The arms stay where people make them, and those that lie in the open come back there.
    private static bool IsOutput(BuildingKind kind, Good good) => kind.Makes(good) && !GoodKinds.IsArm(good);

    // The tables of a market have food that is ready to eat, and what makes a home nicer.
    public static bool IsOnTable(BuildingKind kind, Good good) =>
        kind.Counter > 0 && GoodKinds.Of(good) is { Home: HomeUse.EachDay or HomeUse.Fresh } or { IsComfort: true };

    private static bool IsEmptyHome(World world, Entity entity) =>
        world.Get<Building>(entity).Kind.Home != null && !world.Has<Household>(entity);
}
