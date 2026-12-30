using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>How far a raid is.</summary>
public enum RaidStage : byte
{
    /// <summary>The city decided it. The soldiers begin on the next morning.</summary>
    Plan,

    /// <summary>The soldiers fetch weapons at home. Everybody can see them.</summary>
    Gather,

    /// <summary>They are on the way or in the other city. From now on there is a war.</summary>
    March,
}

/// <summary>
/// Soldiers of a city who come because of a wrong that nobody made good. It is the component of its own entity.
/// </summary>
/// <param name="City">The city that sends them.</param>
/// <param name="Victim">The city that they attack.</param>
/// <param name="Subject">The number of the grievance.</param>
/// <param name="Stage">How far the raid is.</param>
/// <param name="Since">The tick when the stage began.</param>
/// <param name="Count">The soldiers at the start. When most of them are gone, the others go home.</param>
public sealed record Raid(int City, int Victim, int Subject, RaidStage Stage, long Since, int Count = 0);

/// <summary>The people of a city defend it against somebody who strikes them at home. It is the component of its own entity.</summary>
public sealed record Militia(int City);

/// <summary>Begins and ends raids. A raid is always the end of a long quarrel, and the player can end it on each day.</summary>
public static class Raids
{
    /// <summary>A city with fewer adults has nobody to send.</summary>
    private const int LeastAdults = 8;
    private const int LeastParty = 2;
    private const int MostParty = 5;

    /// <summary>A neighbor with more fear than this does not dare it.</summary>
    private const int Dares = 40;

    /// <summary>As long as the last fight is so fresh in the memory, there is no new one. It is about two years.</summary>
    private const int Tired = 8;
    private const int FearAfterWin = 16;
    private const int FearAfterLoss = 35;

    /// <summary>The raid of one city against the other one, or null.</summary>
    public static Raid? Of(World world, int city, int victim) => Find(world, city, victim)?.Raid;

    // Somebody already sends soldiers to this city.
    private static bool IsAny(World world, int victim) => world.All<Raid>().Any(item => item.Component.Victim == victim);

    /// <summary>A quarrel with closed doors. The city prepares, and everybody can see it.</summary>
    internal static bool WantsGround(World world, int city) => Relations.Of(world, city, Ownership.FirstCity).Stance == Stance.Closed
        && Grievances.Of(world, city, Ownership.FirstCity).Any(item => Grievances.IsOpen(world, item.Grievance));

    /// <summary>
    /// The city has weapons and people, and is not afraid. Only the player meets soldiers, and only those of one neighbor at a
    /// time. A fight of a short time ago gives peace from all of them, so more neighbors do not mean more wars.
    /// A city with no people left has no opinion, and nothing fades in its memory, so it does not count.
    /// </summary>
    internal static bool CanThreaten(World world, int city, int other)
    {
        var relation = Relations.Of(world, city, other);
        return other == Ownership.FirstCity && relation.Stance == Stance.Closed && relation.Fear < Dares && !IsAny(world, other)
            && !world.All<Journey>().Any(item => item.Component.Host == other && Journey.IsThreat(item.Component.Purpose))
            && !world.All<Relation>().Any(item => item.Component.To == other && Ownership.HasPeople(world, item.Component.From)
                && item.Component.Reasons.Items.Any(reason => reason.Cause == RelationCause.War && reason.Points >= Tired))
            && Adults(world, city).Count() >= LeastAdults && HasArms(world, city);
    }

    internal static void Plan(World world, int city, int victim, int subject)
    {
        if (!IsAny(world, victim))
        {
            world.Set(world.Create(), new Raid(city, victim, subject, RaidStage.Plan, world.Now));
        }
    }

    /// <summary>
    /// The healthy people who can go. Nobody takes so many that a small city has no chance. This protects the other city, so
    /// it counts its true people, also through the fog.
    /// </summary>
    internal static IReadOnlyList<Entity> Party(World world, int city, int victim)
    {
        var most = Math.Min(Math.Min(Adults(world, city).Count() / 4, Adults(world, victim).Count() / 3), MostParty);
        return [.. Ready(world, city).OrderByDescending(person => Fighting.Level(world, person)).ThenBy(person => person.Id).Take(Math.Max(LeastParty, most))];
    }

    /// <summary>The adults who are free, healthy and fed.</summary>
    internal static IEnumerable<Entity> Ready(World world, int city) => Adults(world, city).Where(person =>
        world.Get<Needs>(person) is { Health: >= 800, Food: >= 350, Water: >= 350 } && !world.Has<Journey>(person) && !world.Has<Flight>(person)
        && !world.Has<Controlled>(person) && !world.Has<Families.Leaving>(person) && !world.Has<Duty>(person));

    /// <summary>The city gives what the soldiers came for, and they go home.</summary>
    internal static Refusal GiveIn(World world, int city, int victim)
    {
        if (Find(world, city, victim) is not { } known)
        {
            return Refusal.Gone;
        }
        var subject = new Entity(known.Raid.Subject);
        // Somebody who made it good in another way does not pay again.
        if (world.TryGet<Grievance>(subject, out var wrong) && Grievances.IsStanding(world, wrong, false) && wrong.Talks != Talks.Promised)
        {
            if (wrong.Cause == GrievanceCause.Building)
            {
                if (Grievances.BuildingOf(world, wrong) is { } building)
                {
                    Demolishing.Clear(world, building);
                }
                world.Set(subject, wrong with { Talks = Talks.Promised, Since = world.Now });
            }
            else
            {
                // Their carriers come for it. When the goods are not there, the wrong is open again.
                var (load, loads) = Market.Price(world, city, StoreNews.Look(world, city, victim), wrong);
                world.Set(world.Create(), new Agreement(city, victim, Load.None, load, loads, world.Now, Promises.Deadline(world.Now), subject.Id));
                world.Set(subject, wrong with { Talks = Talks.Settled, Points = Math.Max(1, wrong.Points / 4), Since = world.Now });
            }
        }
        End(world, known.Entity, known.Raid, false);
        return Refusal.None;
    }

    /// <summary>The soldiers go home, and both cities have peace again. The doors stay closed until the matter is over.</summary>
    internal static void End(World world, Entity entity, Raid raid, bool isBeaten)
    {
        world.Destroy(entity);
        foreach (var (person, _) in Ownership.All<Duty>(world, raid.City))
        {
            Duties.End(world, person);
        }
        // Our people can attack the soldiers before the war begins. So it does not depend on the war.
        StopFights(world, raid.City, raid.Victim);
        if (raid.Stage == RaidStage.Plan)
        {
            return;
        }
        Wars.End(world, raid.City, raid.Victim);
        Relations.Remember(world, raid.City, raid.Victim, RelationPart.Fear, RelationCause.War, isBeaten ? FearAfterLoss : FearAfterWin, FearAfterLoss);
        // They showed their anger. What is left of an old wrong is smaller now.
        foreach (var (wrong, grievance) in Grievances.Of(world, raid.City, raid.Victim))
        {
            if (grievance.Talks is not (Talks.Settled or Talks.Promised))
            {
                var points = grievance.Cause == GrievanceCause.Building ? grievance.Points : Math.Max(1, grievance.Points / 2);
                world.Set(wrong, grievance with { Points = points, Since = world.Now });
            }
        }
        Relations.Change(world, raid.City, raid.Victim, relation => relation with { LastMessage = world.Now });
        News.Report(world, NoticeKind.SoldiersLeft, Severity.Info, Ownership.Middle(world, raid.City), city: raid.Victim, neighbor: raid.City);
    }

    /// <summary>Nobody of the two cities goes on with an attack, also when no raid is there.</summary>
    internal static void StopFights(World world, int a, int b)
    {
        Duties.StopAttacks(world, a, b);
        Duties.StopAttacks(world, b, a);
        // Else the people of both cities would still come to arms against somebody who struck a moment ago.
        foreach (var (person, aggressor) in world.All<Aggressor>())
        {
            if ((Ownership.Of(world, person), aggressor.Victim) is var (city, victim) && ((city, victim) == (a, b) || (city, victim) == (b, a)))
            {
                world.Remove<Aggressor>(person);
            }
        }
    }

    /// <summary>How far the raid of this soldier is, or null for everybody else.</summary>
    internal static RaidStage? StageOf(World world, Entity person)
    {
        if (!world.Has<Duty>(person))
        {
            return null;
        }
        var city = Ownership.Of(world, person);
        return world.All<Raid>().FirstOrDefault(item => item.Component.City == city && item.Component.Stage != RaidStage.Plan).Component?.Stage;
    }

    internal static (Entity Entity, Raid Raid)? Find(World world, int city, int victim)
    {
        foreach (var item in world.All<Raid>())
        {
            if (item.Component.City == city && item.Component.Victim == victim)
            {
                return item;
            }
        }
        return null;
    }

    private static IEnumerable<Entity> Adults(World world, int city) =>
        Ownership.All<Needs>(world, city).Select(item => item.Entity).Where(person => Body.IsAdult(world.Get<Citizen>(person), world.Now));

    // Only the arms that such a place makes. The spears of a clearing are for the defense, also when a training ground keeps
    // them, so a hamlet threatens nobody.
    private static bool HasArms(World world, int city)
    {
        Good[] arms = [.. GoodKinds.Weapons.Where(arm => Racks.IsForWar(world, city, arm))];
        return arms.Length > 0 && Ownership.All<Stock>(world, city).Any(item => Storage.IsReady(world, item.Entity)
            && (world.Get<Building>(item.Entity).Kind.Drill is { SendsSoldiers: true } || Racks.Keeps(world, item.Entity, arms[0])) && arms.Sum(arm => item.Component.Held[arm]) >= LeastParty);
    }
}
