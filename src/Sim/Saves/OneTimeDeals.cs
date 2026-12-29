namespace Terra.Sim.Saves;

/// <summary>
/// The save step for a world where nothing repeats: before, a trade went on each day, and a deal could bring goods in each season.
/// Both end here with no blame. What a city already has stays, and each person on the way goes home.
/// </summary>
internal static class OneTimeDeals
{
    private const string Debt = "Terra.Sim.Diplomacy.Agreement";
    private const string Walk = "Terra.Sim.Diplomacy.Journey";
    private const string Bond = "Terra.Sim.Deals.Deal";
    private const string Word = "Terra.Sim.Deals.Promise";
    private const string Mind = "Terra.Sim.Knowledge.CityKnowledge";
    private const string News = "Terra.Sim.Notices.Notice";
    private const string Reply = "Terra.Sim.Deals.DealReply";

    /// <summary>A day of 9,000 ticks. It is written here, because the calendar can change again.</summary>
    private const long Day = 9_000;

    private static readonly string[] Repeating = ["Tribute", "Trade"];

    public static void End(SavedWorld saved)
    {
        // Before the things go: who traded with the player each day or in each season.
        long[] partners = [.. All(saved, Debt).Where(item => (long)item.Thing["Owed"]! == 0 && (long)item.Thing["IsAgreed"]! != 0).Select(item => Partner(item.Thing, "Carrier", "Partner"))
            .Concat(All(saved, Word).Where(item => IsRepeating(item.Thing["Part"])).Select(item => Partner(item.Thing, "Giver", "Taker"))).Where(city => city != 0).Distinct().Order()];
        // The deals first: a payment of each season has its own debt for the carriers.
        var gone = Remove(saved, Bond, deal => Is(deal, "State", "Offered") && (Repeats(deal["Gives"]) || Repeats(deal["Gets"])));
        var paid = Remove(saved, Word, promise => IsRepeating(promise["Part"]));
        gone.UnionWith(Remove(saved, Debt, debt => (long)debt["Owed"]! == 0 || paid.Contains((long)debt["Reason"]!)));
        Remove(saved, Reply, reply => Repeats(reply["Gives"]) || Repeats(reply["Gets"]) || Repeats(reply["About"]));
        foreach (var (_, deal) in All(saved, Bond))
        {
            foreach (var side in (string[])["Gives", "Gets"])
            {
                var parts = (SavedThing)deal[side]!;
                parts["_items"] = ((object?[])parts["_items"]!).Where(part => !IsRepeating(part)).ToArray();
            }
        }
        // A deal with no other part is over, and its price is paid.
        var open = All(saved, Word).Select(item => (long)item.Thing["Deal"]!).ToArray();
        var over = Remove(saved, Bond, deal => Is(deal, "State", "Agreed"), id => !open.Contains(id));
        Remove(saved, "Terra.Sim.Deals.OldWrong", wrong => over.Contains((long)wrong["Deal"]!));
        SendHome(saved, gone);
        ForgetFeelings(saved);
        if (saved.Kinds.Any(kind => kind.Name == Debt))
        {
            saved.DropField(Debt, "IsAgreed");
            saved.DropField(Debt, "Done");
            saved.AddField(Debt, "Until", _ => saved.Now + (8 * Day));
        }
        if (saved.Kinds.Any(kind => kind.Name == Word))
        {
            saved.DropField(Word, "Next");
        }
        if (saved.Kinds.Any(kind => kind.Name == Mind))
        {
            saved.DropField(Mind, "TradeAt"); // Each load teaches now, and not each day.
        }
        foreach (var city in partners)
        {
            Tell(saved, city);
        }
        // Nothing has these values any more. A save names each value of an enum, so the names must go too.
        Rename(saved, "Terra.Sim.Deals.DealKind", "Goods", Repeating);
        Rename(saved, "Terra.Sim.Diplomacy.Purpose", "Trade", "OfferTrade");
        Rename(saved, "Terra.Sim.Diplomacy.RelationCause", "Exchanges", "KeptAgreement", "BrokenAgreement", "Agreements");
    }

    // The neighbor of the player, or 0 when the player has no part in it.
    private static long Partner(SavedThing thing, string one, string two) => (long)thing[one]! == 0 ? (long)thing[two]! : (long)thing[two]! == 0 ? (long)thing[one]! : 0;

    // Goods that stop with no word would look like a fault. The notice stands at the neighbor, and its click opens the page.
    private static void Tell(SavedWorld saved, long city)
    {
        if (All(saved, "Terra.Sim.Cities.City").FirstOrDefault(item => item.Id == city).Thing is not { } neighbor)
        {
            return;
        }
        (string Name, object? Value)[] fields =
        [
            ("Kind", Value(saved, "Terra.Sim.Notices.NoticeKind", "TradeStopped")), ("Severity", Value(saved, "Terra.Sim.Notices.Severity", "Info")), ("At", neighbor["Middle"]),
            ("Place", 0L), ("Count", 1L), ("Since", saved.Now), ("Until", saved.Now + Day), ("City", city), ("Piece", Value(saved, "Terra.Sim.Knowledge.Piece", "None")), ("Then", 0L),
        ];
        var order = saved.Kinds.FirstOrDefault(kind => kind.Name == News)?.Fields;
        var notice = saved.Make(News, order is null ? fields : [.. order.Select(name => fields.Single(field => field.Name == name))]);
        var store = saved.Stores.Find(item => item.Things[0].Kind.Name == News);
        if (store.Ids is null)
        {
            saved.Stores.Add(store = ([], []));
        }
        store.Ids.Add(saved.NextId++);
        store.Things.Add(notice);
    }

    private static SavedName Value(SavedWorld saved, string type, string value)
    {
        var kind = saved.Kinds.FirstOrDefault(kind => kind.Name == type);
        if (kind is null)
        {
            saved.Kinds.Add(kind = new(type, true));
            saved.Things[kind] = [];
        }
        return Named(kind, value);
    }

    // Whoever walks for something that is over turns around. A carrier can have goods in the hands, and brings them home.
    private static void SendHome(SavedWorld saved, SortedSet<long> gone)
    {
        foreach (var (_, walk) in All(saved, Walk))
        {
            if (Is(walk, "Purpose", "OfferTrade") || (gone.Contains((long)walk["Subject"]!) && $"{walk["Purpose"]}" is "Trade" or "Propose"))
            {
                Set(walk, "Purpose", "Trade");
                Set(walk, "Stage", "Return");
                Set(walk, "Answer", "None");
                Set(walk, "Tone", "None");
                walk["Subject"] = 0L;
                walk["Since"] = saved.Now;
            }
        }
    }

    // A kept trade is a kept word, so its trust stays. Missing goods are forgiven, and a trade that does not go on is no fact.
    private static void ForgetFeelings(SavedWorld saved)
    {
        foreach (var (_, relation) in All(saved, "Terra.Sim.Diplomacy.Relation"))
        {
            var reasons = (SavedThing)relation["Reasons"]!;
            var items = ((object?[])reasons["_items"]!).Cast<SavedThing>().ToList();
            items.RemoveAll(item => Is(item, "Cause", "Agreements") || Is(item, "Cause", "BrokenAgreement"));
            if (items.Find(item => Is(item, "Cause", "KeptAgreement")) is { } kept)
            {
                if (items.Find(item => Is(item, "Cause", "KeptDeal")) is { } deal)
                {
                    deal["Tenths"] = Math.Min((long)deal["Tenths"]! + (long)kept["Tenths"]!, 300);
                    items.Remove(kept);
                }
                else
                {
                    // The list has the order of the causes, and this one is the last one of the trust.
                    Set(kept, "Cause", "KeptDeal");
                    items.Remove(kept);
                    items.Insert(items.FindLastIndex(item => Is(item, "Part", "Trust")) + 1, kept);
                }
            }
            reasons["_items"] = items.ToArray<object?>();
        }
    }

    private static bool Repeats(object? parts) => parts is SavedThing list && ((object?[])list["_items"]!).Any(IsRepeating);

    private static bool IsRepeating(object? part) => Repeating.Contains($"{((SavedThing)part!)["Kind"]}");

    private static bool Is(SavedThing thing, string field, string value) => $"{thing[field]}" == value;

    private static void Set(SavedThing thing, string field, string value)
    {
        thing[field] = Named(((SavedName)thing[field]!).Kind, value);
    }

    private static SavedName Named(SavedKind kind, string value)
    {
        // An older game did not know this name.
        if (!kind.Fields.Contains(value))
        {
            kind.Fields.Add(value);
        }
        return new(kind, SavedWorld.Find(kind, value));
    }

    private static (long Id, SavedThing Thing)[] All(SavedWorld saved, string kind) =>
        [.. saved.Stores.Where(store => store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Select((id, i) => ((long)id, store.Things[i])))];

    private static SortedSet<long> Remove(SavedWorld saved, string kind, Func<SavedThing, bool> isGone, Func<long, bool>? isGoneToo = null)
    {
        SortedSet<long> gone = [.. All(saved, kind).Where(item => isGone(item.Thing) && isGoneToo?.Invoke(item.Id) != false).Select(item => item.Id)];
        saved.Remove(kind, gone);
        return gone;
    }

    private static void Rename(SavedWorld saved, string type, string name, params string[] old)
    {
        foreach (var known in saved.Kinds.Where(kind => kind.Name == type))
        {
            for (var i = 0; i < known.Fields.Count; i++)
            {
                known.Fields[i] = old.Contains(known.Fields[i]) ? name : known.Fields[i];
            }
        }
    }
}
