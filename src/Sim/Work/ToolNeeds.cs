using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;

namespace Terra.Sim.Work;

/// <summary>The tools of one workplace.</summary>
/// <param name="Workers">The people who work there. Each of them can use one tool.</param>
/// <param name="Has">The tools on the rack in the hands of the workers, and those that somebody makes for the place.</param>
public readonly record struct ToolRack(int Workers, int Has)
{
    public int Lacks => Math.Max(0, Workers - Has);
}

/// <summary>Which tools the workers of a city lack.</summary>
public static class ToolNeeds
{
    /// <summary>With fewer cells of a canal, the way to the spade is longer than the work.</summary>
    internal const int CellsForASpade = 3;

    /// <summary>With fewer cells, the work to make a spade is longer than what it saves.</summary>
    internal const int CellsForANewSpade = 12;

    /// <summary>The tools of a workplace that are at least as fast as this one.</summary>
    public static ToolRack Of(World world, Entity place, Good atLeast)
    {
        var least = GoodKinds.Of(atLeast).Tool!;
        bool Counts(Good good) => GoodKinds.Of(good).Tool is { } kind && kind.Use == least.Use && kind.Speed >= least.Speed;
        var held = world.TryGet<Stock>(place, out var stock) ? stock.Held : Amounts.Empty;
        var has = GoodKinds.ToolsFor(least.Use).Sum(tool => Counts(tool) ? held[tool] : 0)
            + world.All<Hands>().Count(item => item.Component.ToolHome == place.Id && Counts(item.Component.Tool))
            + world.All<Errand>().Count(item => item.Component.Kind == ErrandKind.MakeTool && item.Component.To == place.Id && Counts(item.Component.Good) && !world.Get<Hands>(item.Entity).HasTool);
        // Its hunter fetches it from the grass.
        has += world.All<FlyingSpear>().Count(item => item.Component.Home == place.Id && Shots.IsKept(world, item.Entity) && Counts(world.Get<Pile>(item.Entity).Good));
        return new(HireSystem.Workers(world, place).Count, has);
    }

    /// <summary>The tools that the city wants to have ready: one for each worker who has none, and one more.</summary>
    internal static IEnumerable<(Good Good, int Held, int Least)> Of(World world, int city, Entity maker)
    {
        // The player can say that people make none of a tool here. Then the next best one counts.
        var kind = world.Get<Building>(maker).Kind;
        var buildings = Ownership.All<Building>(world, city);
        for (var use = ToolUse.Axe; use <= ToolUse.Spear; use++)
        {
            Good[] tools = [.. GoodKinds.ToolsFor(use).Where(tool => kind.Makes(tool) && !(ShelfRules.IsOwn(world, maker, tool) && ShelfRules.Of(world, maker, tool).Most == 0))];
            if (tools.Length == 0)
            {
                continue;
            }

            // The best tool whose material the city can spare. Nobody takes the last stones of a site for a better hoe.
            var best = tools.FirstOrDefault(tool => Supply.Spare(world, city, GoodKinds.Of(tool).Tool!.From) > 0, tools[^1]);
            Entity[] places = [.. buildings.Where(item => item.Component.Kind.Tool == use && Storage.IsReady(world, item.Entity)).Select(item => item.Entity)];
            var racks = places.Select(place => Of(world, place, best)).ToArray();
            var least = (racks.Sum(rack => rack.Workers) > 0 ? racks.Sum(rack => rack.Lacks) + 1 : 0) + (use == ToolUse.Spade ? Spades(world, city) : 0);
            if (least > 0)
            {
                yield return (best, Free(world, city, best), least);
            }
        }
    }

    /// <summary>The spades for the canals that wait. A city with no such site needs none.</summary>
    internal static int Spades(World world, int city) => Ditches(world, city) is var cells && cells < CellsForANewSpade ? 0 : 1 + (cells / (2 * CellsForANewSpade));

    private static int Ditches(World world, int city) => Ownership.All<Site>(world, city).Count(item => world.Get<Building>(item.Entity).Role == Role.Canal);

    /// <summary>The tools, as fast as this one or faster, that belong to no workplace. A carrier can have one in the hands.</summary>
    internal static int Free(World world, int city, Good atLeast)
    {
        var least = GoodKinds.Of(atLeast).Tool!;
        var free = 0;
        foreach (var tool in GoodKinds.ToolsFor(least.Use))
        {
            if (GoodKinds.Of(tool).Tool!.Speed >= least.Speed)
            {
                free += Ownership.All<Stock>(world, city).Sum(item => world.Get<Building>(item.Entity).Kind.NeedsTool ? 0 : item.Component.Held[tool])
                    + Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == tool ? item.Component.Amount : 0)
                    + Ownership.All<Hands>(world, city).Count(item => item.Component.Tool == tool
                        && !(world.TryGet<Building>(new(item.Component.ToolHome), out var home) && home.Kind.NeedsTool));
            }
        }
        return free;
    }
}
