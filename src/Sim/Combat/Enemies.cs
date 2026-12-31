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

/// <summary>This person struck somebody of a city. The people of that city can strike back with no blame.</summary>
/// <param name="Victim">The city.</param>
/// <param name="Last">The tick of the last blow.</param>
public sealed record Aggressor(int Victim, long Last)
{
    /// <summary>After a minute with no blow, the danger is over.</summary>
    internal const int Lasts = 60 * World.TicksPerSecond;

    internal bool IsFresh(World world) => world.Now - Last < Lasts;

    /// <summary>Somebody of the city struck the victim a moment ago. So the blows of a whole group are one attack.</summary>
    internal static bool IsAny(World world, int city, int victim) => world.All<Aggressor>().Any(item =>
        item.Component.Victim == victim && item.Component.IsFresh(world) && Ownership.Of(world, item.Entity) == city);
}

/// <summary>Who can hurt whom.</summary>
public static class Targets
{
    /// <summary>The rules of a chosen target. Nobody can choose a child or one of the own people.</summary>
    public static Refusal Check(World world, Entity person, Entity target)
    {
        if (!world.TryGet<Citizen>(target, out var citizen))
        {
            return world.Has<Position>(target) ? Refusal.WrongPlace : Refusal.Gone;
        }
        // A traveller has no city that could answer, and no body that a weapon can meet.
        return Ownership.Of(world, target) == Ownership.Of(world, person) || world.Has<Families.Traveller>(target) ? Refusal.WrongPlace
            : !Body.IsAdult(citizen, world.Now) ? Refusal.TooYoung
            : Refusal.None;
    }

    /// <summary>The two cities are at war, or this person struck one of ours a moment ago. A messenger is no enemy, also in a war: else
    /// nobody could ever offer peace.</summary>
    public static bool IsEnemy(World world, int city, Entity person)
    {
        var other = Ownership.Of(world, person);
        return other != city && ((Wars.IsOn(world, city, other) && !world.Has<Journey>(person))
            || (world.TryGet<Aggressor>(person, out var aggressor) && aggressor.Victim == city && aggressor.IsFresh(world)));
    }

    /// <summary>The player ordered this person to attack the target. Only so can somebody hurt a person who is no enemy.</summary>
    internal static bool IsOrdered(World world, Entity person, int target) =>
        target != 0 && world.TryGet<Duty>(person, out var duty) && duty.Kind == DutyKind.Attack && duty.Target == target;

    /// <summary>
    /// A weapon of this city can meet the person: an enemy, or the target of an order. So a blow that arrives after the
    /// peace, or that the player strikes with the own hand, begins no quarrel.
    /// </summary>
    internal static bool CanMeet(World world, int city, int ordered, Entity other) =>
        world.TryGet<Citizen>(other, out var citizen) && world.Has<Needs>(other) && Body.IsAdult(citizen, world.Now)
        && Ownership.Of(world, other) != city && (ordered == other.Id || IsEnemy(world, city, other));

    /// <summary>A hand weapon can meet the person at this place. From the bank, it also meets a swimmer.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the feet.</param>
    /// <param name="from">The place of the weapon.</param>
    /// <param name="to">The place of the person.</param>
    /// <param name="isLed">See <see cref="IsLed"/>.</param>
    internal static bool CanHit(World world, Ways ways, Position from, Position to, bool isLed) =>
        ways.IsDeep(world, Cell.Of(to)) ? CombatSystem.CanFly(world, from, to, isLed) : IsClear(world, ways, from, to, isLed);

    /// <summary>
    /// The player leads one of the two. Then only the solid parts of a building stop a weapon, for both of them. Between all
    /// others, the whole building does.
    /// </summary>
    internal static bool IsLed(World world, Entity one, Entity other) => world.Has<Controlled>(one) || world.Has<Controlled>(other);

    /// <summary>A solid part of a building stands between the two places.</summary>
    internal static bool AreApart(World world, Position one, Position other)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (!building.Kind.Open && !world.Has<Site>(entity) && Solids.IsBetween(building, one, other))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>No wall and no water is between two places near each other.</summary>
    internal static bool IsClear(World world, Ways ways, Position from, Position to, bool isLed = false)
    {
        if (isLed && AreApart(world, from, to))
        {
            return false;
        }
        const int step = Land.CellSize / 4;
        var (aim, length) = (Aim.From(from, to), Aim.Apart(from, to));
        var last = Cell.Of(from);
        for (var way = step; way < length + step; way += step)
        {
            var cell = Cell.Of(way < length ? aim.Ahead(from, way) : to);
            if (isLed ? !ways.IsOpenToLed(world, last, cell, false) : !ways.IsOpenToWalls(world, last, cell, false) || ways.IsBehindWall(world, from, way < length ? aim.Ahead(from, way) : to))
            {
                return false;
            }
            last = cell;
        }
        return true;
    }
}
