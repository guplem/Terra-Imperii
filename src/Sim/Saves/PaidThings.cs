namespace Terra.Sim.Saves;

/// <summary>The step of the saves for the pay for each thing: see <see cref="SaveSteps"/>.</summary>
internal static class PaidThings
{
    public static void Change(SavedWorld saved)
    {
        const string Budget = "Terra.Sim.Money.Budget";
        const string Lever = "Terra.Sim.Money.CoinLever";
        const string Stint = "Terra.Sim.Money.Stint";
        const string Day = "Terra.Sim.Money.PurseDay";
        if (saved.Kinds.Any(kind => kind.Name == Budget))
        {
            saved.DropField(Budget, "Pay");
            saved.DropField(Budget, "First");
            saved.Drop("Terra.Sim.Money.WorkPart");
        }
        if (saved.Kinds.Any(kind => kind.Name == Lever))
        {
            // The lever of the tax is the last one now. An order lives for one tick, so nobody misses it.
            foreach (var gone in (string[])["Terra.Sim.Orders.ChooseCoins", Lever, "Terra.Sim.Orders.PendingOrder", "Terra.Sim.Orders.RefusedOrder"])
            {
                if (saved.Kinds.Any(kind => kind.Name == gone))
                {
                    saved.Drop(gone);
                }
            }
        }
        if (saved.Kinds.Any(kind => kind.Name == Stint))
        {
            saved.Drop(Stint);
        }
        if (saved.Kinds.Any(kind => kind.Name == Day))
        {
            saved.AddField(Day, "Usual", day => day["Work"]);
        }
    }
}
