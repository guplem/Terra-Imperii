using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>
/// The fire of a workplace, such as an oven or a kiln: see <see cref="BuildingKind.LogTicks"/>. It is a <see cref="Hearth"/> as at
/// home. A log burns by the clock, and the work takes the next one only when the fire is out. The homes come first: while
/// they lack wood for the winter, nobody brings logs to a workplace, and in the winter itself its logs are for the homes.
/// </summary>
public static class WorkFire
{
    /// <summary>The logs that lie beside one fire.</summary>
    public const int Logs = 3;

    /// <summary>What one fire burns in a day of work, more or less.</summary>
    public const int LogsPerDay = 2;

    public static bool IsNeeded(BuildingKind kind) => kind.LogTicks > 0;

    /// <summary>It burns logs, in a fire or as its material, such as a mound of charcoal. So the homes come before it.</summary>
    public static bool TakesLogs(BuildingKind kind) => IsNeeded(kind) || (kind.Recipe is { Out: not Good.None } recipe && recipe.In[Good.Wood] > 0);

    /// <summary>The next work cannot begin, because there is no fire and no log for it.</summary>
    public static bool LacksWood(World world, Entity place) =>
        TakesLogs(world.Get<Building>(place).Kind) && !Hearth.IsLit(world, place)
        && (world.Get<Stock>(place).Held[Good.Wood] < Math.Max(1, world.Get<Building>(place).Kind.In[Good.Wood]) || HomesNeedIt(world, Ownership.Of(world, place)));

    /// <summary>In winter, some home has too few logs and no store has them, so no work burns a log.</summary>
    public static bool HomesNeedIt(World world, int city) => Clock.IsWinter(world.Now) && Pantry.LacksFuel(world, city);

    /// <summary>
    /// The homes fill their stacks for the winter, and the city has too little wood for all of them. The logs that lie at a
    /// fire still burn then, or the city would have no bread for half of the year.
    /// </summary>
    public static bool HomesComeFirst(World world, int city) => Clock.SeasonOf(world.Now) >= Season.Autumn && Pantry.LacksFuel(world, city);

    /// <summary>The fire is out, and it gets no log before the homes have theirs. So nobody can work there now.</summary>
    public static bool WaitsForHomes(World world, Entity place) => LacksWood(world, place) && HomesComeFirst(world, Ownership.Of(world, place));

    /// <summary>Puts the next log on a fire that is out. Only the work itself calls it, after its check. A tree has no fire.</summary>
    internal static void Feed(World world, Entity place)
    {
        if (world.TryGet<Building>(place, out var building) && building.Kind is var kind && IsNeeded(kind) && !Hearth.IsLit(world, place))
        {
            Storage.Change(world, place, Good.Wood, -1);
            GoodsLog.Use(world, Ownership.Of(world, place), Good.Wood, 1);
            world.Set(place, new Hearth(world.Now + kind.LogTicks));
        }
    }

    /// <summary>The logs that lie beside these fires.</summary>
    internal static int Beside(World world, int city)
    {
        var (all, sum) = (world.All<Building>(), 0);
        for (var i = 0; i < all.Count; i++)
        {
            if (TakesLogs(all[i].Component.Kind) && !world.Has<Site>(all[i].Entity) && Ownership.Of(world, all[i].Entity) == city)
            {
                sum += world.Get<Stock>(all[i].Entity).Held[Good.Wood];
            }
        }
        return sum;
    }

    /// <summary>The wood that the city wants to have for these fires.</summary>
    internal static int Wood(World world, int city)
    {
        // The board asks this often, so there is no new memory here.
        var (all, sum) = (world.All<Building>(), 0);
        for (var i = 0; i < all.Count; i++)
        {
            if (TakesLogs(all[i].Component.Kind) && Ownership.Of(world, all[i].Entity) == city)
            {
                sum += LogsPerDay;
            }
        }
        return sum;
    }
}
