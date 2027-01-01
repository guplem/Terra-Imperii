using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Swimming;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>The needs change with time. Each person has a turn every 7.5 seconds, so a tick stays cheap.</summary>
public sealed class NeedSystem : ISystem
{
    /// <summary>The ticks between two turns. A day has 120 turns.</summary>
    public const int Interval = Calendar.TicksPerDay / 120;

    /// <summary>The mother gives a small child its drink, so it does not walk to the well.</summary>
    public const int InfantAge = 5;

    private const int OldAge = 55;

    // The changes of one turn.
    internal const int Hunger = 5;
    private const int ChildHunger = 3;
    internal const int Thirst = 8;
    private const int Tiredness = 6;
    private const int SleepInBed = 26;
    private const int SleepOnGround = 11;
    private const int WinterDay = 4;
    private const int WinterDayWithNoFuel = 10;
    private const int WinterNight = 25;
    private const int WinterDayInClothes = 1;
    private const int WinterNightInClothes = 10;
    private const int ColdRoom = 25;
    private const int Fire = 25;
    private const int WarmAir = 30;
    private const int Starving = 8;
    private const int Parched = 14;
    private const int FreezingInAShortWinter = 25;

    // Somebody with no fire has no warmth left after about 90 of the 120 turns of a day. The rest of a winter of one day took most of
    // the health of a normal person and killed only the weak, so a careless player had a way out. The whole winter takes as much,
    // however long it is.
    private const int WarmTurns = 90;
    private const int ColdParts = ((120 * Calendar.DaysPerSeason) - WarmTurns) / (120 - WarmTurns);
    private const int Freezing = (FreezingInAShortWinter + ColdParts - 1) / ColdParts;
    private const int Healing = 4;

    public void Tick(World world)
    {
        foreach (var (person, needs) in world.All<Needs>())
        {
            if ((world.Now + person.Id) % Interval == 0)
            {
                Update(world, person, needs);
            }
        }
    }

    private static void Update(World world, Entity person, Needs needs)
    {
        var citizen = world.Get<Citizen>(person);
        var age = Body.Age(citizen, world.Now);
        var isAsleep = world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep;
        var thirst = age < InfantAge ? 0 : isAsleep ? Thirst / 2 : Thirst;
        var next = needs with
        {
            Food = Within(needs.Food - (age < Body.AdultAge ? ChildHunger : Hunger)),
            Water = Within(needs.Water - thirst),
            Sleep = Within(needs.Sleep + (!isAsleep ? -Tiredness : doing!.Act.Target == 0 ? SleepOnGround : SleepInBed)),
            Warmth = WetRules.Warmth(world, person, needs.Warmth, Within(needs.Warmth + Heat(world, person))),
        };
        var hunger = next.Food == 0 ? Starving : 0;
        var dry = next.Water == 0 ? Parched : 0;
        var cold = next.Warmth == 0 ? Freezing : 0;
        var harm = hunger + dry + cold;
        // The young and the old suffer more, and so does a weak body.
        var frailty = age is < Body.AdultAge or > OldAge ? 130 : 150 - citizen.Fitness;
        next = next with { Health = Within(harm == 0 ? needs.Health + Wounds.Healing(world, person, needs, isAsleep, Healing) : needs.Health - Math.Max(1, harm * frailty / 100)) };
        if (next.Health == 0)
        {
            var cause = cold > 0 ? DeathCause.Cold : dry > 0 ? DeathCause.Thirst : DeathCause.Hunger;
            Deaths.Die(world, person, cause);
            return;
        }
        world.Set(person, next);
        if (world.TryGet<Garment>(person, out var garment) && garment.Until <= world.Now)
        {
            world.Remove<Garment>(person);
        }
        // A long walk ends too, but only once: the new way can be long as well.
        if (doing is { Act.Deed: Deed.Walk } && !world.Has<Controlled>(person) && !world.Has<Leaving>(person)
            && ((NeedPlan.IsColdBedtimeNow(world, person) && !world.Has<Stay>(person)) || (needs.Water >= Needs.Urgent && next.Water < Needs.Urgent) || (needs.Food >= Needs.Urgent && next.Food < Needs.Urgent)))
        {
            world.Remove<Doing>(person);
            world.Remove<Stay>(person);
        }
        // The work on a wall or in a quarry can go on for hours. It belongs to the thing, so nothing is lost.
        if (doing is { Until: 0, Act.Deed: >= Deed.Chop and < Deed.Eat } && !world.Has<Controlled>(person)
            && (NeedPlan.IsBedtime(world, person) || (next.Food < Needs.Low && !Suppers.Waits(world, person, next)) || next.Water < Needs.Low))
        {
            ActionSystem.Stop(world, person, doing);
        }
    }

    private static int Heat(World world, Entity person)
    {
        if (!Clock.IsWinter(world.Now))
        {
            return WarmAir;
        }
        var home = world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default;
        if (home != default && Reach.Inside(world, world.Get<Position>(person), home))
        {
            return Hearth.IsLit(world, home) ? Fire : -ColdRoom;
        }
        if (Garment.IsWarm(world, person))
        {
            return Clock.IsNight(world.Now) ? -ColdOfNight(world, person) : -WinterDayInClothes;
        }
        // A warm meal and dry clothes at home help through the day outside. One late evening must not kill.
        return Clock.IsNight(world.Now) ? -ColdOfNight(world, person)
            : home != default && Hearth.HasFuel(world, home) ? -WinterDay
            : -WinterDayWithNoFuel;
    }

    /// <summary>The warmth that a winter night outside takes in one <see cref="Interval"/>.</summary>
    internal static int ColdOfNight(World world, Entity person) => Garment.IsWarm(world, person) ? WinterNightInClothes : WinterNight;

    private static int Within(int value) => Math.Clamp(value, 0, Needs.Full);
}
