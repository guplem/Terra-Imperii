using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Play.Time;

/// <summary>
/// The homes with a fire that the player sees and hears. In winter, the fire takes a log. On another evening, some twigs
/// are enough for a pot and for the family that sits around it, so no rule counts them.
/// </summary>
public static class HomeFires
{
    public static HashSet<int> Lit(World world)
    {
        HashSet<int> homes = [];
        foreach (var (home, _) in world.All<Hearth>())
        {
            // An oven has such a fire too: see WorkFires.
            if (Hearth.IsLit(world, home) && !WorkFires.BurnsLogs(world, home.Id))
            {
                homes.Add(home.Id);
            }
        }
        if (Clock.IsWinter(world.Now))
        {
            return homes;
        }
        homes.UnionWith(Pots(world));
        foreach (var (home, _) in world.All<Supper>())
        {
            if (Supper.IsHot(world, home))
            {
                homes.Add(home.Id);
            }
        }
        foreach (var (person, doing) in world.All<Doing>())
        {
            // On the screen, a stranger has no home while nobody of us looks at that house.
            if (doing.Act.Deed == Deed.Rest && world.TryGet<Resident>(person, out var resident) && resident.Home == doing.Act.Target)
            {
                homes.Add(doing.Act.Target);
            }
        }
        return homes;
    }

    /// <summary>
    /// The homes whose pot is over the fire now although no stew lies in it: somebody cooks, or the last bowls are in the hands. The
    /// picture shows the pot until the meal is over.
    /// </summary>
    public static HashSet<int> Pots(World world)
    {
        HashSet<int> homes = [];
        foreach (var (person, doing) in world.All<Doing>())
        {
            if (doing.Act is { Deed: Deed.Cook } or { Deed: Deed.Eat, Good: Good.Stew } && world.TryGet<Resident>(person, out var resident)
                && (doing.Act.Deed == Deed.Cook ? doing.Act.Target == resident.Home : Supper.IsWarm(world, new(resident.Home))))
            {
                homes.Add(resident.Home);
            }
        }
        return homes;
    }
}
