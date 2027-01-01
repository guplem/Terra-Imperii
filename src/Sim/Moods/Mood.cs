using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Moods;

/// <summary>Why a person is happy or not. The screen has one text for each: <see cref="MoodReason.Key"/>.</summary>
public enum MoodCause : byte
{
    Hungry,
    Porridge,
    Bread,
    Thirsty,
    WaterFar,
    WaterNear,
    Homeless,
    GoodHome,
    Cold,
    WarmHome,
    Tired,
    NoWork,
    LongWalk,
    WorkNear,
    Temple,
    Market,
    WithFamily,
    Grief,
    Ill,

    /// <summary>The visit helped less, because the place is far from home.</summary>
    TempleFar,
    MarketFar,

    Berries,
    Greens,

    /// <summary>The home ate more than one kind of food in the last two days.</summary>
    DifferentFoods,

    /// <summary>The purse of the family cannot pay, so the city gives it food or wood for nothing.</summary>
    CityBread,

    /// <summary>The chest of the city is nearly empty, and everybody earns less.</summary>
    LessPay,

    /// <summary>The home has a pot for its food.</summary>
    Pots,

    Meat,

    // From the choices of the player for the money. Money.CoinMood gives their values.
    DearGoods,
    CheapGoods,
    LowPay,
    GoodPay,
    CityTax,
    NoTax,

    /// <summary>The person was at a feast of the city.</summary>
    Feast,

    /// <summary>The warm clothes of the person are not a year old yet.</summary>
    NewClothes,

    /// <summary>The keeper cooked, and the person ate it hot at home.</summary>
    WarmMeal,
}

/// <summary>One part of the mood.</summary>
public sealed record MoodReason(MoodCause Cause, int Value)
{
    /// <summary>The key of the text, such as <c>mood.Hungry</c>.</summary>
    public string Key => $"mood.{Cause}";
}

/// <summary>A list of reasons with a text of its own, so that the state hash sees them.</summary>
public sealed class MoodReasons(IEnumerable<MoodReason> items)
{
    // An array, because a save can keep it.
    private readonly MoodReason[] _items = [.. items];

    public static MoodReasons None { get; } = new([]);

    public IReadOnlyList<MoodReason> Items => _items;

    public override string ToString() => string.Join(' ', Items.Select(item => $"{item.Cause}:{item.Value}"));
}

/// <summary>How a person feels. The value is the sum of the reasons: about -100 to 100, and 0 is neither good nor bad.</summary>
/// <param name="Value">The sum.</param>
/// <param name="Reasons">All of it, so the player can always ask why.</param>
/// <param name="LowSince">The tick when the person became very unhappy, or -1.</param>
/// <param name="IdleSince">The tick when the person had nothing to do, or -1.</param>
public sealed record Mood(int Value, MoodReasons Reasons, long LowSince = -1, long IdleSince = -1)
{
    /// <summary>A person below this value goes away after some time.</summary>
    public const int VeryLow = -15;

    /// <summary>From this value on, the person wants to stay again. One good meal is not enough for it.</summary>
    public const int Bearable = -10;

    /// <summary>The person goes away if the mood stays bad. It is <see cref="Families.MigrationSystem.Patience"/> after <see cref="LowSince"/>.</summary>
    public bool ThinksOfLeaving => LowSince >= 0;

    public static Mood Neutral { get; } = new(0, MoodReasons.None);

    public static Mood Of(World world, Entity person) => world.TryGet<Mood>(person, out var mood) ? mood : Neutral;

    /// <summary>The mood of the city.</summary>
    public static int Average(World world, int city = Ownership.FirstCity)
    {
        var all = Ownership.All<Mood>(world, city);
        return all.Count == 0 ? 0 : all.Sum(item => item.Component.Value) / all.Count;
    }

    /// <summary>The speed of the work, in percent. Only an unhappy person is slower.</summary>
    internal static int Pace(World world, Entity person) =>
        world.TryGet<Mood>(person, out var mood) ? 100 + Math.Clamp(mood.Value / 2, -50, 0) : 100;
}
