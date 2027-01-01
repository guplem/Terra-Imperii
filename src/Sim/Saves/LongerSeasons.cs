namespace Terra.Sim.Saves;

/// <summary>
/// Until format 53, a season was one day. Now it has three. The city wakes up at the same hour of the same season and year. A warm season
/// begins again with its first day, so there is time to prepare for the longer winter. A winter goes on with its last day, because the city
/// has only the wood and the food for one.
/// </summary>
/// <remarks>
/// The numbers are those of that moment. <c>Calendar.DaysPerSeason</c> can change later: then a step of its own does the same with the
/// new number, and this one stays.
/// </remarks>
internal static class LongerSeasons
{
    private const int Day = 9_000;
    private const int Days = 3;
    private const int Winter = 3;
    private const int TicksPerSecond = 10;

    /// <summary>A year of the saves before.</summary>
    internal const int OldYear = 4 * Day;

    // A date that the player can read, or something that the seasons change. It stays in its season and its year.
    private static readonly string[] Dates =
    [
        "Achievements.Earned.At", "Achievements.SafeTime.Since", "Achievements.Won.At", "Buildings.Ordered.At",
        "Civilizations.StageReached.At", "Civilizations.StageReached.FeastAt", "Civilizations.StageReached.LitAt",
        "Deals.DealReply.At", "Deals.Promise.Due", "Diplomacy.SharedView.Until", "Farming.Plot.SownAt",
        "History.Mark.At", "History.Mark.Until", "History.Sample.At", "History.Statistics.Since", "Knowledge.Learning.At",
        "Lives.Grave.Laid", "Lives.LifeLine.At", "Living.Garment.Until", "Money.Chest.FeastAt", "Wilds.Wild.Picked",
    ];

    // How long ago something was, or how long it still lasts. That stays the same, so nothing gets old or ends because of the step.
    private static readonly string[] Lengths =
    [
        "Actions.Doing.Since", "Actions.Doing.Until", "Actions.Stay.Until", "Buildings.Demolition.Since", "Buildings.FirstSite.Since",
        "Buildings.Site.Since", "Cheats.CheatNews.Tick", "Cheats.CheatedCity.Since", "Cities.Planning.CityPlan.NoPlaceUntil", "Cities.Planning.CityPlan.Since",
        "Combat.Aggressor.Last", "Combat.Duty.Seen", "Combat.Duty.Since", "Combat.Fighter.At", "Combat.Fighter.BusyUntil", "Combat.Flight.Since", "Combat.Wound.Since",
        "Deals.Deal.Since", "Deals.LastProposal.At", "Deals.OwnOffer.At", "Deals.SaidNo.Until", "Deals.Silence.Until",
        "Diplomacy.Agreement.Next", "Diplomacy.Agreement.Until", "Diplomacy.Grievance.Asked", "Diplomacy.Grievance.Since", "Diplomacy.Journey.Since", "Diplomacy.Raid.Since",
        "Diplomacy.Relation.LastMessage", "Diplomacy.Relation.NextAsk", "Diplomacy.Relation.NextDig", "Diplomacy.Relation.NextOffer",
        "Diplomacy.Relation.NextPresent", "Diplomacy.Relation.Since", "Diplomacy.StoreNews.Seen", "Diplomacy.War.Since",
        "Families.EmptyBeds.Next", "Families.EmptyBeds.Since", "Families.Grief.Since", "Families.Leaving.Since", "Families.Traveller.Came", "Families.Traveller.Stood",
        "Goods.Pile.Since", "Herding.Flock.DrankAt", "Herding.Flock.Until", "Herding.WildHerd.Settled", "Herding.WildHerd.Since", "Herding.WildHerd.Until",
        "Homes.Belongings.Since", "Homes.Crockery.Until", "Homes.Hearth.LitUntil", "Homes.HomeChange.Since", "Homes.NoTree.Until", "Homes.OwnLogs.Since",
        "Hunting.FlyingSpear.Lands", "Hunting.FlyingSpear.Since", "Hunting.FlyingStone.Lands", "Hunting.FlyingStone.Since", "Hunting.Prey.Falls",
        "Lives.Farewell.Since", "Money.Chest.PaySince", "Money.Chest.SaleSince", "Money.Chest.ShopsSince", "Money.Dream.Since", "Money.NearShops.Asked",
        "Money.Pay.At", "Money.Stint.Since", "Moods.Mood.IdleSince", "Moods.Mood.LowSince", "Notices.HeardOf.Since", "Notices.Notice.Since", "Notices.Notice.Until",
        "Orders.PendingOrder.Tick", "Orders.RefusedOrder.Tick", "Pastimes.Joy.At", "Paths.Detour.Since", "Paths.WayNews.Tick", "Swimming.Wet.Until", "Transport.Beast.FedUntil",
        "Work.Full.Since", "Work.Idled.Until", "Work.Job.Until", "Work.Lack.Since", "Work.StoreCall.Since", "Work.Waits.Since",
    ];

    // The same for what can have begun before the first day of the game. Its time is then below zero.
    private static readonly string[] Ages = ["Citizens.Citizen.Born", "Families.Family.LastBirth", "Forests.Stump.Since"];

    // The number of a day. What was yesterday is still yesterday.
    private static readonly string[] DayNumbers =
        ["Lives.LifeLine.Last", "Money.Chest.Number", "Money.Income.Number", "Money.Purse.Number", "Money.Till.Number", "Money.ToolPay.Number"];

    /// <summary>Each field that is a time. A test looks if one is missing.</summary>
    internal static IEnumerable<string> Known => [.. Dates, .. Lengths, .. Ages, .. DayNumbers, "Forests.Sapling.Since", "Herding.WildHerd.Day", "Lives.Grave.Born", "Lives.Grave.Died"];

    public static void Begin(SavedWorld saved)
    {
        var (before, now) = (saved.Now, Date(saved.Now));
        var later = now - before;

        // The age at the death stays.
        LongerDays.Change(saved, "Lives.Grave", grave =>
        {
            var (born, died) = ((long)grave["Born"]!, (long)grave["Died"]!);
            (grave["Born"], grave["Died"]) = (Date(died) - (died - born), Date(died));
        });
        Each(Dates, Date);
        Each(Lengths, time => time <= 0 ? time : time + later);
        Each(Ages, time => time == long.MinValue ? time : time + later);
        Each(DayNumbers, day => day < 0 ? day : Small(day + (now / Day) - (before / Day)));

        // The young of this day are there already.
        Each(["Herding.WildHerd.Day"], day => Small(Date(day * Day) / Day));

        // A young tree keeps its size. It grows only in the warm days, and more of them lie behind the city now.
        Each(["Forests.Sapling.Since"], since => FromWarm(Warm(now, Days) - (Warm(before, 1) - Warm(since, 1))));

        // Whoever baked bread for two years did it for two years.
        LongerDays.Change(saved, "Lives.LifeLine", line => line["Days"] = Small((long)line["Days"]! * Days));

        LongerDays.Amounts(saved, "Homes.Table", "Last", time => time <= 0 ? time : Small(time + later));
        LongerDays.Change(saved, "Sight.SightPart", part =>
            part["Looks"] = part["Looks"] is int[] looks ? Array.ConvertAll(looks, look => look > 0 ? (int)Small(look + (later / TicksPerSecond)) : look) : null);
        saved.Now = now;

        void Each(string[] names, Func<long, long> change)
        {
            foreach (var name in names)
            {
                LongerDays.Change(saved, name, change);
            }
        }
    }

    // Some of these are smaller numbers than a time.
    private static long Small(long number) => Math.Clamp(number, int.MinValue, int.MaxValue);

    // The same hour of the same season. It is the first day of a warm season, and the last one of a winter.
    private static long Date(long time)
    {
        if (time < 0)
        {
            return time;
        }
        var (season, hour) = (time / Day, time % Day);
        return (((season * Days) + (season % 4 == Winter ? Days - 1 : 0)) * Day) + hour;
    }

    // The ticks until now with no winter in them, in a calendar with so many days in a season.
    private static long Warm(long time, int days)
    {
        var (year, part) = (4L * days * Day, 3L * days * Day);
        return time < 0 ? time : (time / year * part) + Math.Min(time % year, part);
    }

    private static long FromWarm(long warm)
    {
        const long part = 3L * Days * Day;
        return warm < 0 ? warm : (warm / part * 4 * Days * Day) + (warm % part);
    }
}
