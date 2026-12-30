using Terra.Sim.Buildings;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;

namespace Terra.Rivals;

/// <summary>One day of a city, for a person or an agent who wants to know why it lost.</summary>
/// <param name="Day">The day from the start of the game. The first one is 1.</param>
/// <param name="FoodDays">In hundredths of a day.</param>
/// <param name="FuelDays">In hundredths of a day of winter.</param>
/// <param name="Events">What happened on this day.</param>
internal sealed record DayNote(int Day, int People, int Mood, int FoodDays, int FuelDays, int Knowledge, int Wood, int Stone, IReadOnlyList<string> Events)
{
    /// <summary>The number of its stage. A village is 0.</summary>
    public int Stage { get; init; }

    /// <summary>The types of all ready buildings, one for each building.</summary>
    public IReadOnlyList<BuildingType> Buildings { get; init; } = [];

    /// <summary>The coins of the chest, or null before the first pay.</summary>
    public int? Chest { get; init; }

    /// <summary>The part of the usual pay that the chest gave on this day, in percent. A nearly empty chest gives less than 100.</summary>
    public int Pay { get; init; } = 100;

    /// <summary>The homes with no open shop near, in percent. Without coins, no home needs one.</summary>
    public int FarHomes { get; init; }
}

/// <summary>A war as the game saw it.</summary>
/// <param name="By">The place of the city that began it: 0 or 1.</param>
/// <param name="Why">What that city had against the other one at that moment.</param>
/// <param name="Days">How long it lasted.</param>
internal sealed record WarNote(int By, int Day, string Why, int Days, string End);

/// <summary>What became of one city in one game.</summary>
internal sealed record Story
{
    public required string Mayor { get; init; }

    public required ulong Land { get; init; }

    /// <summary>0 for the place of the player, 1 for the one of the neighbor.</summary>
    public required int Place { get; init; }

    /// <summary>What it likes. Its prices, its pay and its stores show it.</summary>
    public Character Character { get; init; } = Character.Usual;

    public required CityLog Log { get; init; }

    public required IReadOnlyList<DayNote> Days { get; init; }

    /// <summary>The goods that lay in the stores all the time in the last year.</summary>
    public int Unused { get; init; }

    public int DealsMade { get; init; }

    /// <summary>All deals but those that this city broke.</summary>
    public int DealsKept { get; init; }

    public int Complaints { get; init; }

    /// <summary>The days on which it kept its doors closed.</summary>
    public int ClosedDays { get; init; }

    /// <summary>The messengers that it sent. A player must answer each one.</summary>
    public int Messages { get; init; }

    /// <summary>The half days in which it sent nobody and began nothing, so a player beside it saw nothing new.</summary>
    public int QuietHalfDays { get; init; }

    /// <summary>The sites that went away before they were ready, or that stood for more than a year.</summary>
    public int GivenUp { get; init; }

    /// <summary>The types of buildings that stand at the end. A city without a school or a temple stopped somewhere.</summary>
    public IReadOnlyList<BuildingType> Built { get; init; } = [];

    /// <summary>For each <see cref="GrowthPart"/>, how often it kept a new family away while the town was small. In percent.</summary>
    public IReadOnlyList<int> Missing { get; init; } = [];

    /// <summary>Milliseconds in a tick. It comes from a clock, so it is another one each time.</summary>
    public double DecisionTime { get; init; }

    public double SlowestDecision { get; init; }

    public int People => Days[^1].People;

    /// <summary>The first day with nobody, or null.</summary>
    public int? Died => Days.FirstOrDefault(day => day.People == 0)?.Day;

    public int EarlyDeaths => Log.DiedOfHunger + Log.DiedOfThirst + Log.DiedOfCold + Log.DiedInCombat;

    /// <summary>
    /// The town that a rival wants to be (docs/product.md). More people bring no more points. Else the best version would
    /// be the one with the highest limit, and not the one that leads best.
    /// </summary>
    public const int WishedPeople = 70;

    /// <summary>
    /// How well the city did. Growth wins, and early growth counts more, because each day adds its people. But they must
    /// live well: a hungry death costs more than a new person brings, and a happy city is worth some people more.
    /// </summary>
    public double Points => People == 0 ? 0 : Math.Max(0, Days.Average(day => Math.Min(day.People, WishedPeople)) + (Days.Average(day => day.Mood) / 5) + Days[^1].Knowledge - (3 * EarlyDeaths));
}

/// <summary>One whole game.</summary>
internal sealed record Game(ulong Land, Story[] Cities, WarNote[] Wars);
