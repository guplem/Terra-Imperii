using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;

namespace Terra.Sim.Tests.Money;

// A small town that already pays. The player leads each person by hand, so a test sees each step.
internal sealed class PayTown
{
    public PayTown()
    {
        CoinRules.Allow(Town.World);
        CoinRules.Change(Town.World, 0, chest => chest with { PaySince = 0, Coins = 10_000_000, Struck = 10_000_000, Families = 1_000 });
    }

    public SmallTown Town { get; } = new(96);

    public World World => Town.World;

    /// <summary>What the person earned until now, in hundredths of a coin.</summary>
    public long Earned(Entity person)
    {
        Town.Run(2 * WageSystem.Beat);
        return Purses.Of(World, person)?.Now(World.Now).Earned ?? 0;
    }

    /// <summary>The person takes units from one place and puts them in another one. With no place, they lie on the ground for a moment.</summary>
    public long Carry(Entity person, Entity from, Entity? to, Good good, int units)
    {
        var before = Earned(person);
        Town.Do(person, Act.WalkTo(from));
        Town.Do(person, Act.Take(from, good, units));
        if (to is { } place)
        {
            Town.Do(person, Act.WalkTo(place));
            Town.Do(person, Act.Put(place, good, units));
        }
        else
        {
            Town.Do(person, Act.Drop(good, units));
        }
        return Earned(person) - before;
    }

    public Entity Logs(int c, int r, int units) => Piles.Drop(World, SmallTown.At(c, r), Good.Wood, units);

    public Entity Pile(Good good) => World.All<Pile>().Single(item => item.Component.Good == good).Entity;
}
