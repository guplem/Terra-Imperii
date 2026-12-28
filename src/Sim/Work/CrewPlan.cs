using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Sim.Work;

/// <summary>What a person of a site does next.</summary>
internal static class CrewPlan
{
    /// <summary>
    /// The next step at the own site, or null when there is nothing to do. Then <see cref="Waits"/> keeps the time. In a road
    /// or a canal, somebody else can do this cell already. Then the person goes on with the next free one.
    /// </summary>
    public static Errand? Next(World world, TaskBoard board, Entity person, Position at, Job job)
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
        if (!world.TryGet<Waits>(person, out var waits) || waits.Site != job.Workplace)
        {
            world.Set(person, new Waits(job.Workplace, world.Now));
        }
        return null;
    }
}
