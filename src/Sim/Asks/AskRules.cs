using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Asks;

/// <summary>
/// What the people of a place make now. A workshop with one recipe needs no choice, because its goal already says when it stops. With
/// several, the good that is farthest from its goal goes first, when its materials are there.
/// </summary>
public static class AskRules
{
    /// <summary>What people make in the place now, or null when they make nothing.</summary>
    public static Recipe? Now(World world, Entity place) => !world.TryGet<Building>(place, out var building) ? null
        : !building.Kind.HasChoice ? building.Kind.Recipe
        : world.TryGet<Making>(place, out var making) && making.Good != Good.None ? building.Kind.RecipeFor(making.Good) : null;

    /// <summary>The goods that the player can ask the people of this place to make. It is empty where there is nothing to choose.</summary>
    public static IEnumerable<Good> CanMake(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && Storage.IsReady(world, place) && building.Kind.HasChoice
            ? building.Kind.Recipes.Select(recipe => recipe.Out)
            : [];

    /// <summary>The player set a goal here for something that people make, it is not there yet, and its materials are.</summary>
    internal static bool IsAsked(World world, Entity place) => world.TryGet<Shelves>(place, out var own)
        && world.Get<Building>(place).Kind.Recipes.Any(recipe => own.Has(recipe.Out) && RoomToMake(world, place, recipe.Out) > 0
            && GoodKinds.All.All(good => Storage.Held(world, place, good) >= recipe.In[good] || HasSource(world, place, good)));

    /// <summary>The player set a goal for a material of this place, it is not there yet, and somebody can fetch it.</summary>
    internal static bool IsAskedToBring(World world, Entity place) => world.TryGet<Shelves>(place, out var own) && GoodKinds.All.Any(good =>
        own.Has(good) && Storage.Held(world, place, good) < ShelfRules.OwnLeast(world, place, good) && HasSource(world, place, good));

    /// <summary>A material for the work of now is not here, and somebody can fetch it.</summary>
    internal static bool WaitsForCarriers(World world, Entity place) => world.TryGet<Making>(place, out var making) && making.Calls.Total > 0
        && GoodKinds.All.Any(good => making.Calls[good] > 0 && Storage.Held(world, place, good) == 0 && HasSource(world, place, good));

    /// <summary>A workplace with a choice has something to make, or its materials lie somewhere or are on the way. A tool bench is open only then.</summary>
    public static bool HasWork(World world, Entity place) => (world.TryGet<Making>(place, out var making) && making.Good != Good.None) || WaitsForCarriers(world, place)
        || world.All<Errand>().Any(item => item.Component.To == place.Id && item.Component.Kind == ErrandKind.Haul);

    /// <summary>The most that a workplace with several recipes takes of a material. For everything else, there is no such limit.</summary>
    internal static int Calls(World world, Entity place, Good good) =>
        world.Get<Building>(place).Kind is { HasChoice: true } kind && kind.In[good] > 0 && !world.Has<Site>(place)
            ? world.TryGet<Making>(place, out var making) ? making.Calls[good] : 0
            : int.MaxValue;

    /// <summary>The units that people can still make here. The arms in the hands of soldiers keep their place, because they come back.</summary>
    public static int RoomToMake(World world, Entity place, Good good)
    {
        var room = Storage.Room(world, place, good);
        if (GoodKinds.IsTool(good) && ShelfRules.IsOwn(world, place, good))
        {
            // The carriers bring the tools away, so the number of the player counts all that are ready in the city.
            return Math.Min(room, ShelfRules.Of(world, place, good).Most - ToolNeeds.Free(world, Ownership.Of(world, place), good));
        }
        if (!GoodKinds.IsArm(good) || room <= 0)
        {
            return room;
        }
        var city = Ownership.Of(world, place);
        if (ShelfRules.IsOwn(world, place, good) && ShelfRules.Of(world, place, good).Most is var most)
        {
            // The goal is for this place. What the armories still want comes on top, and people carry it there.
            return most == 0 ? 0 : Math.Min(room, Math.Min(most - Storage.Held(world, place, good) + Combat.Racks.Gap(world, city, good), Storage.ArmsWanted(world, city, good) - Storage.Owned(world, city, good)));
        }
        return Math.Min(ShelfRules.Of(world, place, good).Most - Storage.Held(world, place, good), Racked(world, city, good) - Storage.Owned(world, city, good));
    }

    /// <summary>The people of the place made these units, and look what comes next.</summary>
    internal static void Made(World world, Entity place)
    {
        if (world.Get<Building>(place).Kind.HasChoice)
        {
            // Several people work at the same time, so a little of the next one is done already. The goal of the player still stops them.
            if (world.TryGet<Making>(place, out var making) && making.Good != Good.None && ShelfRules.IsOwn(world, place, making.Good) && RoomToMake(world, place, making.Good) <= 0)
            {
                world.Remove<WorkDone>(place);
            }
            Choose(world, place);
        }
    }

    /// <summary>
    /// Finds what people make now in a place with several recipes, and what the carriers bring for it. A batch that began goes
    /// on to its end.
    /// </summary>
    internal static void Choose(World world, Entity place)
    {
        if (!world.TryGet<Building>(place, out var building) || building.Kind is not { HasChoice: true } kind || !Storage.IsReady(world, place))
        {
            return;
        }
        var old = world.TryGet<Making>(place, out var making) ? making.Good : Good.None;
        var (now, calls) = (Good.None, Amounts.Empty);
        foreach (var (good, wanted) in Wanted(world, place, kind))
        {
            var recipe = kind.RecipeFor(good)!;
            var units = Math.Min(wanted, RoomToMake(world, place, good));
            if (units <= 0)
            {
                continue;
            }
            calls = calls.Plus(recipe.In.Times((units + recipe.Amount - 1) / recipe.Amount));
            now = now == Good.None && Storage.HasRoom(world, place, recipe) && Storage.HasMaterials(world, place, recipe) ? good : now;
        }
        if (old != Good.None && old != now)
        {
            if (world.Has<WorkDone>(place) && Storage.HasMaterials(world, place, kind.RecipeFor(old)!) && Storage.HasRoom(world, place, kind.RecipeFor(old)!))
            {
                now = old;
            }
            else
            {
                world.Remove<WorkDone>(place);
            }
        }
        var next = new Making(now, calls);
        if (next != making && (making is not null || now != Good.None || calls.Total > 0))
        {
            world.Set(place, next);
        }
    }

    // First what is farthest from its goal. The player sets the goal of a good, and the city the ones of all others: the tools that the
    // workers lack, the arms that the city lost, and of each other good as much as fits.
    private static IEnumerable<(Good Good, int Units)> Wanted(World world, Entity place, BuildingKind kind)
    {
        var city = Ownership.Of(world, place);
        return kind.Recipes.Select(recipe => recipe.Out).Where(good => !GoodKinds.IsTool(good) || ShelfRules.IsOwn(world, place, good)).Select(good =>
                GoodKinds.IsArm(good) ? (Good: good, Held: Storage.Owned(world, city, good), Least: Storage.ArmsWanted(world, city, good))
                : ShelfRules.IsOwn(world, place, good) ? Own(ShelfRules.Of(world, place, good))
                : (Good: good, Held: Storage.Held(world, place, good), Least: Storage.Limit(world, place, good)))
            .Concat(ToolNeeds.Of(world, city, place).Where(need => !ShelfRules.IsOwn(world, place, need.Good)))
            .Where(item => item.Held < item.Least).OrderBy(item => item.Held * 1_000L / item.Least).ThenBy(item => item.Good).Select(item => (item.Good, item.Least - item.Held));

        (Good Good, int Held, int Least) Own(Shelf shelf) => (shelf.Good, Goals.Ready(world, place, shelf), shelf.Most);
    }

    // The room for an arm in the whole city: where people make it, and in the armories.
    internal static int Racked(World world, int city, Good arm) => Makers(world, city, arm)
        .Concat(Ownership.All<Building>(world, city).Select(item => item.Entity).Where(place => Combat.Racks.Keeps(world, place, arm)))
        .Sum(place => ShelfRules.Of(world, place, arm).Most);

    // A training ground also has room for the spears of a clearing. That is no reason to make more of them.
    private static IEnumerable<Entity> Makers(World world, int city, Good arm) => Ownership.All<Building>(world, city)
        .Where(item => item.Component.Kind.Makes(arm) && Storage.IsReady(world, item.Entity)).Select(item => item.Entity);

    private static bool HasSource(World world, Entity place, Good good)
    {
        var city = Ownership.Of(world, place);
        return Ownership.All<Pile>(world, city).Any(item => item.Component.Good == good)
            || Ownership.All<Stock>(world, city).Any(item => item.Entity != place && item.Component.Held[good] > (Storage.IsStore(world, item.Entity) && Storage.IsStore(world, place) ? ShelfRules.OwnLeast(world, item.Entity, good) : 0)
                && Storage.Offers(world, item.Entity, good));
    }
}

/// <summary>Looks again now and then what the places with several recipes make, because goods come and go.</summary>
public sealed class AskSystem : ISystem
{
    private const int Interval = 10;

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (place, building) in world.All<Building>())
        {
            if (building.Kind.HasChoice)
            {
                AskRules.Choose(world, place);
            }
        }
    }
}
