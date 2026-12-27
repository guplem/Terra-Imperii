using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// When a city may speak. All neighbors share the time of the player, so more neighbors bring no more messengers. They
/// come in turns, and the one who was there last waits for the others. A game with one neighbor has no such limit.
/// </summary>
internal static class Rhythm
{
    private const int Day = Calendar.TicksPerDay;

    /// <summary>The city may send a messenger about something that can wait.</summary>
    public static bool IsTurn(World world, int city, int other)
    {
        if (other != Ownership.FirstCity)
        {
            // On the first day, a city thinks only of its own bread and of the player. And its people are home at night.
            return world.Now >= Day && Clock.TimeOfDay(world.Now) <= DiplomacySystem.LastStart
                && Silence(world, relation => relation.From == city && relation.To != Ownership.FirstCity) >= Day;
        }
        var others = Ownership.Cities(world).Where(each => each != city && each != Ownership.FirstCity && Ownership.HasPeople(world, each) && Outlook.Knows(world, each, other)).ToArray();

        // A city that did not find them yet takes no turn. Food for hungry people never waits for good manners.
        if (others.Length == 0 || Outlook.IsHungry(world, city, other))
        {
            return CanInterrupt(world, city, other);
        }
        // The next one can be ill or have nothing to say, so the others wait only one day more.
        var own = Last(world, city, other);
        return Silence(world, relation => relation.To == other) >= (others.All(each => own <= Last(world, each, other)) ? Day : 2 * Day);
    }

    /// <summary>All other cities, in the order in which the city speaks to them. The player comes first, and then the one that waited longest.</summary>
    public static IReadOnlyList<int> Listeners(World world, int city) =>
    [
        Ownership.FirstCity,
        .. Ownership.Cities(world).Where(other => other != city && other != Ownership.FirstCity && Ownership.HasPeople(world, other)).OrderBy(other => Last(world, city, other)),
    ];

    /// <summary>The city may complain. Two neighbors who are angry on the same morning do not come together.</summary>
    public static bool CanInterrupt(World world, int city, int other) =>
        Silence(world, relation => relation.From != city && relation.To == other) >= Day / 4;

    // The time since the last messenger, or a very long time.
    private static long Silence(World world, Func<Relation, bool> isWanted) => world.Now - world.All<Relation>().Select(item => item.Component)
        .Where(relation => relation.LastMessage >= 0 && isWanted(relation)).Select(relation => relation.LastMessage).DefaultIfEmpty(-(long)int.MaxValue).Max();

    private static long Last(World world, int city, int other) => Relations.Of(world, city, other).LastMessage;
}
