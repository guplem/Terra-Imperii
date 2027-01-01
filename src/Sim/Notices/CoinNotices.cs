using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Sim.Notices;

/// <summary>The two notices about the chest: it falls, or it can pay a feast. Nobody suffers from either.</summary>
internal static class CoinNotices
{
    public static void Look(World world, Findings findings)
    {
        if (CoinRules.Of(world) is not { SaleSince: >= 0 } chest)
        {
            return;
        }
        if (chest is { Percent: >= PayPart.Usual, ShortIn: > 0 } && !Grows(chest))
        {
            findings.Add(NoticeKind.ChestFalls, Severity.Warning, chest.ShortIn, Markets(world));
        }
        // In its first year, each chest is full.
        else if (world.Now >= chest.SaleSince + Calendar.FourDays && CityFeast.Check(world) == Refusal.None)
        {
            findings.Add(NoticeKind.ChestFull, Severity.Info, 1, Markets(world));
        }
    }

    // The forecast repeats the last days. When the season turns, it can be wrong, and a chest that grows is no reason to worry.
    private static bool Grows(Chest chest) => chest.Past.Items is [.., var before, _] && chest.Coins > before.Chest;

    /// <summary>The markets of the first city. All words about the coins point there.</summary>
    internal static int[] Markets(World world) =>
        [.. Shops.All(world, Ownership.FirstCity).Where(place => Shops.IsCounter(world, place)).Select(place => place.Id)];
}
