using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Sim.Diplomacy;

/// <summary>Leads the soldiers of the neighbors: those of a raid, and those who defend their own city against an attack.</summary>
public sealed class RaidSystem : ISystem
{
    private const int Interval = 20;

    /// <summary>Two and a half minutes to see the danger and to answer. The way of the soldiers comes on top.</summary>
    private const int GatherTime = 1_500;

    /// <summary>The soldiers begin the way home before the night.</summary>
    private const int GoHome = Clock.NightStart - 200;

    /// <summary>The time at the other city that makes the way worth it.</summary>
    private const int Visit = 800;
    private const int LeastGather = 600;

    /// <summary>With a shorter way than this, the gathering does not need to be shorter.</summary>
    private const int NormalWay = 1_300;
    private const int MostDefenders = 4;
    private const int Alarm = 60_000;

    /// <summary>
    /// The last time of the day when a raid can begin, and how long it gathers. Far away, the soldiers leave earlier. The
    /// player has the same time to answer, because the way is longer.
    /// </summary>
    /// <param name="apart">The way between the two cities as a straight line, in millimetres.</param>
    internal static (int LastStart, int Gather) Times(int apart)
    {
        // Real ways around water and hills took up to 6 ticks for each metre.
        var way = apart / 1_000 * 6;
        var gather = Math.Clamp(GatherTime - (way - NormalWay), LeastGather, GatherTime);
        return (Math.Max(5 * Interval, GoHome - gather - way - Visit), gather);
    }

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (entity, raid) in world.All<Raid>())
        {
            Lead(world, entity, raid);
        }
        foreach (var (city, _) in world.All<City>())
        {
            if (world.All<Raid>().All(item => item.Component.City != city.Id || item.Component.Stage == RaidStage.Plan))
            {
                Defend(world, city.Id);
            }
        }
    }

    private static void Lead(World world, Entity entity, Raid raid)
    {
        if (!Ownership.HasPeople(world, raid.Victim) || !Ownership.HasPeople(world, raid.City))
        {
            Raids.End(world, entity, raid, false);
            return;
        }
        var time = world.Now - raid.Since;
        // Everybody sees the soldiers, so somebody tells them at once that the matter is over. Else they come for nothing.
        // A present can open the doors and leave a small wrong. No army comes through open doors.
        var isOpen = Relations.Of(world, raid.City, raid.Victim).Stance == Stance.Closed && world.TryGet<Grievance>(new(raid.Subject), out var wrong) && Grievances.IsStanding(world, wrong, false) && wrong.Talks != Talks.Promised;
        var times = Times(Aim.Apart(Ownership.Middle(world, raid.City), Outlook.Middle(world, raid.City, raid.Victim)));
        switch (raid.Stage)
        {
            case RaidStage.Gather or RaidStage.March when !isOpen:
                Raids.End(world, entity, raid, false);
                break;
            case RaidStage.Plan:
                if (!isOpen)
                {
                    world.Destroy(entity);
                }
                // Who defends the own home does not go away.
                else if (!Clock.IsWinter(world.Now) && Clock.TimeOfDay(world.Now) < times.LastStart && world.All<Militia>().All(item => item.Component.City != raid.City))
                {
                    Gather(world, entity, raid);
                }
                break;
            case RaidStage.Gather when time >= times.Gather:
                March(world, entity, raid);
                break;
            case RaidStage.March:
                var isBeaten = Ownership.All<Duty>(world, raid.City).Count * 2 < raid.Count;
                if (isBeaten || Clock.TimeOfDay(world.Now) >= GoHome)
                {
                    Raids.End(world, entity, raid, isBeaten);
                }
                break;
        }
    }

    private static void Gather(World world, Entity entity, Raid raid)
    {
        var party = Raids.Party(world, raid.City, raid.Victim);
        if (party.Count < 2)
        {
            return;
        }
        Send(world, party, DutyKind.Defend, Cell.Of(Ownership.Middle(world, raid.City)));
        world.Set(entity, raid with { Stage = RaidStage.Gather, Since = world.Now, Count = party.Count });
    }

    private static void March(World world, Entity entity, Raid raid)
    {
        var goal = Outlook.Door(world, raid.City, raid.Victim)?.Building.Entrance ?? Cell.Of(Outlook.Middle(world, raid.City, raid.Victim));
        Send(world, [.. Ownership.All<Duty>(world, raid.City).Select(item => item.Entity)], DutyKind.Advance, goal);
        world.Set(entity, raid with { Stage = RaidStage.March, Since = world.Now });
        Wars.Begin(world, raid.City, raid.Victim);
    }

    // The own people come when somebody strikes them at home, and go back to work after it.
    private static void Defend(World world, int city)
    {
        var attackers = world.All<Aggressor>().Where(item => item.Component.Victim == city && item.Component.IsFresh(world)
            && Reach.Near(world.Get<Position>(item.Entity), Ownership.Middle(world, city), 2 * Alarm)).Select(item => item.Entity).ToArray();
        var known = world.All<Militia>().FirstOrDefault(item => item.Component.City == city).Entity;
        if (attackers.Length == 0 && known == default)
        {
            return;
        }
        var soldiers = Ownership.All<Duty>(world, city);
        if (attackers.Length == 0)
        {
            foreach (var (person, _) in soldiers)
            {
                Duties.End(world, person);
            }
            world.Destroy(known);
            return;
        }
        if (known == default)
        {
            world.Set(world.Create(), new Militia(city));
        }
        var place = world.Get<Position>(attackers[0]);
        var missing = MostDefenders - soldiers.Count;
        if (missing > 0)
        {
            Send(world, [.. Raids.Ready(world, city).OrderBy(person => Aim.Apart(world.Get<Position>(person), place)).ThenBy(person => person.Id).Take(missing)],
                DutyKind.Defend, Cell.Of(place));
        }
    }

    private static void Send(World world, IReadOnlyList<Entity> people, DutyKind kind, Cell place)
    {
        foreach (var person in people)
        {
            Duties.Start(world, person, new StartDuty(person.Id, kind, 0, new([place])));
        }
    }
}
