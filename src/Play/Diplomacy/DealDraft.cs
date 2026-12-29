using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Orders;

namespace Terra.Play.Diplomacy;

/// <summary>The deal that the player puts together, before a messenger takes it away.</summary>
public sealed class DealDraft(int city, int us = Ownership.FirstCity)
{
    // An order becomes true in the next ticks. An older present with the same goods is not this one.
    private const int Sent = 100;

    /// <summary>The city that hears it.</summary>
    public int City => city;

    /// <summary>The city that offers it.</summary>
    public int Us => us;

    public DealParts Gives { get; private set; } = DealParts.None;

    public DealParts Gets { get; private set; } = DealParts.None;

    public bool IsEmpty => Gives.Items.Count + Gets.Items.Count == 0;

    /// <summary>The last click asked for more than a deal can have: <c>parts</c> or <c>loads</c>. Else it is null.</summary>
    public string? Limit { get; private set; }

    public bool Has(DealKind kind) => Gives.Find(kind) != null || Gets.Find(kind) != null;

    /// <summary>Goods for nothing. Nobody has to say yes to them, so our people carry them there at once.</summary>
    public bool IsPresent => DealRules.IsOnlyGoods(Gives, Gets);

    public DealParts Side(bool isOffer) => isOffer ? Gives : Gets;

    /// <summary>The part of the draft that fills the same place as this one, or null.</summary>
    public DealPart? Chosen(bool isOffer, DealPart part) => Side(isOffer).Items.FirstOrDefault(item => IsSame(item, part));

    /// <summary>The board does not show this part again. One place and one peace are only on one of the two sides.</summary>
    public bool IsIn(DealPart part, bool isOffer) => Chosen(isOffer, part) != null || (part.Kind is DealKind.Peace or DealKind.Land && Chosen(!isOffer, part) != null);

    /// <summary>Puts a part in, one time.</summary>
    public void Add(bool isOffer, DealPart part)
    {
        Limit = null;
        if (!IsIn(part, isOffer))
        {
            Put(isOffer, part);
        }
    }

    public void Remove(bool isOffer, DealPart part)
    {
        Limit = null;
        Take(isOffer, part);
    }

    /// <summary>Another length of the peace. It stays on its side.</summary>
    public void SetPeace(int seasons)
    {
        Limit = null;
        DealParts With(DealParts parts) => new(parts.Items.Select(part => part.Kind == DealKind.Peace ? DealPart.PeaceFor(seasons) : part));
        (Gives, Gets) = (With(Gives), With(Gets));
    }

    /// <summary>One load of a good more or less. The last one takes the good out.</summary>
    public void Change(bool isOffer, DealPart goods, int by)
    {
        Limit = null;
        var loads = (Chosen(isOffer, goods)?.Loads ?? 0) + by;
        Take(isOffer, goods);
        if (loads > 0)
        {
            Put(isOffer, goods with { Loads = Fit(loads) });
        }
    }

    public void Clear() => (Gives, Gets, Limit) = (DealParts.None, DealParts.None, null);

    public Order Order => new ProposeDeal(City, Gives, Gets);

    /// <summary>
    /// A messenger of ours carries this deal now, or our people carry the present. Then the draft is empty again. Until then the rules can
    /// still refuse it, and the player must not put it together again.
    /// </summary>
    public bool IsOnTheWay(World world)
    {
        bool IsIt(Deal? deal) => deal?.From == us && deal.Gives.Equals(Gives) && deal.Gets.Equals(Gets);
        var isIt = !IsEmpty && (IsPresent
            ? DealRules.Between(world, us, City).Any(item => IsIt(item.Deal) && world.Now - item.Deal.Since < Sent)
            : IsIt(DealTalks.Offered(world, us, City)));
        if (isIt)
        {
            Clear();
        }
        return isIt;
    }

    private void Put(bool isOffer, DealPart part)
    {
        if (HasRoom(isOffer))
        {
            Set(isOffer, new(Side(isOffer).Items.Append(part).OrderBy(item => item.Kind).ThenBy(item => item.Load.Good)));
        }
    }

    private bool HasRoom(bool isOffer)
    {
        var hasRoom = Side(isOffer).Items.Count < DealParts.Most;
        Limit = hasRoom ? Limit : "parts";
        return hasRoom;
    }

    private int Fit(int loads)
    {
        Limit = loads > DealPart.MostLoads ? "loads" : Limit;
        return Math.Min(loads, DealPart.MostLoads);
    }

    private void Take(bool isOffer, DealPart part) => Set(isOffer, new(Side(isOffer).Items.Where(item => !IsSame(item, part))));

    private void Set(bool isOffer, DealParts parts) => (Gives, Gets) = isOffer ? (parts, Gets) : (Gives, parts);

    private static bool IsGoods(DealPart part) => part.Kind == DealKind.Goods;

    private static bool IsSame(DealPart a, DealPart b) => IsGoods(a) ? IsGoods(b) && a.Load.Good == b.Load.Good
        : a.Kind == b.Kind && a.Place == b.Place && a.Piece == b.Piece;
}
