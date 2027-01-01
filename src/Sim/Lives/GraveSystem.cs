using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Lives;

/// <summary>Gives each dead person a grave, and tells the family to go there.</summary>
public sealed class GraveSystem(Ways ways) : ISystem
{
    private readonly Territory _territory = new();

    private const int Interval = 10;

    /// <summary>After this time nobody comes any more: they are ill, or the way is closed. Then the stone stands there anyway.</summary>
    internal const int Patience = Calendar.TicksPerDay * 3 / 2;

    public void Tick(World world)
    {
        if (world.Now % Interval != 3)
        {
            return;
        }
        foreach (var (person, farewell) in world.All<Farewell>())
        {
            if (world.Now - farewell.Since > Patience || !world.Has<Position>(new(farewell.Grave)))
            {
                world.Remove<Farewell>(person);
            }
        }
        foreach (var (entity, grave) in world.All<Grave>())
        {
            if (grave.IsLaid)
            {
                continue;
            }
            if (grave.Laid == Grave.NoPlace)
            {
                if (world.Now - grave.Died > Calendar.TicksPerDay)
                {
                    world.Destroy(entity);
                }
            }
            else if (!world.Has<Position>(entity))
            {
                Place(world, entity, grave);
            }
            else if (world.Now - grave.Died > Patience)
            {
                Graves.Lay(world, entity);
            }
            else if (!world.All<Farewell>().Any(item => item.Component.Grave == entity.Id))
            {
                Invite(world, entity, grave);
            }
        }
    }

    private void Place(World world, Entity entity, Grave grave)
    {
        if (new Graveyard(world, ways, _territory, Ownership.Of(world, entity)).Next() is not { } found)
        {
            world.Set(entity, grave with { Laid = Grave.NoPlace });
            return;
        }
        world.Set(entity, found.Place.Center);

        // After the place, because the map of the ways reads the grave again only now.
        world.Set(entity, grave with { Yard = found.Yard == 0 ? entity.Id : found.Yard });
        Invite(world, entity, grave);
    }

    // The family that can walk there. When nobody of the family lives, the nearest adult of the city goes.
    private static void Invite(World world, Entity entity, Grave grave)
    {
        List<Entity> family = [];
        Entity? nearest = null;
        var least = long.MaxValue;
        var at = world.Get<Position>(entity);
        foreach (var (person, _) in Ownership.All<Needs>(world, Ownership.Of(world, entity)))
        {
            var citizen = world.Get<Citizen>(person);
            if (Body.Age(citizen, world.Now) < NeedSystem.InfantAge || world.Has<Leaving>(person) || world.Has<Farewell>(person)
                || world.Has<Controlled>(person) || world.Has<Duty>(person))
            {
                continue;
            }
            if (Graves.IsKin(grave, person.Id, Family.Of(world, person)))
            {
                family.Add(person);
            }
            var place = world.Get<Position>(person);
            long dx = place.X - at.X;
            long dz = place.Z - at.Z;
            if (Body.IsAdult(citizen, world.Now) && (dx * dx) + (dz * dz) < least)
            {
                (nearest, least) = (person, (dx * dx) + (dz * dz));
            }
        }
        // A child does not walk alone.
        var guests = family.Any(person => Body.IsAdult(world.Get<Citizen>(person), world.Now)) || nearest is not { } friend
            ? family
            : [friend, .. family];
        for (var i = 0; i < Math.Min(guests.Count, Graves.Places); i++)
        {
            world.Set(guests[i], new Farewell(entity.Id, world.Now, i));
        }
    }
}

/// <summary>What people do at a grave.</summary>
public static class Graves
{
    /// <summary>The time at the grave: 20 seconds.</summary>
    internal const int Ticks = 20 * World.TicksPerSecond;

    // A half circle before the stone, in millimetres. The first place is in the middle, and nobody stands in another one.
    private static readonly (int X, int Z)[] Spots = [(0, 1_350), (780, 1_130), (-780, 1_130), (1_300, 480), (-1_300, 480)];

    /// <summary>So many people stand before one grave.</summary>
    public static int Places => Spots.Length;

    /// <summary>The grave that a dead person gets. It has no place yet.</summary>
    internal static Entity Dig(World world, Entity person, DeathCause cause)
    {
        var grave = world.Create();
        var family = Family.Of(world, person);
        Ownership.Give(world, grave, Ownership.Of(world, person));
        world.Set(grave, new Grave(
            Named.Of(world, person.Id)!, world.Get<Citizen>(person).Born, world.Now, cause, family.Partner, family.Mother,
            Civilizations.Culture.OfThing(world, person), world.Has<Remembered>(person), Place: world.Get<Position>(person)));
        world.Set(grave, Life.Of(world, person) with { Rest = null });
        return grave;
    }

    /// <summary>The dead person was the partner, a parent, a child, a brother or a sister.</summary>
    public static bool IsKin(Grave grave, int person, Family family)
    {
        var (dead, father) = (grave.Name.Id, grave.Name.Father);
        return grave.Partner == person || grave.Mother == person || father == person
            || family.Partner == dead || family.Mother == dead || family.Father == dead
            || (father != 0 && family.Father == father) || (grave.Mother != 0 && family.Mother == grave.Mother);
    }

    /// <summary>The player sends this person. The wish stays when hunger or thirst comes first.</summary>
    internal static void Wish(World world, Entity person, Entity grave)
    {
        if (!world.TryGet<Farewell>(person, out var old) || old.Grave != grave.Id)
        {
            var others = world.All<Farewell>().Where(item => item.Component.Grave == grave.Id).Select(item => item.Component.Place).ToList();
            world.Set(person, new Farewell(grave.Id, world.Now, Enumerable.Range(0, Places).FirstOrDefault(place => !others.Contains(place), person.Id % Places)));
        }
    }

    /// <summary>The errand of a person who wants to say goodbye, or null when this is no good moment.</summary>
    internal static Errand? Visit(World world, Ways ways, Entity person) =>
        world.TryGet<Farewell>(person, out var farewell) && !Clock.IsNight(world.Now) && !world.Has<Duty>(person)
            && world.Get<Hands>(person).Load == Goods.Good.None
            && world.TryGet<Position>(new(farewell.Grave), out _)
            && ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Cell.Of(Spot(world, person, new(farewell.Grave))))
                ? new(ErrandKind.Mourn, farewell.Grave)
                : null;

    /// <summary>The next action of a visit. The first visitor lays the stone.</summary>
    internal static Act? Next(World world, Ways ways, Entity person, Entity grave)
    {
        if (!world.Has<Grave>(grave))
        {
            return null;
        }
        var (at, spot) = (world.Get<Position>(person), Spot(world, person, grave));
        if (!Reach.Near(at, spot, 100))
        {
            return ways.CanReach(world, Cell.Of(at), Cell.Of(spot)) ? Act.WalkTo(spot) : null;
        }
        Lay(world, grave);
        return Act.Work(Deed.Mourn, grave);
    }

    /// <summary>The visit is over.</summary>
    internal static void Leave(World world, Entity person, int grave)
    {
        if (Orders.Sent.Is(world, person))
        {
            Orders.Chains.Done(world, person);
        }
        world.Remove<Errand>(person);
        if (world.TryGet<Farewell>(person, out var farewell) && farewell.Grave == grave)
        {
            world.Remove<Farewell>(person);
        }
    }

    internal static void Lay(World world, Entity entity)
    {
        if (world.Get<Grave>(entity) is { IsLaid: false } grave)
        {
            world.Set(entity, grave with { Laid = Math.Max(1, world.Now) });
        }
    }

    // Somebody whom the player sends has no own place, so the number of the person chooses one.
    private static Position Spot(World world, Entity person, Entity grave)
    {
        var place = world.TryGet<Farewell>(person, out var farewell) && farewell.Grave == grave.Id ? farewell.Place : person.Id % Spots.Length;
        var at = world.Get<Position>(grave);
        return new(at.X + Spots[place].X, at.Z + Spots[place].Z);
    }
}
