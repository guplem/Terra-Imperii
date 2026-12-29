namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the one window of all deals. A peace has a length, and before it lasted one year. A no keeps what we asked for, and no more
/// the price of the neighbor, which comes as an offer of its own. A present is a deal that asks for nothing, and our people carry it.
/// </summary>
internal static class OneWindow
{
    private const string Part = "Terra.Sim.Deals.DealPart";
    private const string Bond = "Terra.Sim.Deals.Deal";
    private const string Word = "Terra.Sim.Deals.Promise";
    private const string Debt = "Terra.Sim.Diplomacy.Agreement";
    private const string Gift = "Terra.Sim.Orders.SendGift";

    public static void Open(SavedWorld saved)
    {
        LeaveToUs(saved);
        if (Has(saved, Part))
        {
            saved.AddField(Part, "Seasons", part => $"{part["Kind"]}" == "Peace" ? 4L : 0L);
        }
        if (Has(saved, Word))
        {
            saved.AddField(Word, "Extra", _ => 0L);
        }
        if (Has(saved, Bond))
        {
            saved.AddField(Bond, "IsAnswer", _ => 0L);
            saved.AddField(Bond, "LostGives", _ => null);
            saved.AddField(Bond, "LostGets", _ => null);
        }
        // An order that nobody carried out yet, or that the rules refused, still holds the old kind.
        foreach (var kind in (string[])["Terra.Sim.Orders.PendingOrder", "Terra.Sim.Orders.RefusedOrder"])
        {
            saved.Remove(kind, All(saved, kind).Where(item => (item.Thing["Order"] as SavedThing)?.Kind.Name == Gift).Select(item => item.Id).ToHashSet());
        }
        foreach (var old in (string[])["Terra.Sim.Deals.DealReply", Gift])
        {
            if (Has(saved, old))
            {
                saved.Drop(old);
            }
        }
    }

    // Before, the carriers of the neighbor came for goods that we gave for nothing. Our people bring them now, and nobody goes two times.
    private static void LeaveToUs(SavedWorld saved)
    {
        var deals = All(saved, Bond).ToDictionary(item => item.Id, item => item.Thing);
        var presents = All(saved, Word).Where(item => (long)item.Thing["Giver"]! == 0 && deals.TryGetValue((long)item.Thing["Deal"]!, out var deal) && IsPresent(deal)).Select(item => item.Id).ToHashSet();
        saved.Remove(Debt, All(saved, Debt).Where(item => presents.Contains((long)item.Thing["Reason"]!)).Select(item => item.Id).ToHashSet());
    }

    // The first city gives, gets nothing, and there is no peace in it.
    private static bool IsPresent(SavedThing deal)
    {
        var isFrom = (long)deal["From"]! == 0;
        return Items(deal[isFrom ? "Gets" : "Gives"]).Length == 0 && !Items(deal[isFrom ? "Gives" : "Gets"]).Any(part => $"{((SavedThing)part!)["Kind"]}" == "Peace");
    }

    private static object?[] Items(object? parts) => (object?[])((SavedThing)parts!)["_items"]!;

    private static bool Has(SavedWorld saved, string name) => saved.Kinds.Any(kind => kind.Name == name);

    private static (long Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things.Count > 0 && store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things))];
}
