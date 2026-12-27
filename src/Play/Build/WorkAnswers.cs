using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Paths;

namespace Terra.Play.Build;

/// <summary>
/// The work of plans and sites for the panels. A search for a way takes too long for each picture, so an answer stays for a
/// moment.
/// </summary>
public sealed class WorkAnswers
{
    /// <summary>Two seconds. Goods come and go all the time, and a number that jumps is hard to read.</summary>
    private const int Stays = 2 * World.TicksPerSecond;

    private readonly Ways _ways = new();
    private readonly Dictionary<int, (long At, int WorkDone, CostEstimate? Cost)> _sites = [];
    private (Draft Draft, long At, CostEstimate? Cost)? _plan;
    private (Design Design, string Places, long At, CostEstimate Cost)? _change;

    /// <summary>The work of the building at the pointer, or null when nobody can reach the place.</summary>
    public CostEstimate? Of(World world, Draft draft)
    {
        if (_plan is { } last && IsSame(last.Draft, draft) && last.At == Moment(world))
        {
            return last.Cost;
        }
        var cost = draft.Work(world, _ways);
        _plan = (draft, Moment(world), cost);
        return cost;
    }

    /// <summary>The work that a site still needs, or null when nobody can reach it.</summary>
    public CostEstimate? Left(World world, Entity site)
    {
        // The work of the builders changes the answer at once, so the last hour does not stay on a site that is nearly ready.
        var done = Construction.Progress(world, site) / 50;
        if (_sites.TryGetValue(site.Id, out var last) && last.At == Moment(world) && last.WorkDone == done)
        {
            return last.Cost;
        }
        if (_sites.Count > 20)
        {
            _sites.Clear();
        }
        var cost = CostEstimates.CanReach(world, _ways, world.Get<Building>(site)) ? CostEstimates.Left(world, _ways, site) : null;
        _sites[site.Id] = (Moment(world), done, cost);
        return cost;
    }

    /// <summary>The work to change all these buildings: to take them down and to build the new ones.</summary>
    public CostEstimate Of(World world, Replacing change)
    {
        var places = string.Join(',', change.Fits);
        if (_change is { } last && last.Design == change.Design && last.Places == places && last.At == Moment(world))
        {
            return last.Cost;
        }
        var cost = CostEstimate.Nothing;
        foreach (var old in change.Fits)
        {
            var building = world.Get<Building>(new(old));
            cost = cost.Plus(CostEstimates.Of(world, _ways, Demolishing.Successor(world, building, change.Design)))
                .Plus(CostEstimates.Down(world, _ways, building, Ownership.FirstCity));
        }
        _change = (change.Design, places, Moment(world), cost);
        return cost;
    }

    // The pointer makes a new plan after each change of the land, also far away.
    private static bool IsSame(Draft a, Draft b) => a.Building == b.Building && a.Cells.SequenceEqual(b.Cells) && a.Bad.SequenceEqual(b.Bad);

    private static long Moment(World world) => world.Now / Stays;
}
