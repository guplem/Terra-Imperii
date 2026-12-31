using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>A stone in the air. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Shooter">The person who threw it.</param>
/// <param name="City">The city of the shooter.</param>
/// <param name="Target">The chosen person, or 0.</param>
/// <param name="Power">The health that it takes.</param>
/// <param name="X">The direction to the east, from -1,000 to 1,000.</param>
/// <param name="Z">The direction to the south, from -1,000 to 1,000.</param>
/// <param name="Left">The millimetres until it falls.</param>
public sealed record Shot(int Shooter, int City, int Target, int Power, int X, int Z, int Left);

/// <summary>
/// The hits of one tick. It finds all of them first, and then applies them. So two people can hit each other in the same
/// tick, and nobody wins because of a lower number.
/// </summary>
public sealed class CombatSystem(Ways ways) : ISystem
{
    private const int ShotStep = 3_000;
    private const int ShotGirth = 450;

    /// <summary>A new slinger misses the direction by this share of it, in thousandths. A master misses by a third.</summary>
    private const int Scatter = 60;

    // A blow meets people up to 45 degrees at the side, and a shield covers 60 degrees at each side.
    private const int BlowWide = 707;
    private const int ShieldWide = 500;
    private const int BlockEffort = 110;

    /// <summary>The practice that a hit gives, in ticks. A real fight teaches more than a drill.</summary>
    private const int Lesson = 30;

    // After this time with no movement of combat, the breath is full again.
    private const int Calm = 400;

    private readonly record struct Blow(Entity From, int City, Entity To, int Power, Position Origin);

    public void Tick(World world)
    {
        var fighters = world.All<Fighter>();
        var shots = world.All<Shot>();
        foreach (var (person, aggressor) in world.All<Aggressor>())
        {
            if (!aggressor.IsFresh(world))
            {
                world.Remove<Aggressor>(person);
            }
        }
        if (fighters.Count == 0 && shots.Count == 0)
        {
            return;
        }
        List<Blow> blows = [];
        foreach (var (person, fighter) in fighters)
        {
            if (world.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Dodge)
            {
                Dodge(world, person, doing.Act.Place!, world.Now - doing.Since);
            }
            else if (doing != null && Fighting.Hits(world, doing))
            {
                Strike(world, person, doing.Act, blows);
            }
            else if (doing?.Act.Deed != Deed.Strike && world.Now - Math.Max(fighter.At, fighter.BusyUntil) > Calm)
            {
                world.Remove<Fighter>(person);
            }
        }
        foreach (var (entity, shot) in shots)
        {
            Fly(world, entity, shot, blows);
        }
        // The shield and the dodge of this moment count for all, also when another blow of the same tick stops them.
        var results = blows.ConvertAll(blow => (Blow: blow, Harm: Harm(world, blow)));
        foreach (var (blow, harm) in results)
        {
            Apply(world, blow, harm);
        }
    }

    // The same way in each tick. A dodge has the place that the person looks at, and the body never goes farther than a step.
    private void Dodge(World world, Entity person, Position toward, long tick)
    {
        const int ticks = AttackTimes.DodgeMilliseconds * World.TicksPerSecond / 1_000;
        var from = world.Get<Position>(person);
        var apart = Aim.Apart(from, toward);
        // The direction stays the one of the start: the place is behind the person after a long step over a near place.
        if (tick < ticks && apart > 0)
        {
            var step = Math.Min(AttackTimes.DodgeMillimetres / ticks, apart);
            // Nobody jumps into the body or the shield of an enemy, and the direction stays when one is in the way.
            var next = Aim.From(from, toward).Ahead(from, step);
            if (Elbows.Around(world, person, from, next) == next)
            {
                world.Set(person, Stride.Slide(world, ways, person, from, next, world.Has<Controlled>(person), false));
            }
        }
    }

    private void Strike(World world, Entity person, Act act, List<Blow> blows)
    {
        var from = world.Get<Position>(person);
        var weapon = Weapons.Of(world.Get<Hands>(person));
        var city = Ownership.Of(world, person);
        var aim = Aim.From(from, act.Place!);
        var ordered = Targets.IsOrdered(world, person, act.Target) ? act.Target : 0;
        if (weapon.IsThrown)
        {
            var most = Scatter * (1_000 - (Fighting.Level(world, person) * 2 / 3)) / 1_000;
            var miss = world.Random.Next((2 * most) + 1) - most;
            var (x, z) = (aim.X + (aim.Side.X * miss / Aim.One), aim.Z + (aim.Side.Z * miss / Aim.One));
            var stone = world.Create();
            world.Set(stone, from);
            world.Set(stone, new Shot(person.Id, city, ordered, Fighting.Power(world, person), x, z, weapon.Reach + ShotStep));
            return;
        }
        var (best, nearest) = (default(Entity), int.MaxValue);
        foreach (var (other, _) in world.All<Needs>())
        {
            var place = world.Get<Position>(other);
            if (!Reach.Near(from, place, weapon.Reach))
            {
                continue;
            }
            // The chosen person comes first, and then the nearest one.
            var apart = other.Id == act.Target ? -1 : Aim.Apart(from, place);
            if (apart < nearest && (place == from || aim.Along(Aim.From(from, place)) >= BlowWide)
                && Targets.CanMeet(world, city, ordered, other) && Targets.CanHit(world, ways, from, place, Targets.IsLed(world, person, other)))
            {
                (best, nearest) = (other, apart);
            }
        }
        if (best != default)
        {
            blows.Add(new(person, city, best, Fighting.Power(world, person), from));
        }
    }

    // The stone meets the first person near its way. A wall stops it. Only a led body meets one below the roof of a building.
    private static void Fly(World world, Entity entity, Shot shot, List<Blow> blows)
    {
        var from = world.Get<Position>(entity);
        var aim = new Aim(shot.X, shot.Z);
        var step = Math.Min(ShotStep, shot.Left);
        var free = Free(world, aim, from, step);
        var (best, nearest) = (default(Entity), int.MaxValue);
        foreach (var (other, _) in world.All<Needs>())
        {
            var place = world.Get<Position>(other);
            var way = Along(place, aim, from);
            if (way > 0 && way <= step && way < nearest && Reach.Near(aim.Ahead(from, way), place, ShotGirth)
                && (Targets.IsLed(world, new(shot.Shooter), other) ? !Targets.AreApart(world, from, place) : way <= free)
                && !Fighting.IsAway(world, other) && Targets.CanMeet(world, shot.City, shot.Target, other))
            {
                (best, nearest) = (other, way);
            }
        }
        if (best != default)
        {
            blows.Add(new(new(shot.Shooter), shot.City, best, shot.Power, from));
        }
        var next = aim.Ahead(from, step);
        if (best != default || Targets.AreApart(world, from, next) || shot.Left <= step || !Placement.TheLand(world).Has(Cell.Of(next)))
        {
            world.Destroy(entity);
            return;
        }
        world.Set(entity, next);
        world.Set(entity, shot with { Left = shot.Left - step });
    }

    // The way along the direction to the place beside the person.
    internal static int Along(Position place, Aim aim, Position from) =>
        (int)Math.Clamp((((long)(place.X - from.X) * aim.X) + ((long)(place.Z - from.Z) * aim.Z)) / Aim.One, int.MinValue, int.MaxValue);

    /// <summary>No house stands between the two places, so a stone can fly there.</summary>
    /// <param name="world">The world.</param>
    /// <param name="from">The place of the thrower.</param>
    /// <param name="to">The goal.</param>
    /// <param name="isLed">See <see cref="Targets.IsLed"/>.</param>
    public static bool CanFly(World world, Position from, Position to, bool isLed = false) =>
        isLed ? !Targets.AreApart(world, from, to) : Aim.Apart(from, to) is var apart && Free(world, Aim.From(from, to), from, apart) == apart;

    private static int Free(World world, Aim aim, Position from, int most)
    {
        const int look = Land.CellSize / 4;
        for (var way = 0; way <= most; way += look)
        {
            var at = aim.Ahead(from, way);
            foreach (var (building, place) in world.All<Building>())
            {
                if (!place.Kind.Open && place.Holds(at) && !world.Has<Site>(building))
                {
                    return way - 1;
                }
            }
        }
        return most;
    }

    /// <summary>The health that the blow takes, or -1 when it never touches the person, or 0 for the shield.</summary>
    private static int Harm(World world, Blow blow)
    {
        if (Fighting.IsAway(world, blow.To))
        {
            return -1;
        }
        // Skill takes the force out of a blow, also without a shield.
        var harm = blow.Power * (85 + world.Random.Next(31)) / 100 * (100 - (Fighting.Level(world, blow.To) / 33)) / 100;
        if (IsBehindShield(world, blow))
        {
            // A person with no breath cannot hold the shield against the blow.
            return Fighting.Breath(world, blow.To) >= BlockEffort ? 0 : harm / 2;
        }
        return Math.Max(1, harm);
    }

    private static bool IsBehindShield(World world, Blow blow)
    {
        const int raised = AttackTimes.RaiseMilliseconds * World.TicksPerSecond / 1_000;
        return world.TryGet<Doing>(blow.To, out var doing) && doing.Act.Deed == Deed.Guard && world.Now - doing.Since >= raised
            && world.Get<Position>(blow.To) is var at
            && Aim.From(at, doing.Act.Place!).Along(Aim.From(at, blow.Origin)) >= ShieldWide;
    }

    private static void Apply(World world, Blow blow, int harm)
    {
        // Somebody else killed this person in the same tick.
        if (!world.TryGet<Position>(blow.To, out var at))
        {
            return;
        }
        var victim = Ownership.Of(world, blow.To);
        // Nobody pays for a blow in a war or against somebody who struck first.
        var isIncident = !Targets.IsEnemy(world, blow.City, blow.To) && !Wars.IsOn(world, blow.City, victim);
        var isAlive = world.Has<Citizen>(blow.From);
        if (isIncident)
        {
            if (!Incidents.IsGoingOn(world, victim, blow.City))
            {
                Incidents.Report(world, victim, blow.City, at, false);
            }
            if (isAlive)
            {
                world.Set(blow.From, new Aggressor(victim, world.Now));
            }
        }
        if (harm < 0)
        {
            return;
        }
        if (IsBehindShield(world, blow))
        {
            Fighting.Spend(world, blow.To, BlockEffort);
        }
        if (isAlive)
        {
            world.Set(blow.From, world.Get<Skills>(blow.From).After(Skill.Fighting, Lesson));
        }
        if (harm == 0)
        {
            return;
        }
        Wounds.Hurt(world, blow.To, harm);
        if (isIncident && !world.Has<Citizen>(blow.To))
        {
            Incidents.Report(world, victim, blow.City, at, true);
        }
    }
}
