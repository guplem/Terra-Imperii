using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>A weapon hurt this person. It heals slower than an illness, until the health is full again.</summary>
public sealed record Wound(long Since);

/// <summary>From the hit to the last day in bed.</summary>
internal static class Wounds
{
    /// <summary>A blow with more than this stops the other person for a moment.</summary>
    private const int Heavy = 170;
    private const int ShakesTicks = 8;

    /// <summary>With less health than this, a hurt person stays in bed until it is a little better.</summary>
    private const int Badly = 550;

    /// <summary>In danger, a soldier decides alone when it is too much. See <see cref="Fear"/>.</summary>
    public static bool NeedsBed(World world, Entity person, Needs needs) =>
        needs.Health < Badly && world.Has<Wound>(person) && !(world.TryGet<Duty>(person, out var duty) && IsInDanger(world, person, duty));

    private static bool IsInDanger(World world, Entity person, Duty duty)
    {
        var city = Ownership.Of(world, person);
        return duty.Kind == DutyKind.Attack || Wars.IsAny(world, city)
            || world.All<Aggressor>().Any(item => item.Component.Victim == city && item.Component.IsFresh(world));
    }

    /// <summary>A healthy adult lives in the same home and looks after the wound.</summary>
    public static bool HasCare(World world, Entity person) => world.TryGet<Resident>(person, out var home) && world.All<Resident>().Any(other =>
        other.Entity != person && other.Component.Home == home.Home && !world.Has<Wound>(other.Entity) && Body.IsAdult(world.Get<Citizen>(other.Entity), world.Now));

    /// <summary>Takes the health away. The person can die of it.</summary>
    public static void Hurt(World world, Entity person, int harm)
    {
        var needs = world.Get<Needs>(person);
        if (needs.Health <= harm)
        {
            Deaths.Die(world, person, DeathCause.Combat);
            return;
        }
        world.Set(person, needs with { Health = needs.Health - harm });
        world.Set(person, new Wound(world.Now));
        if (harm > Heavy)
        {
            world.Set(person, new Doing(Act.Wait(ShakesTicks), world.Now, world.Now + ShakesTicks));
            Fighting.Spend(world, person, 0, ShakesTicks);
        }
        // Only a soldier stays. The player decides for a body under direct control.
        if (!world.Has<Duty>(person) && !world.Has<Controlled>(person))
        {
            Fear.Run(world, person);
        }
    }

    /// <summary>
    /// The health that comes back in one turn of <see cref="NeedSystem"/>. Food, rest and a warm home heal a wound in some
    /// days. A person with no wound heals as usual.
    /// </summary>
    public static int Healing(World world, Entity person, Needs needs, bool isAsleep, int usual)
    {
        if (!world.Has<Wound>(person))
        {
            return usual;
        }
        if (needs.Health >= Needs.Full)
        {
            world.Remove<Wound>(person);
            return usual;
        }
        if (needs.Food < Needs.Urgent)
        {
            return 0;
        }
        var home = world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default;
        var isWarm = home != default && Reach.Inside(world, world.Get<Position>(person), home)
            && (!Clock.IsWinter(world.Now) || Hearth.IsLit(world, home));
        return 1 + (isAsleep ? 1 : 0) + (isWarm ? 2 : 0) + (isWarm && HasCare(world, person) ? 2 : 0);
    }
}
