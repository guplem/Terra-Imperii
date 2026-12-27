using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Sim.Notices;

/// <summary>The two notices about the chest: it falls, or it can pay a feast. Nobody suffers from either.</summary>
internal static class CoinNotices
{
    public static void Look(World world, Action<NoticeKind, Severity, Position, int, int> add)
    {
        if (CoinRules.Of(world) is not { SaleSince: >= 0 } chest)
        {
            return;
        }
        if (chest is { Percent: 100, ShortIn: > 0 })
        {
            add(NoticeKind.ChestFalls, Severity.Warning, Ownership.Middle(world, Ownership.FirstCity), chest.ShortIn, 0);
        }
        // In its first year, each chest is full.
        else if (world.Now >= chest.SaleSince + Calendar.TicksPerYear && CityFeast.Check(world) == Refusal.None)
        {
            add(NoticeKind.ChestFull, Severity.Info, Ownership.Middle(world, Ownership.FirstCity), 1, 0);
        }
    }
}
