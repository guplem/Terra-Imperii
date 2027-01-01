using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;

namespace Terra.Sim.Deals;

/// <summary>What a side can give. <see cref="DealKinds"/> has one row for each.</summary>
public enum DealKind : byte
{
    /// <summary>Some loads of a good, one time.</summary>
    Goods,

    /// <summary>Open doors, no war and no attack. It binds both sides, whoever gives it.</summary>
    Peace,

    /// <summary>The place of one guest building. Its owner takes it away, or the host gives the place for ever.</summary>
    Land,

    /// <summary>A person walks there and teaches one piece.</summary>
    Knowledge,

    /// <summary>One family moves to the other city.</summary>
    People,

    /// <summary>The other city hears each day what this one sees.</summary>
    View,
}

/// <summary>One thing that one side gives.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Load">The good in one load, or nothing.</param>
/// <param name="Loads">The number of loads.</param>
/// <param name="Place">The building of a guest, or 0.</param>
/// <param name="Piece">What the other side learns, or None.</param>
/// <param name="Seasons">How long a peace lasts: one of <see cref="Peaces.Lengths"/>. Else 0.</param>
public sealed record DealPart(DealKind Kind, Load Load, int Loads = 0, int Place = 0, Piece Piece = Piece.None, int Seasons = 0)
{
    /// <summary>All the loads together.</summary>
    public Load Whole => Load with { Amount = Load.Amount * Loads };

    /// <summary>People carry each load on their back over a long way. More loads need carts on such a journey.</summary>
    public const int MostLoads = 6;

    /// <summary>The usual peace, for one year.</summary>
    public static DealPart Peace { get; } = PeaceFor(Peaces.Year);

    public static DealPart Family { get; } = new(DealKind.People, Load.None);

    public static DealPart View { get; } = new(DealKind.View, Load.None);

    public static DealPart Goods(Good good, int loads) => new(DealKind.Goods, new(good, Market.Most(good)), loads);

    public static DealPart PeaceFor(int seasons) => new(DealKind.Peace, Load.None, Seasons: seasons);

    public static DealPart Land(int building) => new(DealKind.Land, Load.None, 0, building);

    public static DealPart Teach(Piece piece) => new(DealKind.Knowledge, Load.None, 0, 0, piece);
}

/// <summary>A list with a text of its own, so that the state hash sees it.</summary>
public sealed class DealParts(IEnumerable<DealPart> items) : IEquatable<DealParts>
{
    /// <summary>More parts would not be clear on the page.</summary>
    public const int Most = 6;

    // An array, because a save can keep it.
    private readonly DealPart[] _items = [.. items];

    public static DealParts None { get; } = new([]);

    public IReadOnlyList<DealPart> Items => _items;

    public DealPart? Find(DealKind kind) => _items.FirstOrDefault(part => part.Kind == kind);

    public bool Equals(DealParts? other) => other != null && _items.SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as DealParts);

    public override int GetHashCode() => _items.Aggregate(17, (all, part) => (all * 31) + ((int)part.Kind * 16) + part.Loads);

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>How far a deal is.</summary>
public enum DealState : byte
{
    /// <summary>A messenger is on the way with it, or with the answer.</summary>
    Offered,

    /// <summary>Both sides said yes, and each part is a <see cref="Promise"/> now.</summary>
    Agreed,

    /// <summary>An order in the list of a square. Its goods come together, and nobody left with it yet.</summary>
    Waiting,

    /// <summary>The other city said no, or the offer ended before an answer. It stays in the list until the player closes it.</summary>
    Refused,
}

/// <summary>What two cities give each other. It is the component of its own entity.</summary>
/// <param name="From">The city that proposed it.</param>
/// <param name="To">The other city.</param>
/// <param name="Gives">What the first one gives.</param>
/// <param name="Gets">What the other one gives.</param>
/// <param name="State">How far it is.</param>
/// <param name="Since">The tick of the last change of the state.</param>
/// <param name="IsCut">One part could not happen, and it was nobody's fault.</param>
/// <param name="IsAnswer">The first city said no to an offer, and this is what it would want. Nobody answers it with one more offer.</param>
/// <param name="LostGives">What the first city promised and could not give, with the loads that never came. Null is the same as nothing.</param>
/// <param name="LostGets">The same for the other city.</param>
/// <param name="Topic">The need of a computer city behind it, or None.</param>
/// <param name="Why">Why it is refused, or None.</param>
/// <param name="IsClosed">The player read the yes and took the order off the list. The deal goes on.</param>
public sealed record Deal(
    int From, int To, DealParts Gives, DealParts Gets, DealState State, long Since, bool IsCut = false, bool IsAnswer = false, DealParts? LostGives = null, DealParts? LostGets = null,
    Topic Topic = Topic.None, Objection Why = Objection.None, bool IsClosed = false)
{
    public bool IsBetween(int a, int b) => (From == a && To == b) || (From == b && To == a);

    public int OtherOf(int city) => city == From ? To : From;

    /// <summary>What the city gives.</summary>
    public DealParts GivenBy(int city) => city == From ? Gives : Gets;

    /// <summary>What the city promised and could not give.</summary>
    public DealParts LostBy(int city) => (city == From ? LostGives : LostGets) ?? DealParts.None;

    /// <summary>This city gets nothing back, so it brings its goods and nobody owes it a thing. A peace binds both, so it is no present.</summary>
    public bool IsPresentOf(int city) => GivenBy(OtherOf(city)).Items.Count == 0 && !Has(DealKind.Peace);

    public bool Has(DealKind kind) => Gives.Find(kind) != null || Gets.Find(kind) != null;
}

/// <summary>One part of an agreed deal that is not over. It is the component of its own entity.</summary>
/// <param name="Deal">The number of the deal.</param>
/// <param name="Giver">The city that promised it.</param>
/// <param name="Taker">The other city.</param>
/// <param name="Part">What it promised.</param>
/// <param name="Left">The loads that are still missing. For a family: 1 until the first of them is there.</param>
/// <param name="Due">On this tick, a promise with an end must be kept, and a lasting one is over.</param>
/// <param name="Land">The number of the <see cref="Grant"/>, or 0.</param>
/// <param name="Extra">The goods that are there already from the next load. A weak person carries a part of one.</param>
public sealed record Promise(int Deal, int Giver, int Taker, DealPart Part, int Left, long Due, int Land = 0, int Extra = 0)
{
    /// <summary>The goods that are still missing.</summary>
    public int Missing => Part.Kind == DealKind.Goods ? (Part.Load.Amount * Left) - Extra : 0;

    /// <summary>It goes on for one year, and nobody has to do anything for it.</summary>
    public bool IsLasting => Land != 0 || DealKinds.Of(Part.Kind).Rhythm == DealRhythm.Lasting;
}

/// <summary>The piece of land that one city gave to another one for ever. It is the component of its own entity.</summary>
public sealed record Grant(int From, int To, Position Middle)
{
    /// <summary>In cells. It is enough for the building of the guest and its yard.</summary>
    internal const int Radius = 10;

    internal bool Covers(Position at)
    {
        var (here, middle) = (Cell.Of(at), Cell.Of(Middle));
        var (dc, dr) = (here.C - middle.C, here.R - middle.R);
        return (dc * dc) + (dr * dr) < Radius * Radius;
    }
}

/// <summary>Why a city did not agree.</summary>
public enum Objection : byte
{
    None,

    /// <summary>It wants more for what it gives.</summary>
    TooLittle,

    /// <summary>The other city does not have what it promises.</summary>
    YouCannot,

    /// <summary>It does not have what the other one wants, or needs it for itself.</summary>
    WeCannot,

    /// <summary>It gives this only to people whom it trusts.</summary>
    Distrust,

    /// <summary>It has no use for it.</summary>
    Useless,

    /// <summary>It has no free home for a family.</summary>
    NoHome,

    /// <summary>Our own people need the food of the offer, so we took it back before an answer.</summary>
    Hungry,

    /// <summary>Our messenger did not reach the other city: the way is closed, or too long for a day.</summary>
    NoWay,
}

/// <summary>What the last answer of a neighbor was. It is the component of its own entity.</summary>
/// <param name="City">The neighbor.</param>
/// <param name="Listener">The city that asked.</param>
/// <param name="Why">Why it did not agree, or None.</param>
/// <param name="Gives">What the listener offered.</param>
/// <param name="Gets">What the listener asked for.</param>
/// <param name="At">The tick when the listener heard it, or -1 while the messenger walks home.</param>
/// <param name="About">The one part that they do not want, or cannot give. With another reason, it is empty.</param>
public sealed record DealReply(int City, int Listener, Objection Why, DealParts Gives, DealParts Gets, long At, DealParts About);

/// <summary>
/// The city said no to an offer and wants something else, so it sends its own offer as soon as somebody can go. It is the
/// component of its own entity.
/// </summary>
/// <param name="From">The city that offers.</param>
/// <param name="To">The city that asked before.</param>
/// <param name="Gives">What the first one would give.</param>
/// <param name="Gets">What it wants for it.</param>
/// <param name="At">The tick of its no.</param>
public sealed record OwnOffer(int From, int To, DealParts Gives, DealParts Gets, long At);

/// <summary>
/// The other city said no to our <see cref="OwnOffer"/>, so we do not come with it again for a season. It is the component of its own entity.
/// </summary>
/// <param name="From">The city that is silent.</param>
/// <param name="To">The city that said no.</param>
/// <param name="About">What the first one would have given.</param>
/// <param name="Until">The tick of the end.</param>
public sealed record Silence(int From, int To, DealParts About, long Until);

/// <summary>We heard a no to exactly this offer, so nobody has to ask again for a season. It is the component of its own entity.</summary>
/// <param name="From">The city that offered.</param>
/// <param name="To">The city that said no.</param>
/// <param name="Gives">What the first one would have given.</param>
/// <param name="Gets">What it wanted for it.</param>
/// <param name="Until">The tick of the end.</param>
public sealed record SaidNo(int From, int To, DealParts Gives, DealParts Gets, long Until);

/// <summary>When a neighbor last proposed a deal on its own. It is the component of its own entity.</summary>
public sealed record LastProposal(int From, int To, long At);
