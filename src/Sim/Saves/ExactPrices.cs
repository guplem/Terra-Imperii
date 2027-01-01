namespace Terra.Sim.Saves;

/// <summary>The step of the saves for one price for each good: see <see cref="SaveSteps"/>. Each player keeps the prices of now.</summary>
internal static class ExactPrices
{
    private const string Budget = "Terra.Sim.Money.Budget";
    private const string Day = "Terra.Sim.Money.PurseDay";
    private const string Near = "Terra.Sim.Money.NearShops";
    private const string Order = "Terra.Sim.Orders.ChooseCoins";
    private const string Lever = "Terra.Sim.Money.CoinLever";

    // Cheap, normal and dear, in percent of the usual price.
    private static readonly int[] Steps = [75, 100, 125];

    // The usual prices of that time, for each of the three old controls.
    private static readonly (string Control, string Good, int Coins)[] Usual =
    [
        ("Food", "Bread", 4), ("Food", "Grain", 12), ("Food", "Berries", 8), ("Food", "Greens", 8), ("Fuel", "Wood", 8),
        ("Comfort", "Pot", 16), ("Comfort", "Clothes", 40), ("Comfort", "Meat", 12),
    ];

    public static void Set(SavedWorld saved)
    {
        if (Has(saved, Budget))
        {
            saved.AddField(Budget, "Prices", Numbers);
            foreach (var control in Usual.Select(item => item.Control).Distinct())
            {
                saved.DropField(Budget, control);
            }
        }
        if (Has(saved, Day))
        {
            // Nobody wrote which food it was. All food had the same step, so the bread stands for it.
            saved.AddField(Day, "AtBase", day => Amounts(saved, [("Bread", (long)day["Food"]!), ("Wood", (long)day["Fuel"]!), ("Pot", (long)day["Comfort"]!)]));
            saved.AddField(Day, "AtOwn", _ => Amounts(saved, []));
        }
        if (Has(saved, Near))
        {
            // Each home looks again soon, and then it knows the ways.
            foreach (var way in (string[])["FirstWay", "SecondWay", "ThirdWay"])
            {
                saved.AddField(Near, way, _ => 0L);
            }
            foreach (var near in saved.Things[saved.Kinds.First(kind => kind.Name == Near)])
            {
                near["Asked"] = -1L;
            }
        }
        if (Has(saved, Order))
        {
            // An order lives for one tick, so nobody misses it.
            foreach (var gone in (string[])[Order, "Terra.Sim.Orders.PendingOrder", "Terra.Sim.Orders.RefusedOrder"])
            {
                if (Has(saved, gone))
                {
                    saved.Drop(gone);
                }
            }
        }
        if (Has(saved, Lever))
        {
            saved.Drop(Lever);
        }

        SavedThing Numbers(SavedThing budget)
        {
            var own = Usual.Where(item => (long)budget[item.Control]! != 1).ToArray();
            return saved.Make("Terra.Sim.Money.Prices",
                ("Own", Amounts(saved, [.. own.Select(item => (item.Good, 1L))])),
                ("Coins", Amounts(saved, [.. own.Select(item => (item.Good, (long)item.Coins * Steps[Math.Clamp((long)budget[item.Control]!, 0, 2)] / 100))])));
        }
    }

    private static bool Has(SavedWorld saved, string name) => saved.Kinds.Any(kind => kind.Name == name);

    private static SavedThing Amounts(SavedWorld saved, (string Good, long Amount)[] items)
    {
        if (saved.Kinds.FirstOrDefault(kind => kind.Name == "Terra.Sim.Goods.Good") is not { } goods)
        {
            return saved.Make("Terra.Sim.Goods.Amounts", ("_of", new SavedAmounts([])));
        }
        return saved.Make("Terra.Sim.Goods.Amounts", ("_of", new SavedAmounts([.. items.Where(item => item.Amount != 0 && goods.Fields.Contains(item.Good))
            .Select(item => (new SavedName(goods, SavedWorld.Find(goods, item.Good)), Math.Clamp(item.Amount, 0, int.MaxValue)))])));
    }
}
