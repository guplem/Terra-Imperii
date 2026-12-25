using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Costs;

/// <summary>Counts the work of all people for each site, from the first step for it to the last one.</summary>
public sealed class SiteWorkSystem : ISystem
{
    /// <summary>It looks once in this time. Nobody sees the difference in a cost of some hundred ticks.</summary>
    private const int Beat = 10;

    public void Tick(World world)
    {
        if (world.Now % Beat != 0 || world.All<Site>().Count == 0)
        {
            return;
        }
        foreach (var (_, errand) in world.All<Errand>())
        {
            var site = new Entity(errand.Kind == ErrandKind.Chop && world.TryGet<Felling>(new(errand.To), out var felling) ? felling.Site : errand.To);
            if (!world.Has<Site>(site) || !world.TryGet<SiteWork>(site, out var work))
            {
                continue;
            }
            var done = work.Done;
            world.Set(site, work with
            {
                Done = errand.Kind switch
                {
                    ErrandKind.Haul => done with { Carry = done.Carry.With(errand.Good, Beat) },
                    ErrandKind.Chop => done with { Clear = done.Clear + Beat },
                    _ => done with { Build = done.Build + Beat },
                },
            });
        }
    }
}
