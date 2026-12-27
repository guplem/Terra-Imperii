using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;

namespace Terra.Play.Diplomacy;

/// <summary>The deal that the player puts together, before a messenger takes it away.</summary>
public sealed class DealDraft(int city)
{
    /// <summary>The city that hears it.</summary>
    public int City => city;

    public DealParts Gives { get; private set; } = DealParts.None;

    public DealParts Gets { get; private set; } = DealParts.None;

    public bool IsEmpty => Gives.Items.Count + Gets.Items.Count == 0;

    /// <summary>Goods come one time, or in each season.</summary>
    public bool IsEachSeason { get; private set; }

    /// <summary>The last click asked for more than a deal can have: <c>parts</c> or <c>loads</c>. Else it is null.</summary>
    public string? Limit { get; private set; }

    public bool Has(DealKind kind) => Gives.Find(kind) != null || Gets.Find(kind) != null;

    public DealParts Side(bool isGift) => isGift ? Gives : Gets;

    /// <summary>The part of the draft that fills the same place as this one, or null.</summary>
    public DealPart? Chosen(bool isGift, DealPart part) => Side(isGift).Items.FirstOrDefault(item => IsSame(item, part));

    /// <summary>Puts a part in, or takes it out again. A promise has only one side.</summary>
    public void Toggle(bool isGift, DealPart part)
    {
        Limit = null;
        if (Chosen(isGift, part) != null)
        {
            Take(isGift, part);
            return;
        }
        if (part.Kind is DealKind.Peace or DealKind.Land)
        {
            Take(!isGift, part);
        }
        Put(isGift, part);
    }

    /// <summary>The exchange of each day needs both sides.</summary>
    public void Toggle(Agreement trade)
    {
        var (theirs, ours) = (DealPart.Trade(trade.Brings), DealPart.Trade(trade.Takes));
        var isIn = Gets.Find(DealKind.Trade) != null;
        Limit = null;
        Take(true, ours);
        Take(false, theirs);
        if (!isIn && HasRoom(true) && HasRoom(false))
        {
            Put(true, ours);
            Put(false, theirs);
        }
    }

    /// <summary>One load of a good more or less. The last one takes the good out.</summary>
    public void Change(bool isGift, DealPart goods, int by)
    {
        Limit = null;
        var loads = (Chosen(isGift, goods)?.Loads ?? 0) + by;
        Take(isGift, goods);
        if (loads > 0)
        {
            Put(isGift, goods with { Kind = Rhythm, Loads = Fit(loads) });
        }
    }

    /// <summary>Changes between goods that come once and goods that come in each season.</summary>
    public void ChangeRhythm()
    {
        (Limit, IsEachSeason) = (null, !IsEachSeason);
        DealParts Again(DealParts parts) => new(parts.Items.Select(part => IsGoods(part) ? part with { Kind = Rhythm, Loads = Fit(part.Loads) } : part));
        (Gives, Gets) = (Again(Gives), Again(Gets));
    }

    /// <summary>Takes the price that the neighbor named, or what it asked for before.</summary>
    public void Take(DealParts gives, DealParts gets)
    {
        IsEachSeason = gives.Items.Concat(gets.Items).Any(part => part.Kind == DealKind.Tribute);
        (Gives, Gets, Limit) = (gives, gets, null);
    }

    public void Clear() => (Gives, Gets, IsEachSeason, Limit) = (DealParts.None, DealParts.None, false, null);

    /// <summary>What the neighbor thinks of it today. The messengers saw its stores.</summary>
    public Verdict Opinion(World world) => DealJudge.Of(world, City, Sim.Cities.Ownership.FirstCity, Gets, Gives);

    public Order Order => new ProposeDeal(City, Gives, Gets);

    /// <summary>
    /// A messenger of ours carries this deal now, so the draft is empty again. Until then the rules can still refuse it, and
    /// the player must not put it together again.
    /// </summary>
    public bool IsOnTheWay(World world)
    {
        var isIt = !IsEmpty && DealTalks.Open(world, Sim.Cities.Ownership.FirstCity, City) is { From: Sim.Cities.Ownership.FirstCity } deal && deal.Gives.Equals(Gives) && deal.Gets.Equals(Gets);
        if (isIt)
        {
            Clear();
        }
        return isIt;
    }

    private DealKind Rhythm => IsEachSeason ? DealKind.Tribute : DealKind.Goods;

    private void Put(bool isGift, DealPart part)
    {
        if (HasRoom(isGift))
        {
            Set(isGift, new(Side(isGift).Items.Append(part).OrderBy(item => item.Kind).ThenBy(item => item.Load.Good)));
        }
    }

    private bool HasRoom(bool isGift)
    {
        var hasRoom = Side(isGift).Items.Count < DealParts.Most;
        Limit = hasRoom ? Limit : "parts";
        return hasRoom;
    }

    private int Fit(int loads)
    {
        Limit = loads > DealPart.MostOf(Rhythm) ? "loads" : Limit;
        return Math.Min(loads, DealPart.MostOf(Rhythm));
    }

    private void Take(bool isGift, DealPart part) => Set(isGift, new(Side(isGift).Items.Where(item => !IsSame(item, part))));

    private void Set(bool isGift, DealParts parts) => (Gives, Gets) = isGift ? (parts, Gets) : (Gives, parts);

    private static bool IsGoods(DealPart part) => part.Kind is DealKind.Goods or DealKind.Tribute;

    private static bool IsSame(DealPart a, DealPart b) => IsGoods(a) ? IsGoods(b) && a.Load.Good == b.Load.Good
        : a.Kind == b.Kind && a.Place == b.Place && a.Piece == b.Piece;
}
