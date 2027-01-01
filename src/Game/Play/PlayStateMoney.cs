using Terra.Play.Keys;
using Terra.Play.Money;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

/// <summary>What the player does with the page of the chest.</summary>
internal sealed partial class PlayState
{
    /// <summary>The page of the chest is on the screen.</summary>
    public bool IsChestOpen { get; private set; }

    /// <summary>The key of the page, or nothing while the switch of the coins is off.</summary>
    public string ChestKey => KeyActions.All.Contains(KeyActions.Chest) ? texts.KeyOf(KeyActions.Chest) : "";

    /// <summary>In a city that does not pay, there is no page.</summary>
    public void ToggleChest()
    {
        if (IsChestOpen)
        {
            ClosePages();
        }
        else if (CoinWords.HasCoins(world))
        {
            OpenChest();
        }
    }

    public void OpenChest()
    {
        ClosePages();
        IsChestOpen = true;
    }

    public CoinSheet Coins => CoinSheet.Of(world, texts, WaitingMoney);

    /// <summary>What this step of the tax would change.</summary>
    public string TaxMore(int step) => CoinSheet.TaxMore(world, texts, WaitingMoney, step);

    public void ChooseTax(int step)
    {
        if (CoinSheet.BudgetOf(world, WaitingMoney).Tax != step)
        {
            GiveMoney(new ChooseTax(step));
        }
    }

    /// <summary>What families pay in this store, or nothing when it does not sell.</summary>
    /// <param name="store">The place.</param>
    /// <param name="open">The good whose number is open, or null for the one of the last call.</param>
    public IReadOnlyList<PriceRow> PricesOf(Entity store, Good? open = null)
    {
        var good = open ?? (_priced.Store == store ? _priced.Open : Good.None);

        // The panel asks in each picture, and the answer looks at all families.
        var (now, orders) = (Godot.Time.GetTicksMsec(), WaitingMoney.Count);
        if (_priced.Store != store || _priced.Open != good || _priced.Orders != orders || now - _priced.At > MillisecondsToKeep)
        {
            _priced = (store, good, orders, now, PriceSheet.Of(world, texts, WaitingMoney, store, good));
        }
        return _priced.Rows;
    }

    /// <summary>What this price would mean, before the player lets go of it.</summary>
    public IReadOnlyList<string> MeaningOf(PriceRow row, int coins) => PriceSheet.Meaning(world, texts, WaitingMoney, row, coins);

    /// <summary>What this place pays, with the orders that still wait, or null.</summary>
    public PayRow? PayOf(Entity place) => PaySheet.Of(world, WaitingMoney, place);

    /// <summary>What the city pays for each work that it has.</summary>
    public IReadOnlyList<PayRow> Pays => PaySheet.City(world, WaitingMoney);

    public void Pay(PayRow row) => GiveMoney(PaySheet.OrderOf(row));

    /// <summary>The place gets the numbers of the city back, or it keeps the numbers of now.</summary>
    public void TurnPay(PayRow row) => GiveMoney(row.IsOwn ? new ChooseOwnPay(row.Place, null) : PaySheet.OrderOf(row));

    /// <summary>This place pays for each thing or for the day, with the same worth.</summary>
    public void TurnWay(Entity place, PayWay way)
    {
        if (PayOf(place) is { } row && row.Rate.Way != way)
        {
            Pay(row.Turned);
        }
    }

    // The rules need a few pictures for an order. A second click in that time must know the first one, or it puts the old number back.
    private IReadOnlyList<Order> WaitingMoney
    {
        get
        {
            _givenMoney.RemoveAll(given => Godot.Time.GetTicksMsec() - given.At > MillisecondsToArrive);
            return [.. clock.Waiting, .. _givenMoney.Select(given => given.Order)];
        }
    }

    public void GiveMoney(Order order)
    {
        _givenMoney.Add((order, Godot.Time.GetTicksMsec()));
        Give([order]);
    }

    /// <summary>Who earns little, and why. The page asks often, so the answer stays for a moment.</summary>
    public IReadOnlyList<(Entity Person, LowPayCause Cause)> LowPays
    {
        get
        {
            if (_lowAt != world.Now / LowStays)
            {
                (_lowAt, _low) = (world.Now / LowStays, LowPay.All(world, Wood));
            }

            // Somebody can die or leave in that moment.
            return [.. _low.Where(item => world.Has<Terra.Sim.Citizens.Citizen>(item.Person))];
        }
    }

    private const int LowStays = 5 * Terra.Sim.Core.World.TicksPerSecond;
    private const ulong MillisecondsToArrive = 1_000;
    private const ulong MillisecondsToKeep = 500;
    private (Entity Store, Good Open, int Orders, ulong At, IReadOnlyList<PriceRow> Rows) _priced;
    private readonly List<(Order Order, ulong At)> _givenMoney = [];
    private long _lowAt = -1;
    private IReadOnlyList<(Entity Person, LowPayCause Cause)> _low = [];

    public void HoldFeast()
    {
        Give([new HoldFeast()]);
        Say(texts["said.feast"]);
    }

    /// <summary>The player takes a market to the pointer.</summary>
    public void PlaceMarket()
    {
        ClosePages();
        Hold(Culture.PeopleOf(world).First(Role.Market));
    }
}
