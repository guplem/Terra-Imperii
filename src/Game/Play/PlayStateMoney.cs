using Terra.Play.Keys;
using Terra.Play.Money;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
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

    public CoinSheet Coins => CoinSheet.Of(world, texts, clock.Waiting);

    /// <summary>What this step of a control would change.</summary>
    public string MoreOf(CoinLever lever, int step) => CoinSheet.StepMore(world, texts, clock.Waiting, lever, step);

    public void Choose(CoinLever lever, int step)
    {
        if (CoinSheet.BudgetOf(world, clock.Waiting)[lever] != step)
        {
            Give([new ChooseCoins(lever, step)]);
        }
    }

    /// <summary>What this place pays, with the orders that still wait, or null.</summary>
    public PayRow? PayOf(Entity place) => PaySheet.Of(world, WaitingPays, place);

    /// <summary>What the city pays for each work that it has.</summary>
    public IReadOnlyList<PayRow> Pays => PaySheet.City(world, WaitingPays);

    public void Pay(PayRow row) => GivePay(PaySheet.OrderOf(row));

    /// <summary>The place gets the numbers of the city back, or it keeps the numbers of now.</summary>
    public void TurnPay(PayRow row) => GivePay(row.IsOwn ? new ChooseOwnPay(row.Place, null) : PaySheet.OrderOf(row));

    /// <summary>This place pays for each thing or for the day, with the same worth.</summary>
    public void TurnWay(Entity place, PayWay way)
    {
        if (PayOf(place) is { } row && row.Rate.Way != way)
        {
            Pay(row.Turned);
        }
    }

    // The rules need a few pictures for an order. A second click in that time must know the first one, or it puts the old number back.
    private IReadOnlyList<Order> WaitingPays
    {
        get
        {
            _givenPays.RemoveAll(given => Godot.Time.GetTicksMsec() - given.At > MillisecondsToArrive);
            return [.. clock.Waiting, .. _givenPays.Select(given => given.Order)];
        }
    }

    private void GivePay(Order order)
    {
        _givenPays.Add((order, Godot.Time.GetTicksMsec()));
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
    private readonly List<(Order Order, ulong At)> _givenPays = [];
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
