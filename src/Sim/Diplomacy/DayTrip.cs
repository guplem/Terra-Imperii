using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>When somebody can leave for another city.</summary>
public enum Departure : byte
{
    Now,

    /// <summary>At the next sunrise, or shortly before it.</summary>
    Morning,

    /// <summary>In the next night, because the city is far away.</summary>
    Night,

    /// <summary>Nobody is on the way in winter.</summary>
    Spring,
}

/// <summary>
/// The hours of everybody who walks to another city. They arrive in the light, and start for home while the light is long
/// enough. Who lives too far for that leaves in the night before. Only who searches for an unknown city has other hours.
/// </summary>
internal static class DayTrip
{
    private const int Minute = 60 * World.TicksPerSecond;
    private const int Day = Calendar.TicksPerDay;
    private const int Night = Day - Clock.NightStart;

    /// <summary>The player has this time to answer, at normal speed.</summary>
    internal const int Talk = 4 * Minute;

    /// <summary>For an offer that follows a no. The player just thought about the same things, and it should come on the same day.</summary>
    private const int ShortTalk = 2 * Minute;

    /// <summary>A computer city answers in some seconds, and a load is soon in the hands.</summary>
    private const int Stop = Minute;

    // In ticks, for each cell of the straight line. A normal adult needs 9 on flat grass. Real ways were up to a third longer on
    // most of 90 measured pairs of cities, and the last one is for the slowest child.
    private const int Walk = 11;
    private const int WalkWithLoad = 15;
    private const int WalkOfFamily = 20;

    private const int Margin = 200;

    /// <summary>The start of a trip can be so much earlier than the last moment, and not before sunrise when this is enough.</summary>
    private const int Window = 1_200;

    /// <summary>A rule that looks only from time to time still finds the moment.</summary>
    private const int LeastWindow = 200;

    /// <summary>People sleep for half of the night first, when the way allows it.</summary>
    private const int Earliest = -Night / 2;

    /// <summary>When somebody of this city can leave for the other one.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city of the person.</param>
    /// <param name="other">Where the person goes.</param>
    /// <param name="purpose">It says how long the person stays there, and how fast the way is.</param>
    /// <param name="isAnswer">The offer follows a no.</param>
    public static Departure When(World world, int city, int other, Purpose purpose, bool isAnswer = false) =>
        When(world, Hours(Apart(Ownership.Middle(world, city), Outlook.Middle(world, city, other)), purpose, other == Ownership.FirstCity, isAnswer));

    /// <summary>Somebody can go and look at this place now.</summary>
    public static bool CanLook(World world, int city, Position place) =>
        When(world, Hours(Apart(Ownership.Middle(world, city), place), Purpose.Look, false, false)) == Departure.Now;

    private static Departure When(World world, (int First, int Last) hours)
    {
        if (Clock.IsWinter(world.Now))
        {
            return Departure.Spring;
        }
        var time = Clock.TimeOfDay(world.Now);
        // In the evening and at night, the trip belongs to the next day.
        var now = time >= Clock.NightStart ? time - Day : time;
        var isNow = now >= hours.First && now <= hours.Last;
        var sunrise = world.Now - time + (isNow && now >= 0 ? 0 : Day);
        return Clock.IsWinter(sunrise) ? Departure.Spring
            : isNow ? Departure.Now
            : hours.First < Earliest ? Departure.Night : Departure.Morning;
    }

    /// <summary>The first and the last moment of the start, in ticks after the sunrise. It is negative before it.</summary>
    /// <param name="apart">The straight line between the two places, in cells.</param>
    /// <param name="purpose">Why somebody goes.</param>
    /// <param name="isPlayer">A player answers there.</param>
    /// <param name="isAnswer">The offer follows a no.</param>
    internal static (int First, int Last) Hours(int apart, Purpose purpose, bool isPlayer, bool isAnswer)
    {
        var isOneWay = purpose == Purpose.Settle;
        var hasWords = Journey.ChoicesOf(purpose).Count > 0;
        var way = apart * (isOneWay ? WalkOfFamily : Walk);
        var back = isOneWay ? 0 : apart * (hasWords || purpose is Purpose.Look or Purpose.Teach ? Walk : WalkWithLoad);
        var light = Clock.NightStart - Margin - (isOneWay ? 0 : Stay(purpose, isPlayer, isAnswer));
        var last = light - way - back;
        if (last >= Earliest + LeastWindow)
        {
            // Nobody comes before the sunrise, when most of the city sleeps. A short way takes less time than the one that we count with.
            return (Math.Max(Earliest, Math.Max(-way * 5 / 6, Math.Min(0, last - Window))), last);
        }
        // Only a good way is still short enough. Who cannot sleep for half of the night starts as late as possible, and not before dusk.
        last = light - ((way + back) * 8 / 9);
        if (last < LeastWindow - Night)
        {
            // No start brings this person home in the light, so the sleep comes first. Only the talk must still fit into the day.
            last = light - (way * 8 / 9);
        }
        last = Math.Clamp(last, LeastWindow - Night, LeastWindow + Earliest);
        return (last - LeastWindow, last);
    }

    private static int Stay(Purpose purpose, bool isPlayer, bool isAnswer) => !isPlayer || Journey.ChoicesOf(purpose).Count == 0 ? Stop : isAnswer ? ShortTalk : Talk;

    /// <summary>The sunrise of the trip that starts now. Before it, a city already thinks of the seasons of that day.</summary>
    public static long Sunrise(World world) => Clock.IsNight(world.Now) ? world.Now - Clock.TimeOfDay(world.Now) + Day : world.Now;

    /// <summary>The tick when a guest who just arrived goes home, also with no answer. The goods of the answer make the way slower.</summary>
    public static long Leaves(World world, Ways ways, Entity person, Journey journey)
    {
        var way = WayHome(world, ways, person);
        way = journey.Gets.Amount > 0 ? (way * WalkWithLoad / Walk) + (Stop / 2) : way;
        var time = Clock.TimeOfDay(world.Now);
        // In the last half of the night, the guest is early. Before that, late.
        var now = time >= Clock.NightStart + (Night / 2) ? time - Day : time;
        var light = Clock.NightStart - Margin - (way / 10) - way - now;
        var least = Stay(journey.Purpose, journey.Host == Ownership.FirstCity, world.TryGet<Deal>(new(journey.Subject), out var deal) && deal.IsAnswer);
        // From very far, nobody is home in the light. Then the player still has time for an answer, but not at night.
        return world.Now + (light >= least ? light : Math.Clamp(Clock.NightStart - now, Stop, Talk));
    }

    /// <summary>
    /// The way is much longer than the land promises, for example because a bridge is gone, and there is just enough light to go
    /// back. So nobody spends the night far from both cities.
    /// </summary>
    public static bool IsTooLong(World world, Ways ways, Entity person, Journey journey)
    {
        if (journey is not { Stage: Stage.Go, Purpose: not Purpose.Look })
        {
            return false;
        }
        var (walked, time) = (world.Now - journey.Since, Clock.TimeOfDay(world.Now));
        var now = time >= Clock.NightStart && walked < time - Clock.NightStart + LeastWindow ? time - Day : time;
        if (now + walked + Margin < Clock.NightStart)
        {
            return false;
        }
        var city = Ownership.Of(world, person);
        var apart = Apart(Ownership.Middle(world, city), Outlook.Middle(world, city, journey.Host));
        return walked > (2L * apart * (journey.Purpose == Purpose.Settle ? WalkOfFamily : Walk)) + Stop
            && !(JourneySteps.Center(world, journey.Host) is { } place && WayTime.Ticks(world, ways, person, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, place)) <= Stop);
    }

    private static long WayHome(World world, Ways ways, Entity person)
    {
        var city = Ownership.Of(world, person);
        var at = world.Get<Position>(person);
        return (JourneySteps.Center(world, city) is { } home ? WayTime.Ticks(world, ways, person, Cell.Of(at), Reach.Goal(world, home)) : null)
            ?? Apart(at, Ownership.Middle(world, city)) * Walk;
    }

    private static int Apart(Position a, Position b)
    {
        long across = a.X - b.X;
        long down = a.Z - b.Z;
        return (int)(WholeMath.Root((across * across) + (down * down)) / Land.CellSize);
    }
}
