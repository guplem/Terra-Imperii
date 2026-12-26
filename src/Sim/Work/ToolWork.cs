using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>
/// Finds out when somebody makes a tool by hand. A worker whom nobody can help makes the own tool, so no city needs a bench.
/// </summary>
internal static class ToolWork
{
    /// <summary>In the cost of a way. Nobody goes farther for a stone from the ground.</summary>
    private const int Farthest = 500;

    /// <summary>The worker has no tool, and none is there, free in the city or on the way. The answer is the errand to make one.</summary>
    public static Errand? ForWorker(World world, Ways ways, Ledger ledger, Foraging foraging, Entity person, Entity workplace, ToolUse use)
    {
        if (world.Get<Hands>(person) != Hands.Empty || !Body.IsAdult(world.Get<Citizen>(person), world.Now) || ledger.LacksTools(workplace) <= 0)
        {
            return null;
        }
        var city = Ownership.Of(world, workplace);
        return GoodKinds.ToolsFor(use).Any(tool => ledger.Available(workplace, tool) > 0) || IsFree(world, ways, ledger, workplace, city, use) || BenchMakes(world, ledger, city, use) ? null
            : ByHand(world, ways, ledger, foraging, workplace, city, use);
    }

    /// <summary>The errand to make a tool for this place, or null when no material is near.</summary>
    public static Errand? ByHand(World world, Ways ways, Ledger ledger, Foraging foraging, Entity place, int city, ToolUse use)
    {
        var tool = GoodKinds.ToolsFor(use).FirstOrDefault(tool => GoodKinds.Of(tool).Tool!.IsByHand);
        if (tool == Good.None || (GoodKinds.Of(tool).Tool!.From == Good.Wood && !Supply.HasLogForATool(world, city)))
        {
            return null;
        }
        var material = GoodKinds.Of(tool).Tool!.From;
        var door = Actions.Reach.Goal(world, place);
        var (best, from) = (int.MaxValue, default(Entity));
        void See(Entity source)
        {
            var goal = Actions.Reach.Goal(world, source);
            if (CostMap.Straight(goal, door) is var apart && apart < best && ledger.Available(source, material) > 0 && ways.CanReach(world, door, goal))
            {
                (best, from) = (apart, source);
            }
        }
        foreach (var (source, _) in Ownership.All<Stock>(world, city))
        {
            if (Storage.Offers(world, source, material))
            {
                See(source);
            }
        }
        foreach (var (source, pile) in Ownership.All<Pile>(world, city))
        {
            if (pile.Good == material)
            {
                See(source);
            }
        }
        if (from == default && WildKinds.Goods.Contains(material))
        {
            from = foraging.Nearest(world, city, door, material, Farthest, id => ledger.Claims(id) > 0) ?? default;
        }
        return from == default ? null : new(ErrandKind.MakeTool, place.Id, from.Id, tool, 1);
    }

    // A carrier brings this tool soon.
    private static bool IsFree(World world, Ways ways, Ledger ledger, Entity workplace, int city, ToolUse use)
    {
        var door = Actions.Reach.Goal(world, workplace);
        bool Has(Entity place) => GoodKinds.ToolsFor(use).Any(tool => ledger.Available(place, tool) > 0) && ways.CanReach(world, Actions.Reach.Goal(world, place), door);
        return Ownership.All<Stock>(world, city).Any(item => !world.Get<Building>(item.Entity).Kind.NeedsTool && Has(item.Entity))
            || Ownership.All<Pile>(world, city).Any(item => GoodKinds.IsTool(item.Component.Good) && Has(item.Entity));
    }

    // Somebody works on it now. A bench that waits for a free person must not keep a worker without a tool.
    private static bool BenchMakes(World world, Ledger ledger, int city, ToolUse use) =>
        Ownership.All<Asks.Making>(world, city).Any(item => ToolRules.UseOf(item.Component.Good) == use && ledger.Claims(item.Entity.Id) > 0 && Storage.IsReady(world, item.Entity));
}
