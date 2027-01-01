using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Time;

/// <summary>
/// The workplaces with a burning fire. An oven or a kiln burns the logs of the rules, so it shows them and nothing else. All
/// other fires burn while one of the workers is awake in the building. The fire of a temple never goes out.
/// </summary>
public static class WorkFires
{
    public static HashSet<int> Lit(World world)
    {
        HashSet<int> places = [.. TempleFires.Lit(world)];
        foreach (var (person, job) in world.All<Job>())
        {
            if (!places.Contains(job.Workplace) && !BurnsLogs(world, job.Workplace)
                && !(world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep)
                && world.TryGet<Position>(person, out var place) && Reach.Inside(world, place, new(job.Workplace)))
            {
                places.Add(job.Workplace);
            }
        }
        places.UnionWith(OfLogs(world));
        places.RemoveWhere(id => !world.Has<Building>(new(id)) || !Storage.IsReady(world, new(id)));
        return places;
    }

    /// <summary>The fires for a work that burn a log now. They smoke like a home.</summary>
    public static IEnumerable<int> OfLogs(World world) =>
        world.All<Hearth>().Select(item => item.Entity).Where(entity => BurnsLogs(world, entity.Id) && Hearth.IsLit(world, entity)).Select(entity => entity.Id);

    /// <summary>All fires for a work that smoke. The fire of an iron work smokes while somebody works there.</summary>
    public static IEnumerable<int> Smoking(World world) =>
        OfLogs(world).Concat(Lit(world).Where(id => world.Get<Building>(new(id)).Type is BuildingType.CharcoalMound or BuildingType.Smelter or BuildingType.Smithy));

    internal static bool BurnsLogs(World world, int id) => world.TryGet<Building>(new(id), out var building) && WorkFire.IsNeeded(building.Kind);
}
