using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Notices;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// How the first city makes peace with goods. A person carries a gift to a city with closed doors. It pays for the
/// trees and for people who got hurt, and the doors open when nothing is left. So the player can always act today, and waits for no messenger.
/// </summary>
public static class Amends
{
    /// <summary>A full load of a good is worth this. See <see cref="Market.Value"/>.</summary>
    private const int FullLoad = 12;

    /// <summary>About how many full loads still pay for the wrongs. With none left, one gift still opens the doors.</summary>
    public static int GiftsLeft(World world, int victim, int offender)
    {
        var points = Debts(world, victim, offender).Sum(item => item.Grievance.Points - Grievances.FewTrees);
        var load = Worth(world, victim, FullLoad);
        return Math.Max(1, (points + load - 1) / load);
    }

    /// <summary>
    /// Our building still stands on their land, and nobody paid for it. No gift changes that. It is the truth: a gift also
    /// tells them that a building is gone.
    /// </summary>
    public static bool IsBlocked(World world, int victim, int offender) =>
        Grievances.Of(world, victim, offender).Any(item => item.Grievance is { Cause: GrievanceCause.Building, Talks: not Talks.Settled } && Grievances.BuildingOf(world, item.Grievance) != null);

    /// <summary>The gift is in the store of the city.</summary>
    internal static void Give(World world, int victim, int offender, Load goods)
    {
        if (Relations.Of(world, victim, offender).Stance != Stance.Closed)
        {
            return;
        }
        Outlook.HearWhatIsGone(world, victim, offender);
        var worth = Worth(world, victim, goods.Amount * Market.Value(goods.Good));
        foreach (var (entity, wrong) in Debts(world, victim, offender))
        {
            var paid = Math.Min(worth, wrong.Points - Grievances.FewTrees);
            var points = wrong.Points - paid;
            worth -= paid;
            world.Set(entity, wrong with { Points = points, Talks = points <= Grievances.FewTrees ? Talks.Settled : wrong.Talks });
        }
        if (Grievances.Of(world, victim, offender).Any(item => Grievances.IsOpen(world, item.Grievance)))
        {
            return;
        }
        Relations.Change(world, victim, offender, relation => relation with { Stance = Stance.Open, Since = world.Now, NextOffer = 0 });
        Relations.Reconcile(world, victim, offender);
        News.Report(world, NoticeKind.DoorsOpened, Severity.Info, Ownership.Middle(world, victim), city: offender, neighbor: victim);
    }

    private static (Entity Entity, Grievance Grievance)[] Debts(World world, int victim, int offender) =>
    [
        .. Grievances.Of(world, victim, offender)
            .Where(item => item.Grievance.Cause != GrievanceCause.Building && Grievances.IsOpen(world, item.Grievance))
            .OrderByDescending(item => item.Grievance.Points).ThenBy(item => item.Entity.Id),
    ];

    // The same price as in Market.Price: a greedy city wants more goods for the same wrong.
    private static int Worth(World world, int city, int value) =>
        Math.Max(1, value * Market.PointsForLoad / (FullLoad * (50 + Character.Of(world, city).Greed)));
}
