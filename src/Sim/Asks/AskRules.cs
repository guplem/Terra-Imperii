using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Asks;

/// <summary>
/// The player asks a place to make or to bring goods. A workshop with one recipe needs no list, because its shelf already
/// says when it stops. With several, the first line that has its materials goes on. With no line, the city makes what it
/// lacks most, so nobody has to write one.
/// </summary>
public static class AskRules
{
    /// <summary>More lines would not fit in the panel.</summary>
    public const int MostLines = 6;

    /// <summary>The largest number of one line.</summary>
    public const int MostUnits = 1_000;

    /// <summary>What the player asked this place for, the first line first.</summary>
    public static IReadOnlyList<AskLine> Of(World world, Entity place) => world.TryGet<AskList>(place, out var list) ? list.Lines.Items : [];

    /// <summary>What people make in the place now, or null when they make nothing.</summary>
    public static Recipe? Now(World world, Entity place) => !world.TryGet<Building>(place, out var building) ? null
        : !building.Kind.HasChoice ? building.Kind.Recipe
        : world.TryGet<Making>(place, out var making) && making.Good != Good.None ? building.Kind.RecipeFor(making.Good) : null;

    /// <summary>The goods that the player can ask the people of this place to make. It is empty where there is nothing to choose.</summary>
    public static IEnumerable<Good> CanMake(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && Storage.IsReady(world, place) && building.Kind.HasChoice
            ? building.Kind.Recipes.Select(recipe => recipe.Out)
            : [];

    /// <summary>The player can ask the carriers to bring the good here: to a store and to a workplace. A home cares for itself, and the people of a site bring its goods.</summary>
    public static bool CanBring(World world, Entity place, Good good) =>
        good != Good.None && (GoodKinds.Of(good).Stored || Combat.Racks.Keeps(world, place, good)) && world.TryGet<Building>(place, out var building) && world.Has<Stock>(place)
            && !world.Has<Site>(place) && building.Kind.Home is null && building.Role != Role.Square && Storage.Capacity(world, place, good) > 0 && !building.Kind.Makes(good);

    /// <summary>The player asked the workers here for something that is not ready, and the city has its materials.</summary>
    internal static bool IsAsked(World world, Entity place) => Of(world, place).Any(line => !line.IsBring && RoomToMake(world, place, line.Good) > 0
        && world.Get<Building>(place).Kind.RecipeFor(line.Good) is { } recipe
        && GoodKinds.All.All(good => Storage.Held(world, place, good) >= recipe.In[good] || HasSource(world, place, good)));

    /// <summary>The player asked for goods here, and somebody can fetch them.</summary>
    internal static bool IsAskedToBring(World world, Entity place) =>
        Of(world, place).Any(line => line.IsBring && LeftToBring(world, place, line.Good) > 0 && Storage.Room(world, place, line.Good) > 0 && HasSource(world, place, line.Good));

    /// <summary>A material for the work of now is not here, and somebody can fetch it.</summary>
    internal static bool WaitsForCarriers(World world, Entity place) => world.TryGet<Making>(place, out var making) && making.Calls.Total > 0
        && GoodKinds.All.Any(good => making.Calls[good] > 0 && Storage.Held(world, place, good) == 0 && HasSource(world, place, good));

    /// <summary>A workplace with a choice has something to make, or its materials lie somewhere or are on the way. A tool bench is open only then.</summary>
    public static bool HasWork(World world, Entity place) => (world.TryGet<Making>(place, out var making) && making.Good != Good.None) || WaitsForCarriers(world, place)
        || world.All<Errand>().Any(item => item.Component.To == place.Id && item.Component.Kind == ErrandKind.Haul);

    /// <summary>The units that the carriers still bring because the player asked for them.</summary>
    internal static int LeftToBring(World world, Entity place, Good good)
    {
        if (world.TryGet<AskList>(place, out var list))
        {
            foreach (var line in list.Lines.Items)
            {
                if (line.IsBring && line.Good == good)
                {
                    return line.Left;
                }
            }
        }
        return 0;
    }

    /// <summary>The most that a workplace with several recipes takes of a material. For everything else, there is no such limit.</summary>
    internal static int Calls(World world, Entity place, Good good) =>
        world.Get<Building>(place).Kind is { HasChoice: true } kind && kind.In[good] > 0 && !world.Has<Site>(place)
            ? Math.Max(world.TryGet<Making>(place, out var making) ? making.Calls[good] : 0, LeftToBring(world, place, good) is > 0 and var left ? Storage.Held(world, place, good) + left : 0)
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
        return Math.Min(ShelfRules.Of(world, place, good).Most - Storage.Held(world, place, good), Racked(world, city, good) - Storage.Owned(world, city, good));
    }

    /// <summary>What the line waits for now.</summary>
    public static AskWait WaitOf(World world, Entity place, AskLine line)
    {
        if (line.IsBring)
        {
            return Storage.Room(world, place, line.Good) <= 0 ? AskWait.Full
                : world.All<Errand>().Any(item => item.Component.To == place.Id && item.Component.Good == line.Good) || HasSource(world, place, line.Good) ? AskWait.None : AskWait.Nowhere;
        }
        if (world.Get<Building>(place).Kind.RecipeFor(line.Good) is not { } recipe)
        {
            return AskWait.None;
        }
        return !Storage.HasRoom(world, place, recipe) ? AskWait.Full
            : !Storage.HasMaterials(world, place, recipe) ? AskWait.Materials
            : world.TryGet<Making>(place, out var making) && making.Good != line.Good ? AskWait.Turn : AskWait.None;
    }

    internal static Refusal Ask(World world, Entity place, AskLine line)
    {
        if (!world.Has<Building>(place))
        {
            return Refusal.Gone;
        }
        if (line.IsBring ? !CanBring(world, place, line.Good) : !CanMake(world, place).Contains(line.Good))
        {
            return Refusal.WrongPlace;
        }
        var before = Of(world, place);
        var old = before.FirstOrDefault(other => other.Good == line.Good && other.IsBring == line.IsBring);
        if (old is null && before.Count >= MostLines)
        {
            return Refusal.ListFull;
        }
        if (line.Form == AskForm.Keep)
        {
            ShelfRules.Choose(world, place, line.Good, (0, Math.Min(line.Amount, Storage.Capacity(world, place, line.Good))), false);
        }
        else if (old?.Form == AskForm.Keep)
        {
            ShelfRules.Choose(world, place, line.Good, null, false);
        }
        Write(world, place, new AskLines(before).With(line with { Amount = line.Ends ? line.Amount : 0 }));
        return Refusal.None;
    }

    internal static Refusal Stop(World world, Entity place, Good good, bool isBring)
    {
        if (Of(world, place).FirstOrDefault(line => line.Good == good && line.IsBring == isBring) is not { } gone)
        {
            return Refusal.Gone;
        }
        if (gone.Form == AskForm.Keep)
        {
            ShelfRules.Choose(world, place, good, null, false);
        }
        Write(world, place, new AskLines(Of(world, place)).Without(good, isBring));
        return Refusal.None;
    }

    /// <summary>The city sets the number of the good again, so a line that keeps a number has none any more.</summary>
    internal static void Free(World world, Entity place, Good good)
    {
        if (Of(world, place).Any(line => line.Good == good && line.Form == AskForm.Keep))
        {
            Write(world, place, new AskLines(Of(world, place)).Without(good, false));
        }
    }

    /// <summary>The people of the place made these units, and look what comes next.</summary>
    internal static void Made(World world, Entity place, Good good, int amount)
    {
        if (world.Get<Building>(place).Kind.HasChoice)
        {
            Count(world, place, good, false, amount);
            Choose(world, place);
        }
    }

    /// <summary>Somebody put these units there. A worker who brings back the tool of the place brings nothing new.</summary>
    internal static void Arrived(World world, Entity person, Entity place, Good good, int amount)
    {
        if (world.Has<AskList>(place) && !(GoodKinds.IsTool(good) && world.Get<Hands>(person).ToolHome == place.Id))
        {
            Count(world, place, good, true, amount);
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

    // The lines of the player. With none, the tools that the workers lack, the arms that the city lost, and of all other goods as much as fits: first what is lowest.
    private static IEnumerable<(Good Good, int Units)> Wanted(World world, Entity place, BuildingKind kind)
    {
        var lines = Of(world, place).Where(line => !line.IsBring).ToArray();
        if (lines.Length > 0)
        {
            return lines.Select(line => (line.Good, line.Left));
        }
        var city = Ownership.Of(world, place);
        return kind.Recipes.Select(recipe => recipe.Out).Where(good => !GoodKinds.IsTool(good)).Select(good => GoodKinds.IsArm(good)
                ? (Good: good, Held: Storage.Owned(world, city, good), Least: Storage.ArmsWanted(world, city, good))
                : (Good: good, Held: Storage.Held(world, place, good), Least: Storage.Limit(world, place, good)))
            .Concat(ToolNeeds.Of(world, city, kind))
            .Where(item => item.Held < item.Least).OrderBy(item => item.Held * 1_000 / item.Least).ThenBy(item => item.Good).Select(item => (item.Good, item.Least - item.Held));
    }

    // The room for an arm in the whole city: where people make it, and in the armories.
    private static int Racked(World world, int city, Good arm) => Makers(world, city, arm)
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

    private static void Count(World world, Entity place, Good good, bool isBring, int amount)
    {
        var lines = Of(world, place);
        if (lines.Any(line => line.Good == good && line.IsBring == isBring && line.Ends))
        {
            Write(world, place, new(lines.Select(line => line.Good == good && line.IsBring == isBring && line.Ends ? line with { Done = line.Done + amount } : line).Where(line => line.Left > 0)));
        }
    }

    // The list goes away with its last line.
    internal static void Write(World world, Entity place, AskLines lines)
    {
        if (lines.Items.Count > 0)
        {
            world.Set(place, new AskList(lines));
        }
        else
        {
            world.Remove<AskList>(place);
        }
        Choose(world, place);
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
        foreach (var (place, list) in world.All<AskList>())
        {
            // The player can still keep a building that people demolish.
            if (world.Has<Demolition>(place))
            {
                continue;
            }

            // A site that is ready takes no more of these goods.
            var lines = list.Lines.Items;
            AskLine[] open = [.. lines.Where(line => line.IsBring ? AskRules.CanBring(world, place, line.Good) : Storage.IsReady(world, place))];
            if (open.Length < lines.Count)
            {
                AskRules.Write(world, place, new(open));
            }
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
