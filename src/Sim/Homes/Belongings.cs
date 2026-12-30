using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>
/// The family moved, and its logs and its food lie in the old home. The grown people bring them before all other work, or the new
/// home is cold in its first winter night. It is a component of the person.
/// </summary>
/// <param name="Old">The home that the family left.</param>
/// <param name="Since">The tick of the move.</param>
public sealed record Belongings(int Old, long Since)
{
    /// <summary>After this time, the goods are for everybody, as in each empty home.</summary>
    private const int Lasts = Calendar.TicksPerDay / 4;

    // The fire comes first: without it, nobody can sleep.
    private static readonly Good[] Order = [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Home != HomeUse.None).OrderBy(good => GoodKinds.Of(good).Home == HomeUse.Winter ? 0 : 1)];

    internal static void Leave(World world, Entity person, int old)
    {
        if (Body.IsAdult(world.Get<Citizen>(person), world.Now))
        {
            world.Set(person, new Belongings(old, world.Now));
        }
    }

    /// <summary>These goods are the own ones, so nobody pays for them.</summary>
    internal static bool AreIn(World world, Entity person, int place) => world.TryGet<Belongings>(person, out var left) && left.Old == place;

    /// <summary>The next walk between the two homes, or null.</summary>
    internal static Errand? Next(World world, Ways ways, Ledger ledger, Entity person)
    {
        if (!world.TryGet<Belongings>(person, out var left))
        {
            return null;
        }
        var (old, home) = (new Entity(left.Old), world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default);
        if (world.Now - left.Since >= Lasts || home == old || !world.Has<Stock>(old) || world.Has<Household>(old))
        {
            world.Remove<Belongings>(person);
            return null;
        }
        if (!world.Has<Household>(home) || !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, old)) || !ways.CanReach(world, Reach.Goal(world, old), Reach.Goal(world, home)))
        {
            return null;
        }
        var list = Amounts.Empty;
        foreach (var good in Order)
        {
            var units = Math.Min(Basket.Room(world, person, list, good), Math.Min(ledger.Left(old, good), ledger.Room(home, good)));
            list = units > 0 ? list.With(good, units) : list;
        }
        if (list.Total > 0)
        {
            var first = Order.First(good => list[good] > 0);
            return new(ErrandKind.Fetch, home.Id, old.Id, first, list[first]) { List = list };
        }
        world.Remove<Belongings>(person);
        return null;
    }
}
