using Terra.Sim.Core;

namespace Terra.Sim.Diplomacy;

/// <summary>What the player can learn about a neighbor. The screen has a line for each.</summary>
public enum Trait : byte
{
    None,

    /// <summary>It waits long before the next step, and it forgives an old wrong.</summary>
    Patient,

    /// <summary>It comes back soon, and it warns with no complaint when it does not trust us.</summary>
    Hot,

    /// <summary>It asks for more, but goods make it quiet.</summary>
    Greedy,

    /// <summary>It is fair, but an insult hurts more and trade buys less peace.</summary>
    Proud,

    /// <summary>It comes first with an offer, and it trusts fast.</summary>
    Open,

    /// <summary>It trusts slowly, and it watches us for some days before its first visit.</summary>
    Careful,
}

/// <summary>
/// The character of a city, a component of the city. Each number goes from 0 to 100, and 50 changes nothing. The seed
/// decides it, so no two neighbors have the same calendar.
/// </summary>
/// <param name="Heat">From patient to hot.</param>
/// <param name="Greed">From proud to greedy.</param>
/// <param name="Care">From open to careful.</param>
public sealed record Character(int Heat, int Greed, int Care)
{
    /// <summary>The player knows one trait after the first answer, and the others after these numbers of talks.</summary>
    private static readonly int[] TalksToKnow = [1, 3, 6];

    // From 0 to 100.
    private const int ClearFrom = 40;

    // The number of a trait that the player chose, on the side of zero.
    private const int Clear = 10;

    public static Character Usual { get; } = new(50, 50, 50);

    public Trait Temper => Heat < 50 ? Trait.Patient : Trait.Hot;

    public Trait Desire => Greed < 50 ? Trait.Proud : Trait.Greedy;

    public Trait Manner => Care < 50 ? Trait.Open : Trait.Careful;

    public static Character Of(World world, int city) => world.TryGet<Character>(new(city), out var character) ? character : Usual;

    /// <summary>What the player knows about the city after some talks. The clearest trait comes first.</summary>
    public static IReadOnlyList<Trait> Known(World world, int city)
    {
        var character = Of(world, city);
        var talks = Relations.Of(world, city, Cities.Ownership.FirstCity).Talks;
        (Trait Trait, int Value)[] traits =
            [(character.Temper, character.Heat), (character.Desire, character.Greed), (character.Manner, character.Care)];
        return [.. traits.OrderByDescending(item => Math.Abs(item.Value - 50)).Select(item => item.Trait)
            .Take(TalksToKnow.Count(count => talks >= count))];
    }

    /// <summary>The key of the line about a trait, such as <c>character.Hot</c>. A weak one is only a little so: <c>character.Hot.little</c>.</summary>
    public static string Key(Trait trait, bool isClear) => $"character.{trait}{(isClear ? "" : ".little")}";

    /// <summary>What we see of the city shows this trait. The words of the player and the money of the city ask the same question.</summary>
    public bool IsClear(Trait trait) => Strength(trait) >= ClearFrom;

    /// <param name="seed">The number of the land.</param>
    /// <param name="at">The place of the city in the list of the neighbors. Each one has another character.</param>
    internal static Character Create(ulong seed, int at = 0)
    {
        var random = new SimRandom(seed ^ 0xC4A7_AC7E ^ ((ulong)at << 40));
        return new(random.Next(101), random.Next(101), random.Next(101));
    }

    /// <summary>The same character, with this trait as its clearest one. With no trait, nothing changes.</summary>
    internal Character With(Trait trait) => trait switch
    {
        Trait.Patient => this with { Heat = Clear },
        Trait.Hot => this with { Heat = 100 - Clear },
        Trait.Proud => this with { Greed = Clear },
        Trait.Greedy => this with { Greed = 100 - Clear },
        Trait.Open => this with { Care = Clear },
        Trait.Careful => this with { Care = 100 - Clear },
        _ => this,
    };

    /// <summary>How clear the trait is, from 0 to 100. It is 0 for the opposite trait.</summary>
    internal int Strength(Trait trait) => Math.Max(0, 2 * trait switch
    {
        Trait.Patient => 50 - Heat,
        Trait.Hot => Heat - 50,
        Trait.Proud => 50 - Greed,
        Trait.Greedy => Greed - 50,
        Trait.Open => 50 - Care,
        Trait.Careful => Care - 50,
        _ => 0,
    });

    /// <summary>From one and a half times the usual time down to a half.</summary>
    internal int Delay(int ticks) => ticks * (150 - Heat) / 100;

    /// <summary>A careful city looks at us for two minutes more before it says hello. In ticks. With more, its people first go home for the evening meal.</summary>
    internal int Shyness => Care * 12;

    /// <summary>The time between two visits of a city that closed its doors.</summary>
    internal int Silence => Delay((10 - (Greed / 15)) * Calendar.TicksPerDay);

    /// <summary>Below this trust, the city offers no trade.</summary>
    internal int LeastTrust => -10 - ((100 - Care) / 4);

    /// <summary>A warning costs the city its trade, so it needs a good reason. A hot one needs a smaller reason.</summary>
    internal int Resolute => 25 - (Heat / 5);

    /// <summary>Kind words and good acts. An open city trusts faster.</summary>
    internal int Good(int points) => Math.Max(1, ((points * (150 - Care)) + 50) / 100);

    /// <summary>Bad words. A proud city feels them more.</summary>
    internal int Bad(int points) => -Math.Max(1, ((points * (150 - Greed)) + 50) / 100);

    /// <summary>The tone in which a messenger says it.</summary>
    internal Trait Tone(Purpose purpose) => purpose switch
    {
        Purpose.Greet => Manner,
        Purpose.Complain or Purpose.Warn or Purpose.ComplainOfTrees or Purpose.WarnOfTrees or Purpose.ComplainOfViolence
            or Purpose.Threaten or Purpose.ThreatenForHarm or Purpose.AskToShare or Purpose.ComplainOfDeal => Temper,
        Purpose.AskToDig => Desire,
        _ => Trait.None,
    };
}
