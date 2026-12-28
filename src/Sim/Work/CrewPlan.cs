using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;

namespace Terra.Sim.Work;

/// <summary>What a person of a site does next.</summary>
internal static class CrewPlan
{
    /// <summary>
    /// The next step at the own site, or null when there is nothing to do. Then <see cref="Waits"/> keeps the time. In a road
    /// or a canal, somebody else can do this cell already. Then the person goes on with the next free one.
    /// </summary>
    public static Errand? Next(World world, Ways ways, TaskBoard board, Entity person, Position at, Job job)
    {
        if (board.Best(person, at, job) is { } step)
        {
            world.Remove<Waits>(person);
            return step;
        }
        foreach (var cell in Crews.NextCells(world, new(job.Workplace)))
        {
            var next = job with { Workplace = cell.Id };
            if (board.Best(person, at, next) is { } more)
            {
                world.Set(person, next);
                world.Remove<Waits>(person);
                return more;
            }
        }
        if (Crews.IsCell(world, new(job.Workplace)) && !ways.CanReach(world, Terrain.Cell.Of(at), Reach.Goal(world, new(job.Workplace))))
        {
            // The rest of the road lies beyond the water, so the work here is over.
            world.Remove<Job>(person);
            return null;
        }
        if (!world.TryGet<Waits>(person, out var waits) || waits.Site != job.Workplace)
        {
            world.Set(person, new Waits(job.Workplace, world.Now));
        }
        return null;
    }
}
