using Terra.Sim.Borders;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Notices;

/// <summary>Looks for problems of the first city before they hurt somebody. Another city has nobody who reads.</summary>
public sealed class NoticeSystem(Ways ways) : ISystem
{
    private readonly Woods _woods = new(ways);
    private readonly WoodNear _near = new(ways);
    private readonly Territory _territory = new();

    internal const int Interval = 100;

    // The food of the city, in hundredths of a day. A notice ends a little later than it starts, so it does not blink.
    internal const int LittleFood = 250;

    public void Tick(World world)
    {
        if (world.Now % Interval != Interval / 2)
        {
            return;
        }
        var known = new Dictionary<(NoticeKind, int), (Entity Entity, Notice Notice)>();
        foreach (var (entity, notice) in world.All<Notice>())
        {
            if (notice.Until == 0)
            {
                known[NoticeRules.KeyOf(notice)] = (entity, notice);
            }
            else if (notice.Until <= world.Now)
            {
                world.Destroy(entity);
            }
        }
        foreach (var next in Problems(world, known))
        {
            // The notice of a problem stays the same one while the problem lasts.
            world.Set(known.Remove(NoticeRules.KeyOf(next), out var old) ? old.Entity : world.Create(), next);
        }
        foreach (var (entity, _) in known.Values)
        {
            world.Destroy(entity);
        }
    }

    private Notice[] Problems(World world, Dictionary<(NoticeKind, int), (Entity, Notice)> known)
    {
        if (Ownership.All<Needs>(world, Ownership.FirstCity).All(item => world.Has<Leaving>(item.Entity)))
        {
            return [];
        }
        var findings = new Findings(world, known);
        PeopleProblems.Look(world, findings);
        PlaceProblems.Look(world, _woods, _near, findings);
        NeighborProblems.Look(world, _territory, findings);
        CoinNotices.Look(world, findings);
        return [.. findings.All];
    }
}
