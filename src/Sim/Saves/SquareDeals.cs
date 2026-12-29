namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the square. Who gets the goods of a deal fetches them now. Before, the carriers of the neighbor went both ways for an
/// agreement, and the people of the player brought presents from the store.
/// </summary>
internal static class SquareDeals
{
    private const string Bond = "Terra.Sim.Deals.Deal";
    private const string Word = "Terra.Sim.Deals.Promise";
    private const string Debt = "Terra.Sim.Diplomacy.Agreement";
    private const string Walk = "Terra.Sim.Diplomacy.Journey";
    private const string Why = "Terra.Sim.Core.Refusal";

    public static void Begin(SavedWorld saved)
    {
        if (Has(saved, Bond))
        {
            var (topics, reasons) = (Values(saved, "Terra.Sim.Diplomacy.Topic", "None"), Values(saved, "Terra.Sim.Deals.Objection", "None"));
            saved.AddField(Bond, "Topic", _ => new SavedName(topics, SavedWorld.Find(topics, "None")));
            saved.AddField(Bond, "Why", _ => new SavedName(reasons, SavedWorld.Find(reasons, "None")));
            // The player heard the yes of a running deal long ago.
            saved.AddField(Bond, "IsClosed", deal => $"{deal["State"]}" == "Agreed" ? 1L : 0L);
        }
        Fetch(saved);

        // Nobody waits any more for one messenger, for two deals or for an answer: the list of the square has room for ten.
        foreach (var known in saved.Kinds.Where(kind => kind.Name == Why).ToArray())
        {
            foreach (var old in (string[])["NobodyCanGo", "MessengerOnTheWay", "EnoughDeals", "OfferWaits"])
            {
                if (known.Fields.Contains(old))
                {
                    saved.RenameValue(Why, old, "NotReady");
                }
            }
        }
    }

    // Who already has our goods in the hands brings them home, and they count. Everybody else who was on the way for a deal is free again.
    private static void Fetch(SavedWorld saved)
    {
        var words = All(saved, Word).ToDictionary(item => item.Id, item => item.Thing);
        var debts = All(saved, Debt).Where(item => words.ContainsKey((long)item.Thing["Reason"]!)).ToDictionary(item => item.Id, item => (long)item.Thing["Reason"]!);
        if (debts.Count == 0)
        {
            return;
        }
        var ends = new SortedSet<long>();
        foreach (var (person, walk) in All(saved, Walk).Where(item => $"{item.Thing["Purpose"]}" == "Trade" && debts.ContainsKey((long)item.Thing["Subject"]!)))
        {
            if ((long)((SavedThing)walk["Gets"]!)["Amount"]! == 0)
            {
                // A carrier of theirs who is on the way home brought its load already, and only the news of it is still to come.
                if ($"{walk["Stage"]}" == "Return" && $"{walk["Answer"]}" == "Accept" && words.TryGetValue(debts[(long)walk["Subject"]!], out var word))
                {
                    var whole = Math.Max(1, (long)((SavedThing)((SavedThing)word["Part"]!)["Load"]!)["Amount"]!);
                    var units = (long)word["Extra"]! + (long)((SavedThing)walk["Gives"]!)["Amount"]!;
                    (word["Left"], word["Extra"]) = ((long)word["Left"]! - (units / whole), units % whole);
                }
                ends.Add(person);
                continue;
            }
            var purposes = Values(saved, "Terra.Sim.Diplomacy.Purpose", "Fetch");
            walk["Purpose"] = new SavedName(purposes, SavedWorld.Find(purposes, "Fetch"));
            walk["Subject"] = debts[(long)walk["Subject"]!];
        }
        saved.Remove(Walk, ends);
        saved.Remove(Debt, debts.Keys.ToHashSet());
    }

    // The list of the values of an enum, with this one in it.
    private static SavedKind Values(SavedWorld saved, string name, string value)
    {
        var kind = saved.Kinds.FirstOrDefault(known => known.Name == name);
        if (kind is null)
        {
            kind = new(name, true);
            saved.Kinds.Add(kind);
            saved.Things.Add(kind, []);
        }
        if (!kind.Fields.Contains(value))
        {
            kind.Fields.Add(value);
        }
        return kind;
    }

    private static bool Has(SavedWorld saved, string name) => saved.Kinds.Any(kind => kind.Name == name);

    private static (long Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things.Count > 0 && store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Select(id => (long)id).Zip(store.Things))];
}
