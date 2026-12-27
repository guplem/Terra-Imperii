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

    /// <summary>The same loads in each season with open roads.</summary>
    Tribute,

    /// <summary>Goods for goods on each day. Both sides have this part. It becomes an <see cref="Agreement"/>.</summary>
    Trade,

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
/// <param name="Load">The good in one load, or nothing. For a trade, what one carrier takes.</param>
/// <param name="Loads">The number of loads each time.</param>
/// <param name="Place">The building of a guest, or 0.</param>
/// <param name="Piece">What the other side learns, or None.</param>
public sealed record DealPart(DealKind Kind, Load Load, int Loads = 0, int Place = 0, Piece Piece = Piece.None)
{
    /// <summary>More loads would not fit in a year.</summary>
    public const int MostLoads = 12;

    /// <summary>A small city carries this in two days, so that each payment fits in its season.</summary>
    public const int MostEachSeason = 4;

    /// <summary>The most loads of goods that come once or in each season.</summary>
    public static int MostOf(DealKind kind) => kind == DealKind.Tribute ? MostEachSeason : MostLoads;

    public static DealPart Peace { get; } = new(DealKind.Peace, Load.None);

    public static DealPart Family { get; } = new(DealKind.People, Load.None);

    public static DealPart View { get; } = new(DealKind.View, Load.None);

    public static DealPart Goods(Good good, int loads) => new(DealKind.Goods, new(good, Market.Most(good)), loads);

    public static DealPart Tribute(Good good, int loads) => new(DealKind.Tribute, new(good, Market.Most(good)), loads);

    public static DealPart Trade(Load load) => new(DealKind.Trade, load, 1);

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
}

/// <summary>What two cities give each other. It is the component of its own entity.</summary>
/// <param name="From">The city that proposed it.</param>
/// <param name="To">The other city.</param>
/// <param name="Gives">What the first one gives.</param>
/// <param name="Gets">What the other one gives.</param>
/// <param name="State">How far it is.</param>
/// <param name="Since">The tick of the last change of the state.</param>
/// <param name="IsCut">One part could not happen, and it was nobody's fault.</param>
public sealed record Deal(int From, int To, DealParts Gives, DealParts Gets, DealState State, long Since, bool IsCut = false)
{
    public bool IsBetween(int a, int b) => (From == a && To == b) || (From == b && To == a);

    public int OtherOf(int city) => city == From ? To : From;

    /// <summary>What the city gives.</summary>
    public DealParts GivenBy(int city) => city == From ? Gives : Gets;

    public bool Has(DealKind kind) => Gives.Find(kind) != null || Gets.Find(kind) != null;
}

/// <summary>One part of an agreed deal that is not over. It is the component of its own entity.</summary>
/// <param name="Deal">The number of the deal.</param>
/// <param name="Giver">The city that promised it.</param>
/// <param name="Taker">The other city.</param>
/// <param name="Part">What it promised.</param>
/// <param name="Left">The loads that are still missing. For a family: 1 until the first of them is there.</param>
/// <param name="Next">For a tribute: the tick of the next payment.</param>
/// <param name="Due">On this tick, a promise with an end must be kept, and a lasting one is over.</param>
/// <param name="Land">The number of the <see cref="Grant"/>, or 0.</param>
public sealed record Promise(int Deal, int Giver, int Taker, DealPart Part, int Left, long Next, long Due, int Land = 0)
{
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
}

/// <summary>
/// What the last answer of a neighbor was, for the page of the deals. With an objection, the lists say what it wants in its
/// place. It is the component of its own entity.
/// </summary>
/// <param name="City">The neighbor.</param>
/// <param name="Listener">The city that asked.</param>
/// <param name="Why">Why it did not agree, or None.</param>
/// <param name="Gives">What the listener would give.</param>
/// <param name="Gets">What the listener would get.</param>
/// <param name="At">The tick of the answer.</param>
/// <param name="About">The one part that they do not want, or cannot give. With another reason, it is empty.</param>
public sealed record DealReply(int City, int Listener, Objection Why, DealParts Gives, DealParts Gets, long At, DealParts About)
{
    /// <summary>The neighbor names another price.</summary>
    public bool IsCounter => Why != Objection.None && Gives.Items.Count > 0;
}

/// <summary>When a neighbor last proposed a deal on its own. It is the component of its own entity.</summary>
public sealed record LastProposal(int From, int To, long At);
