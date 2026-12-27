using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Time;

/// <summary>
/// Which buildings have light in the evening. A building has it while its people are awake and for a short time after
/// that. One home of seven keeps a small light for the whole night, and a temple always does.
/// </summary>
public static class HouseLights
{
    // The people go to bed in the first two minutes of the night. The windows go dark one after another until little more than
    // a minute is left, so that a player who waits for the morning sees no dead town.
    private const int FirstDark = Clock.NightStart + (Calendar.TicksPerDay / 10);
    private const int DarkSteps = 12;
    private const int DarkStep = Calendar.TicksPerDay / 80;
    private const int OneStays = 7;

    public static IReadOnlySet<int> Lit(World world)
    {
        HashSet<int> used = [];
        HashSet<int> awake = [];
        foreach (var (person, resident) in world.All<Resident>())
        {
            See(person, resident.Home);
        }
        foreach (var (person, job) in world.All<Job>())
        {
            See(person, job.Workplace);
        }
        var hour = Clock.TimeOfDay(world.Now);
        used.RemoveWhere(id => !world.Has<Building>(new(id)) || !Storage.IsReady(world, new(id))
            || !(awake.Contains(id) || hour < FirstDark + (id * 5 % DarkSteps * DarkStep) || (id % OneStays == 0 && HomeOf(id))));
        used.UnionWith(TempleFires.Lit(world));
        return used;

        bool HomeOf(int id) => world.Get<Building>(new(id)).Kind.Home is not null;

        void See(Entity person, int building)
        {
            used.Add(building);
            if (!world.TryGet<Doing>(person, out var doing) || doing.Act.Deed != Deed.Sleep)
            {
                awake.Add(building);
            }
        }
    }
}
