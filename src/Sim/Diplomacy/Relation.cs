using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Diplomacy;

/// <summary>What one city feels about another one. The grievances are the fourth part: see <see cref="Grievance"/>.</summary>
public enum RelationPart : byte
{
    /// <summary>They believe our words. From -100 to 100.</summary>
    Trust,

    /// <summary>They think that we could hurt them. From 0 to 100.</summary>
    Fear,

    /// <summary>What the exchange of goods is worth for them. From 0 to 100.</summary>
    Trade,
}

/// <summary>Why a part of the relation is high or low. The screen has one text for each.</summary>
public enum RelationCause : byte
{
    // Trust.
    Welcome,
    SentAway,
    Gift,
    Helped,
    RefusedHelp,
    Apology,
    EmptyApology,
    Insult,
    Paid,
    LandReturned,
    BrokenPromise,
    RefusedToTalk,
    IgnoredMessenger,
    KeptAgreement,
    BrokenAgreement,
    RefusedPeace,
    EndedAgreement,

    // Fear.
    Larger,
    BuildsClose,
    Defiance,

    // Trade.
    Agreements,
    Exchanges,

    /// <summary>Trust: their visitors were welcome.</summary>
    Visits,

    // Trust again: we struck or killed their people without a war.
    Attacked,
    Killed,

    /// <summary>Fear: they saw us fight.</summary>
    Threat,

    /// <summary>Fear: the last fight between the cities. As long as it is fresh, nobody wants another one.</summary>
    War,

    // Trust once more: what became of a deal. See Terra.Sim.Deals.
    KeptDeal,
    BrokenDeal,

    /// <summary>We broke a deal with another city, and they heard of it.</summary>
    HeardOfBrokenDeal,
}

/// <summary>One reason, in tenths of a point, so that it fades slowly.</summary>
public sealed record RelationReason(RelationPart Part, RelationCause Cause, int Tenths)
{
    public int Points => Tenths / 10;

    /// <summary>The key of the text, such as <c>relation.Gift</c>.</summary>
    public string Key => $"relation.{Cause}";

    /// <summary>It lasts as long as the fact. The others are memories, and they fade.</summary>
    internal bool IsFact => Cause is RelationCause.Larger or RelationCause.BuildsClose or RelationCause.Agreements;
}

/// <summary>A list of reasons with a text of its own, so that the state hash sees them.</summary>
public sealed class RelationReasons(IEnumerable<RelationReason> items)
{
    // An array, because a save can keep it.
    private readonly RelationReason[] _items = [.. items];

    public static RelationReasons None { get; } = new([]);

    public IReadOnlyList<RelationReason> Items => _items;

    public override string ToString() => string.Join(' ', Items.Select(item => $"{item.Cause}:{item.Tenths}"));
}

/// <summary>What the city does about the other one.</summary>
public enum Stance : byte
{
    Open,

    /// <summary>It does not trade and does not help until the reason is gone.</summary>
    Closed,
}

/// <summary>What one city feels about another one. It is the component of its own entity.</summary>
/// <param name="From">The city that feels it.</param>
/// <param name="To">The other city.</param>
/// <param name="Reasons">Everything that made it so.</param>
/// <param name="Stance">What it does about it.</param>
/// <param name="Since">The tick of the last change of the stance.</param>
/// <param name="LastMessage">The tick when the last messenger left, or -1.</param>
/// <param name="NextOffer">The city offers no trade before this tick.</param>
/// <param name="NextAsk">The city asks for no help before this tick.</param>
/// <param name="Excuses">The excuses since the last honest act. Only the first one helps.</param>
/// <param name="Unanswered">The offers in a row that nobody answered.</param>
/// <param name="NextPresent">A warm friend brings the next present after this tick.</param>
/// <param name="Ignored">The visits in a row that nobody answered.</param>
/// <param name="Topic">What the last visitor talked about. The next one talks about something else.</param>
/// <param name="NextDig">The city asks for no place to dig before this tick.</param>
/// <param name="Talks">All answers. The player learns the character of the city from them.</param>
public sealed record Relation(
    int From, int To, RelationReasons Reasons, Stance Stance = Stance.Open, long Since = 0, long LastMessage = -1, long NextOffer = 0,
    long NextAsk = 0, int Excuses = 0, int Unanswered = 0, int Talks = 0, int Ignored = 0,
    long NextPresent = 0, Topic Topic = Topic.None, long NextDig = 0)
{
    /// <summary>From here on, they help when our food is short.</summary>
    public const int Friend = 30;

    /// <summary>From here on, they also bring a present each autumn and wood in the cold. No single act is enough for it.</summary>
    public const int Warm = 40;

    public int Trust => Of(RelationPart.Trust, -100);

    public int Fear => Of(RelationPart.Fear, 0);

    public int Trade => Of(RelationPart.Trade, 0);

    private int Of(RelationPart part, int least) =>
        Math.Clamp(Reasons.Items.Where(reason => reason.Part == part).Sum(reason => reason.Tenths) / 10, least, 100);
}

/// <summary>Reads and changes the relations.</summary>
public static class Relations
{
    // Each day, a memory loses this part of its value: half of it in eleven days, almost three hours of play.
    private const int Fading = 16;
    private const int Forgotten = 5;

    /// <summary>A city remembers for a year who helped it and who did not.</summary>
    private const int SlowFading = 48;

    /// <summary>Good habits fade slower than one kind word, so a friendly player has a warm friend after two or three years.</summary>
    private const int HabitFading = 32;

    public static Relation Of(World world, int from, int to) => Find(world, from, to)?.Relation ?? new(from, to, RelationReasons.None);

    internal static void Change(World world, int from, int to, Func<Relation, Relation> change)
    {
        var known = Find(world, from, to);
        world.Set(known?.Entity ?? world.Create(), change(known?.Relation ?? new(from, to, RelationReasons.None)));
    }

    /// <summary>Something happened. The same cause again adds up, but never over the limit.</summary>
    internal static void Remember(World world, int from, int to, RelationPart part, RelationCause cause, int points, int most = 40) =>
        Change(world, from, to, relation =>
        {
            var before = relation.Reasons.Items.FirstOrDefault(reason => reason.Cause == cause && reason.Part == part)?.Tenths ?? 0;
            return With(relation, new(part, cause, Math.Clamp(before + (points * 10), -most * 10, most * 10)));
        });

    /// <summary>
    /// A present counts by its value, and each next one counts less. So presents alone make no friend.
    /// </summary>
    internal static void Thank(World world, int from, int to, Load goods)
    {
        const int Most = 30;
        var before = Math.Clamp(Of(world, from, to).Reasons.Items.Where(reason => reason.Cause == RelationCause.Gift).Sum(reason => reason.Points), 0, Most);
        var points = Math.Min(8, goods.Amount * Market.Value(goods.Good) / 3) * (Most - before) / Most;
        Remember(world, from, to, RelationPart.Trust, RelationCause.Gift, points, Most);
    }

    /// <summary>
    /// The neighbors that closed their doors to the city. When nobody lives in a neighbor any more, nobody tells it, and
    /// nobody could ever open the doors.
    /// </summary>
    public static IReadOnlyList<int> ClosedTo(World world, int city) =>
    [
        .. world.All<Relation>().Select(item => item.Component)
            .Where(relation => relation.To == city && relation.Stance == Stance.Closed && Ownership.HasPeople(world, relation.From)).Select(relation => relation.From).Order(),
    ];

    /// <summary>
    /// At least half of the neighbors closed their doors to the city. Travellers hear of it on the road. One quarrel out of
    /// many does not make a bad name. For a computer city, the city of the player is a neighbor too, and it closes no doors.
    /// </summary>
    public static bool IsShunned(World world, int city) => ClosedTo(world, city).Count is > 0 and var closed
        && 2 * closed >= Ownership.Cities(world).Count(other => other != city && Ownership.HasPeople(world, other));

    /// <summary>An honest act: the bad words lose half of their weight, and an excuse can help again.</summary>
    internal static void Reconcile(World world, int from, int to) =>
        Change(world, from, to, relation => relation with
        {
            Excuses = 0,
            Reasons = new([.. relation.Reasons.Items.Select(reason => IsBadWord(reason.Cause) ? reason with { Tenths = reason.Tenths / 2 } : reason)]),
        });

    private static bool IsBadWord(RelationCause cause) =>
        cause is RelationCause.EmptyApology or RelationCause.Insult or RelationCause.RefusedToTalk or RelationCause.BrokenPromise or RelationCause.BrokenDeal;

    /// <summary>A fact has its value as long as it is true.</summary>
    internal static Relation With(Relation relation, RelationReason reason)
    {
        var others = relation.Reasons.Items.Where(item => item.Cause != reason.Cause || item.Part != reason.Part);
        return relation with
        {
            Reasons = new([.. (reason.Tenths == 0 ? others : others.Append(reason)).OrderBy(item => item.Part).ThenBy(item => item.Cause)]),
        };
    }

    /// <summary>The memories of one more day ago.</summary>
    internal static Relation Fade(Relation relation) => relation with
    {
        Reasons = new([.. relation.Reasons.Items
            .Select(reason => reason.IsFact ? reason : reason with { Tenths = reason.Tenths - Step(reason) })
            .Where(reason => reason.IsFact || Math.Abs(reason.Tenths) > Forgotten)]),
    };

    private static int Step(RelationReason reason)
    {
        var fading = reason.Cause switch
        {
            RelationCause.Helped or RelationCause.RefusedHelp => SlowFading,
            RelationCause.Visits or RelationCause.KeptAgreement or RelationCause.KeptDeal => HabitFading,
            _ => Fading,
        };
        return Math.Sign(reason.Tenths) * Math.Max(1, Math.Abs(reason.Tenths) / fading);
    }

    private static (Entity Entity, Relation Relation)? Find(World world, int from, int to)
    {
        foreach (var item in world.All<Relation>())
        {
            if (item.Component.From == from && item.Component.To == to)
            {
                return item;
            }
        }
        return null;
    }
}
