using Terra.Play.Keys;
using Terra.Play.Money;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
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
