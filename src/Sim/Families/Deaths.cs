using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Notices;

namespace Terra.Sim.Families;

/// <summary>The end of a life. The goods stay, the family is sad, and the person gets a grave.</summary>
public static class Deaths
{
    public static void Die(World world, Entity person, DeathCause cause)
    {
        var at = world.Get<Position>(person);
        DropAll(world, person, at);
        var own = Family.Of(world, person);
        foreach (var (other, family) in world.All<Family>())
        {
            var isNear = family.Partner == person.Id || own.Mother == other.Id || own.Father == other.Id;
            if (other != person && (isNear || Family.AreKin(world, person, other)))
            {
                world.Set(other, new Grief(world.Now));
            }
        }
        LifeBook.Lost(world, person);
        var grave = Graves.Dig(world, person, cause);
        CityLog.Change(world, Ownership.Of(world, person), log => cause switch
        {
            DeathCause.OldAge => log with { DiedOfAge = log.DiedOfAge + 1 },
            DeathCause.Hunger => log with { DiedOfHunger = log.DiedOfHunger + 1 },
            DeathCause.Thirst => log with { DiedOfThirst = log.DiedOfThirst + 1 },
            DeathCause.Combat => log with { DiedInCombat = log.DiedInCombat + 1 },
            _ => log with { DiedOfCold = log.DiedOfCold + 1 },
        });
        var kind = cause switch
        {
            DeathCause.OldAge => NoticeKind.DiedOfAge,
            DeathCause.Hunger => NoticeKind.DiedOfHunger,
            DeathCause.Thirst => NoticeKind.DiedOfThirst,
            DeathCause.Combat => NoticeKind.DiedInCombat,
            _ => NoticeKind.DiedOfCold,
        };
        // Old age is the usual end of a life, so only the first one of the city is news.
        var city = Ownership.Of(world, person);
        if (cause != DeathCause.OldAge || CityLog.Of(world, city).DiedOfAge == 1)
        {
            News.Report(world, kind, cause == DeathCause.OldAge ? Severity.Info : Severity.Danger, at, grave.Id, city: city);
        }
        Purses.Bury(world, person, () => world.Destroy(person));
    }

    /// <summary>Puts everything from the hands on the ground, outside, where a carrier can take it.</summary>
    public static void DropAll(World world, Entity person, Position at)
    {
        Homes.Basket.SetDown(world, person);
        var hands = world.Get<Hands>(person);
        if (hands == Hands.Empty)
        {
            return;
        }
        at = Reach.Ground(world, at);
        if (hands.Amount > 0)
        {
            var pile = Piles.Drop(world, at, hands.Load, hands.Amount, Ownership.Of(world, person));
            Money.LoadPasts.Move(world, person, pile, hands.Load, hands.Amount);
        }
        if (hands.Tool != Good.None)
        {
            Piles.Drop(world, at, hands.Tool, 1, Ownership.Of(world, person));
        }
        world.Set(person, Hands.Empty);
    }
}
