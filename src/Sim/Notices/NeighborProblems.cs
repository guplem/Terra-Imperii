using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Sight;

namespace Terra.Sim.Notices;

/// <summary>What the neighbors want from the city.</summary>
public static class NeighborProblems
{
    private const int City = Ownership.FirstCity;

    internal static void Look(World world, Territory territory, Findings findings)
    {
        int[] guests = [.. Ownership.All<Building>(world, City).Where(item => territory.Host(world, item.Entity) is { } host && Ownership.HasPeople(world, host)).Select(item => item.Entity.Id)];
        if (guests.Length > 0)
        {
            findings.Add(NoticeKind.OnForeignLand, Severity.Warning, guests.Length, guests);
        }
        Soldiers(world, findings);
    }

    /// <summary>One notice for each messenger who waits for an answer now. It is there from the arrival until the answer or the way home.</summary>
    public static IEnumerable<Notice> Messengers(World world)
    {
        foreach (var (person, journey) in world.All<Journey>())
        {
            if (journey is not { Host: City, Stage: Stage.Wait, Answer: Choice.None })
            {
                continue;
            }
            var severity = journey.Purpose switch
            {
                // After these, silence closes the doors.
                Purpose.Warn or Purpose.WarnOfTrees or Purpose.Threaten or Purpose.ThreatenForHarm => Severity.Danger,
                Purpose.Complain or Purpose.ComplainOfTrees or Purpose.ComplainOfViolence or Purpose.ComplainOfDeal => Severity.Warning,
                _ => Severity.Info,
            };
            yield return new(NoticeKind.MessengerWaits, severity, world.Get<Position>(person), person.Id, 1, journey.Since, 0, Ownership.Of(world, person));
        }
    }

    private static void Soldiers(World world, Findings findings)
    {
        foreach (var (_, raid) in world.All<Raid>())
        {
            var soldiers = raid.Victim == City ? Ownership.All<Combat.Duty>(world, raid.City) : [];
            if (soldiers.Count == 0)
            {
                continue;
            }

            // Only the ones that we see. In the fog, a click finds our own store, where they want to go.
            int[] seen = [.. soldiers.Where(item => Sights.Of(world, City, item.Entity) == View.Seen).Select(item => item.Entity.Id)];
            findings.Add(raid.Stage == RaidStage.March ? NoticeKind.SoldiersCome : NoticeKind.SoldiersGather, Severity.Danger, soldiers.Count, seen,
                seen.Length > 0 ? null : Ownership.Middle(world, City), raid.City);
            return;
        }
    }
}
