using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Pastimes;

/// <summary>When a visitor turns back in winter. A night outside makes people ill, and no visit is worth that.</summary>
internal static class WinterWalk
{
    /// <summary>The ticks of one look or one prayer, at most. Who began it finishes it.</summary>
    public const int Round = 180;

    // The warmth that a visitor keeps for a detour, such as a drink on the way home.
    private const int Reserve = 200;

    /// <summary>It is winter, and this is the last moment for a calm way home.</summary>
    public static bool IsOver(World world, Ways ways, Entity person, Visit visit)
    {
        if (visit.Deed == Actions.Deed.Rest || !Clock.IsWinter(world.Now))
        {
            return false;
        }
        var home = Ticks(world, ways, person, Cell.Of(world.Get<Position>(person)), HomeDoor(world, person)) + Round;
        // The player can ask for a walk in the night, but only as long as the warmth lasts for the way back.
        return visit.ByOrder ? IsTooCold(world, person, home) : !IsInTime(world, person, home);
    }

    /// <summary>A walk there and back with one round ends before the bedtime. In the other seasons, there is no hurry.</summary>
    public static bool HasTime(World world, Ways ways, Entity person, Cell door) =>
        !Clock.IsWinter(world.Now) || IsInTime(world, person, ThereAndBack(world, ways, person, door));

    /// <summary>An order that begins now ends before the person arrives and does one round, because the warmth does not last.</summary>
    public static bool IsTooFar(World world, Ways ways, Entity person, Cell door) =>
        Clock.IsWinter(world.Now) && IsTooCold(world, person, ThereAndBack(world, ways, person, door));

    private static long ThereAndBack(World world, Ways ways, Entity person, Cell door) =>
        Ticks(world, ways, person, Cell.Of(world.Get<Position>(person)), door) + Round + Ticks(world, ways, person, door, HomeDoor(world, person));

    /// <summary>The warmth does not last for so many ticks outside.</summary>
    private static bool IsTooCold(World world, Entity person, long ticks)
    {
        if (!Clock.IsWinter(world.Now) || !world.TryGet<Needs>(person, out var needs))
        {
            return false;
        }
        // Who comes back before the bedtime can still stand around until then.
        var end = Math.Max(world.Now + ticks, world.Now - Clock.TimeOfDay(world.Now) + NeedPlan.Bedtime(world, person));
        var night = Clock.IsNight(world.Now) ? end - world.Now : Math.Max(0, end - (world.Now - Clock.TimeOfDay(world.Now) + Clock.NightStart));
        return needs.Warmth < Reserve + (night * NeedSystem.ColdOfNight(world, person) / NeedSystem.Interval);
    }

    private static bool IsInTime(World world, Entity person, long ticks) =>
        Clock.TimeOfDay(world.Now) + ticks < NeedPlan.Bedtime(world, person);

    private static Cell? HomeDoor(World world, Entity person) =>
        world.TryGet<Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home) ? home.Entrance : null;

    private static long Ticks(World world, Ways ways, Entity person, Cell from, Cell? to) =>
        to is { } door ? WayTime.Ticks(world, ways, person, from, door) ?? 0 : 0;
}
