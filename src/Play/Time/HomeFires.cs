using Terra.Sim.Actions;
using Terra.Sim.Core;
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
            if (doing.Act.Deed is Deed.Rest or Deed.Cook && world.TryGet<Resident>(person, out var resident) && resident.Home == doing.Act.Target)
            {
                homes.Add(doing.Act.Target);
            }
        }
        return homes;
    }
}
