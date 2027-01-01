using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Lives;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>An old person who lost the partner is one family again with this child.</summary>
public sealed record LivesWith(int Child);

/// <summary>
/// An old person who is alone goes to live with a married child. The old person has company and a warm meal, and the
/// family has one pair of hands more for the home. It happens only when nobody has it worse after it.
/// </summary>
internal static class Elders
{
    /// <summary>One old person at most finds a family at a time.</summary>
    internal static void Join(World world, HomeList homes, IEnumerable<Entity[]> units)
    {
        Terms? terms = null;
        foreach (var unit in units)
        {
            if (unit is [var old] && IsAlone(world, old) && Child(world, homes, old, ref terms) is { } child)
            {
                var home = new Entity(homes.HomeOf(child));
                world.Set(old, new LivesWith(child.Id));
                Purses.Tidy(world);
                if (homes.HomeOf(old) != home.Id)
                {
                    homes.Move([old], home);
                    LifeBook.MovedToChild(world, old, child);
                }
                return;
            }
        }
    }

    /// <summary>
    /// The old people of this family live alone again, with their part of the coins. The answer is who is left. No child sleeps
    /// elsewhere because of them.
    /// </summary>
    internal static Entity[] Part(World world, Entity[] unit)
    {
        Entity[] old = [.. unit.Where(world.Has<LivesWith>)];
        if (old.Length == 0 || old.Length == unit.Length)
        {
            return unit;
        }
        foreach (var person in old)
        {
            Leave(world, person);
        }
        return [.. unit.Except(old)];
    }

    /// <summary>This person is a family of one again.</summary>
    internal static void Leave(World world, Entity old) => Purses.Divide(world, old, () => world.Remove<LivesWith>(old));

    private static bool IsAlone(World world, Entity person) =>
        Family.Of(world, person).Partner is not 0 and var partner && !world.Has<Citizen>(new(partner))
        && Body.Age(world.Get<Citizen>(person), world.Now) >= Keepers.OldAge;

    // The oldest child with a good place.
    private static Entity? Child(World world, HomeList homes, Entity old, ref Terms? terms)
    {
        foreach (var (child, family) in world.All<Family>())
        {
            if ((family.Mother == old.Id || family.Father == old.Id) && world.Has<Citizen>(child) && !world.Has<Leaving>(child)
                && world.Has<Citizen>(new(family.Partner)) && IsGood(world, homes, old, child, family.Partner, terms ??= new(world)))
            {
                return child;
            }
        }
        return null;
    }

    private static bool IsGood(World world, HomeList homes, Entity old, Entity child, int partner, Terms terms)
    {
        var (now, home) = (homes.HomeOf(old), new Entity(homes.HomeOf(child)));
        if (now == home.Id)
        {
            return now != 0;
        }
        if (!world.Has<Household>(home) || homes.HomeOf(new(partner)) != home.Id || homes.IsChosen([old], now))
        {
            return false;
        }

        // A couple that can have a child keeps a bed for it.
        var beds = Growth.IsYoungWife(world, child) || Growth.IsYoungWife(world, new(partner)) ? 2 : 1;
        return homes.FreeIn(home) >= beds && (now == 0 || homes.ComfortOf(home) >= homes.ComfortOf(new(now)))
            && !Pantry.IsInNeed(world, home) && !terms.IsPoor(child) && IsNearWork(world, old, now, home);
    }

    private static bool IsNearWork(World world, Entity old, int now, Entity home)
    {
        if (!world.TryGet<Job>(old, out var job) || !world.TryGet<Building>(new(job.Workplace), out var work))
        {
            return true;
        }
        var walk = HomeSystem.Metres(world.Get<Building>(home), work);
        return walk <= NearStore.LongWalk || (now != 0 && walk <= HomeSystem.Metres(world.Get<Building>(new(now)), work));
    }
}
