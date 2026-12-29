using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;

namespace Terra.Sim.Money;

/// <summary>
/// The thing that this person wishes for most. The family saves for it, and buys no other one before. It is a component of the
/// person, and one person of a family has it at a time.
/// </summary>
/// <param name="Good">What the person will wear.</param>
/// <param name="Since">The tick when the wish began.</param>
public sealed record Dream(Good Good, long Since);

/// <summary>Gives a dream to somebody who saw the thing in a store near home and cannot buy it yet.</summary>
internal static class Dreams
{
    /// <summary>Looks at each family of a city. A person has only one such dream in a life, because the next clothes are no news.</summary>
    public static void Look(World world, int city, IReadOnlyList<IReadOnlyList<Entity>> families)
    {
        var terms = new Terms(world);
        foreach (var family in families)
        {
            var hasDream = false;
            Entity? next = null;
            foreach (var person in family)
            {
                if (world.TryGet<Dream>(person, out var dream))
                {
                    // Somebody gave the person clothes, such as the player in direct control.
                    if (hasDream || Garment.IsWarm(world, person))
                    {
                        world.Remove<Dream>(person);
                        continue;
                    }
                    hasDream = true;
                }
                else if (next is null && Body.IsAdult(world.Get<Citizen>(person), world.Now) && !Garment.IsWarm(world, person)
                    && !Life.Of(world, person).Lines.Any(line => line.Event == LifeEvent.SavedForClothes))
                {
                    next = person;
                }
            }
            if (!hasDream && next is { } dreamer && world.TryGet<Resident>(dreamer, out var resident) && world.Has<Household>(new(resident.Home)))
            {
                foreach (var good in Comforts.Of(world, city))
                {
                    if (GoodKinds.Of(good).IsWorn && terms.Savings(family[0]) < CoinRules.Price(good, CoinRules.BudgetOf(world, city)) && Shops.For(world, new(resident.Home), good) is not null)
                    {
                        world.Set(dreamer, new Dream(good, world.Now));
                        break;
                    }
                }
            }
        }
    }

    /// <summary>The person has the clothes on.</summary>
    public static void ComeTrue(World world, Entity person)
    {
        if (world.Has<Dream>(person))
        {
            world.Remove<Dream>(person);
            LifeBook.SavedForClothes(world, person);
        }
    }
}
