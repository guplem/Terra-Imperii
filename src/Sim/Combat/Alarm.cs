using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>People who do not fight run home when an enemy with a weapon is near. So a raid hurts almost only soldiers.</summary>
internal static class Alarm
{
    private const int Interval = 5;
    private const int Near = 14_000;

    public static void Spread(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        var armed = world.All<Duty>().Where(item => world.Get<Hands>(item.Entity).Weapon != Good.None && !world.Has<Flight>(item.Entity))
            .Select(item => (item.Entity, At: world.Get<Position>(item.Entity))).ToArray();
        if (armed.Length == 0)
        {
            return;
        }
        foreach (var (person, _) in world.All<Needs>())
        {
            if (world.Has<Duty>(person) || world.Has<Controlled>(person) || world.Has<Flight>(person) || world.Has<Leaving>(person)
                || world.Has<Journey>(person))
            {
                continue;
            }
            var at = world.Get<Position>(person);
            var city = Ownership.Of(world, person);
            if (armed.Any(enemy => Reach.Near(at, enemy.At, Near) && Targets.IsEnemy(world, city, enemy.Entity)) && !FightSystem.IsIndoors(world, person, at))
            {
                Fear.Run(world, person);
            }
        }
    }
}
