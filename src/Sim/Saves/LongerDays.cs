namespace Terra.Sim.Saves;

/// <summary>
/// Until format 39, a day had 6,000 ticks. Now it has 9,000. This makes the times of an old save half as long again, so the
/// city wakes up at the same hour of the same day.
/// </summary>
/// <remarks>The numbers are those of that moment. A later change of the calendar needs a step of its own, and this one stays.</remarks>
internal static class LongerDays
{
    private const string Rules = "Terra.Sim.";

    // Times in the calendar: a date, or something that lasts for a part of a day. The time until now gets longer with the day.
    private static readonly string[] Dates =
    [
        "Achievements.Earned.At", "Achievements.SafeTime.Since", "Achievements.Won.At",
        "Buildings.Demolition.Since", "Buildings.FirstSite.Since", "Buildings.Site.Since",
        "Cities.Planning.CityPlan.NoPlaceUntil", "Cities.Planning.CityPlan.Since",
        "Deals.Deal.Since", "Deals.DealReply.At", "Deals.LastProposal.At", "Deals.Promise.Due", "Deals.Promise.Next",
        "Diplomacy.Agreement.Next", "Diplomacy.Grievance.Since", "Diplomacy.Journey.Since",
        "Diplomacy.Relation.LastMessage", "Diplomacy.Relation.NextAsk", "Diplomacy.Relation.NextDig", "Diplomacy.Relation.NextOffer",
        "Diplomacy.Relation.NextPresent", "Diplomacy.Relation.Since", "Diplomacy.SharedView.Until", "Diplomacy.StoreNews.Seen", "Diplomacy.War.Since",
        "Families.EmptyBeds.Next", "Families.EmptyBeds.Since", "Families.Grief.Since", "Families.Leaving.Since",
        "Farming.Plot.SownAt", "Forests.Stump.Since", "Goods.Pile.Since",
        "Herding.Flock.DrankAt", "Herding.Flock.Until", "Herding.WildHerd.Settled",
        "History.Mark.At", "History.Mark.Until", "History.Sample.At", "Homes.Hearth.LitUntil", "Homes.OwnLogs.Since",
        "Knowledge.CityKnowledge.TradeAt", "Knowledge.Learning.At", "Knowledge.Learning.LostAt",
        "Lives.Farewell.Since", "Lives.Grave.Died", "Lives.Grave.Laid", "Lives.LifeLine.At", "Living.Garment.Until",
        "Money.Chest.FeastAt", "Money.Chest.PaySince", "Money.Chest.SaleSince", "Money.Chest.ShopsSince", "Money.NearShops.Asked",
        "Moods.Mood.IdleSince", "Moods.Mood.LowSince", "Notices.Notice.Since", "Notices.Notice.Until", "Pastimes.Joy.At",
        "Swimming.Wet.Until", "Transport.Beast.FedUntil", "Wilds.Wild.Picked", "Work.Full.Since", "Work.Job.Until",
    ];

    // Times that no calendar changes: a movement, a blow, or the age of a body and of a young tree. The time until now stays.
    private static readonly string[] Moments =
    [
        "Actions.Doing.Since", "Actions.Doing.Until", "Actions.Stay.Until", "Citizens.Citizen.Born",
        "Combat.Aggressor.Last", "Combat.Duty.Seen", "Combat.Duty.Since", "Combat.Fighter.At", "Combat.Fighter.BusyUntil", "Combat.Flight.Since", "Combat.Wound.Since",
        "Diplomacy.Raid.Since", "Families.Family.LastBirth", "Families.Traveller.Came", "Families.Traveller.Stood", "Forests.Sapling.Since",
        "Herding.WildHerd.Since", "Herding.WildHerd.Until", "Hunting.FlyingSpear.Lands", "Hunting.FlyingSpear.Since",
        "Hunting.FlyingStone.Lands", "Hunting.FlyingStone.Since", "Hunting.Prey.Falls",
        "Money.Pay.At", "Money.Stint.Since", "Orders.PendingOrder.Tick", "Orders.RefusedOrder.Tick", "Paths.Detour.Since", "Paths.WayNews.Tick",
    ];

    /// <summary>Each field that is a time. A test looks if one is missing.</summary>
    internal static IEnumerable<string> Known => [.. Dates, .. Moments, "Lives.Grave.Born"];

    public static void Stretch(SavedWorld saved)
    {
        var (before, now) = (saved.Now, Long(saved.Now));

        // The age at the death stays. It comes first, because it needs the old day of the death.
        Change(saved, "Lives.Grave", grave => grave["Born"] = Long((long)grave["Died"]!) - ((long)grave["Died"]! - (long)grave["Born"]!));
        foreach (var name in Dates)
        {
            Change(saved, name, Long);
        }
        foreach (var name in Moments)
        {
            // Such a time can also say "without an end" or "not yet".
            var canBeNone = name.EndsWith("Until", StringComparison.Ordinal) || name.EndsWith("Seen", StringComparison.Ordinal) || name.EndsWith("Stood", StringComparison.Ordinal);
            Change(saved, name, time => time == long.MinValue || (canBeNone && time <= 0) ? time : time + (now - before));
        }

        // The wool, the work of a tool and the last meals are ticks too, but not the time of a thing.
        Change(saved, "Herding.Flock.Fleece", Part);
        Amounts(saved, "Work.ToolWear", "Ticks", Part);
        Amounts(saved, "Homes.Table", "Last", Part);

        // The seconds of the last look at each place, or -1 for now.
        Change(saved, "Sight.SightPart", part => part["Looks"] = part["Looks"] is int[] looks ? Array.ConvertAll(looks, look => look > 0 ? (int)Long(look - 1) + 1 : look) : null);
        saved.Now = now;
    }

    // The lowest number means "never", and it has no half.
    private static long Long(long time) => time == long.MinValue ? time : time + (time / 2);

    // An amount is a smaller number than a time.
    private static long Part(long ticks) => Math.Clamp(Long(ticks), int.MinValue, int.MaxValue);

    internal static void Change(SavedWorld saved, string name, Func<long, long> change)
    {
        var dot = name.LastIndexOf('.');
        var field = name[(dot + 1)..];
        Change(saved, name[..dot], thing => thing[field] = change((long)thing[field]!));
    }

    internal static void Amounts(SavedWorld saved, string kind, string field, Func<long, long> change) => Change(saved, kind, thing =>
    {
        var amounts = (SavedThing)thing[field]!;
        amounts["_of"] = new SavedAmounts([.. ((SavedAmounts)amounts["_of"]!).Items.Select(item => (item.Name, change(item.Amount)))]);
    });

    // Not each old save has the kind.
    internal static void Change(SavedWorld saved, string kind, Action<SavedThing> change)
    {
        foreach (var known in saved.Kinds.Where(known => known.Name == Rules + kind))
        {
            saved.Things[known].ForEach(change);
        }
    }
}
