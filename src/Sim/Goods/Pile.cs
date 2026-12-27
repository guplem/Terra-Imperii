using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Hunting;
using Terra.Sim.Terrain;

namespace Terra.Sim.Goods;

/// <summary>Goods on the ground. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Good">The only good in the pile.</param>
/// <param name="Amount">The number of units. An empty pile does not exist.</param>
/// <param name="Since">The tick when the first unit came. Carriers prefer an old pile.</param>
public sealed record Pile(Good Good, int Amount, long Since);

public static class Piles
{
    /// <summary>Puts goods on the ground. They join a pile of the same good and the same city in the same cell.</summary>
    public static Entity Drop(World world, Position at, Good good, int amount, int city = Ownership.FirstCity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (Find(world, at, good, city) is { } old)
        {
            var pile = world.Get<Pile>(old);
            world.Set(old, pile with { Amount = pile.Amount + amount });
            return old;
        }
        var created = world.Create();
        world.Set(created, at);
        world.Set(created, new Pile(good, amount, world.Now));
        Ownership.Give(world, created, city);
        return created;
    }

    /// <summary>The pile that new goods at this place join, or null.</summary>
    public static Entity? Find(World world, Position at, Good good, int city)
    {
        foreach (var (entity, pile) in Ownership.All<Pile>(world, city))
        {
            // What a hunter hit or threw, or a family cut for its home, lies alone, until somebody fetches it.
            if (pile.Good == good && !world.Has<Prey>(entity) && !world.Has<FlyingSpear>(entity) && !OwnLogs.IsKept(world, entity) && Cell.Of(world.Get<Position>(entity)) == Cell.Of(at))
            {
                return entity;
            }
        }
        return null;
    }

    public static void Take(World world, Entity entity, int amount)
    {
        var pile = world.Get<Pile>(entity);
        if (pile.Amount == amount)
        {
            world.Destroy(entity);
            return;
        }
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, pile.Amount);
        world.Set(entity, pile with { Amount = pile.Amount - amount });
    }
}
