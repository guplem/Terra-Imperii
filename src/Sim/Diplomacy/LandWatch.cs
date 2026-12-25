using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>How a computer city finds, keeps and forgets the wrongs on its land.</summary>
internal sealed class LandWatch
{
    private const int Day = Calendar.TicksPerDay;
    private const int PromiseTime = 4 * Day;

    private readonly KnownBorders _borders = new();

    /// <summary>It is a cache, so the whole mind of the cities shares this one.</summary>
    public KnownBorders Borders => _borders;

    public void Look(World world, int city, int other, bool isNewDay)
    {
        // The old claims first: one of them can move to a new building, and then that building is no second wrong.
        foreach (var (entity, wrong) in Grievances.Of(world, city, other))
        {
            Update(world, entity, wrong, isNewDay);
        }
        var known = Grievances.Of(world, city, other).Select(item => item.Grievance.Place).ToHashSet();
        foreach (var building in Outlook.Buildings(world, city, other))
        {
            if (IsGuest(world, city, building) && !known.Contains(building.Id) && !known.Contains(building.First))
            {
                var place = building.Building;
                world.Set(world.Create(), new Grievance(
                    city, other, GrievanceCause.Building, Grievances.ZoneOf(world, city, place.Middle), building.Id, place.Middle,
                    Grievances.Weight(place.Role), Talks.None, world.Now));
            }
        }
    }

    private void Update(World world, Entity entity, Grievance wrong, bool isNewDay)
    {
        if (wrong.Place != 0 && Outlook.Building(world, wrong.Victim, wrong.Offender, wrong.Place) is { } building && IsGuest(world, wrong.Victim, building))
        {
            if (building.IsReady && !wrong.IsBuilt)
            {
                world.Set(entity, wrong with { IsBuilt = true });
            }
            // A promise without work is not kept, and a new building in the same place is no answer.
            else if (wrong.Talks == Talks.Promised && IsBroken(world, wrong, building))
            {
                Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.BrokenPromise, -20, 60);
                world.Set(entity, wrong with { Talks = Talks.Refused, Since = world.Now - (2 * Day) });
            }
            else if (isNewDay && wrong.Talks != Talks.Settled && wrong.Points < Grievances.Weight(building.Building.Role) + 20)
            {
                world.Set(entity, wrong with { Points = wrong.Points + 1 });
            }
            return;
        }
        if (wrong.Place != 0)
        {
            if (Successor(world, wrong) is { } next)
            {
                // One large building can stand in the place of two small ones.
                if (Grievances.Of(world, wrong.Victim, wrong.Offender).Any(item => item.Grievance.Place == next))
                {
                    world.Destroy(entity);
                    return;
                }
                world.Set(entity, wrong with { Place = next });
            }
            else if (wrong.IsBuilt)
            {
                Relations.Remember(world, wrong.Victim, wrong.Offender, RelationPart.Trust, RelationCause.LandReturned, 12);
                Relations.Reconcile(world, wrong.Victim, wrong.Offender);
                world.Set(entity, wrong with { Place = 0 });
                Forgive(world, entity);
            }
            else
            {
                world.Destroy(entity);
                Forgive(world, entity);
            }
        }
        else if (isNewDay)
        {
            var left = wrong.Points - Math.Max(1, wrong.Points / 8);
            if (left > 0)
            {
                world.Set(entity, wrong with { Points = left });
            }
            else
            {
                world.Destroy(entity);
            }
        }
    }

    // A road disturbs nobody.
    private bool IsGuest(World world, int city, KnownBuilding building) =>
        !building.Building.Kind.Open && _borders.For(world, city).At(world, Cell.Of(building.Building.Middle)) == city;

    // Somebody must look: from far, nobody knows if the work goes on.
    private static bool IsBroken(World world, Grievance wrong, KnownBuilding building)
    {
        if (Outlook.IsGone(world, wrong.Victim, building))
        {
            return false;
        }
        var isLate = world.Now - wrong.Since > PromiseTime;
        return Outlook.IsLeaving(world, wrong.Victim, building) is { } isLeaving
            ? isLate || !isLeaving
            : isLate && Outlook.Age(world, wrong.Victim, wrong.At) < world.Now - wrong.Since - PromiseTime;
    }

    // The payment was for the building. Nobody fetches the rest of it when the building is gone.
    private static void Forgive(World world, Entity wrong)
    {
        foreach (var (debt, agreement) in world.All<Agreement>())
        {
            if (agreement.Owed > 0 && agreement.Reason == wrong.Id)
            {
                world.Destroy(debt);
            }
        }
    }

    // The same wrong goes on in another building.
    private int? Successor(World world, Grievance wrong)
    {
        foreach (var building in Outlook.Buildings(world, wrong.Victim, wrong.Offender))
        {
            if (building.Building.Covers(Cell.Of(wrong.At)) && IsGuest(world, wrong.Victim, building))
            {
                return building.Id;
            }
        }
        return null;
    }
}
