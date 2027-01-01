using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>
/// The purse of each family. It lies with the head of the family, and it goes on when the head dies or marries. So the
/// coins of the world never change here.
/// </summary>
public static class Purses
{
    /// <summary>The purse of the family of this person, or null.</summary>
    public static Purse? Of(World world, Entity person) =>
        world.TryGet<Purse>(FamilyUnits.HeadOf(world, person), out var purse) ? purse : null;

    /// <summary>The city gave the family food or wood for nothing today or yesterday, because it could not pay.</summary>
    public static bool LivesFromCity(World world, Entity person) =>
        Of(world, person) is { } purse && purse.Now(world.Now).Given + purse.Yesterday(world.Now).Given > 0;

    /// <param name="world">The world.</param>
    /// <param name="person">The person who worked.</param>
    /// <param name="coins">The pay.</param>
    /// <param name="work">The full pay for the same work.</param>
    /// <param name="usual">The full pay with the usual numbers.</param>
    internal static void Earn(World world, Entity person, long coins, long work, long usual) =>
        Change(world, person, coins, day => day with { Earned = day.Earned + coins, Work = day.Work + work, Usual = day.Usual + usual });

    /// <summary>The city takes a part of the savings. The answer is what it took.</summary>
    internal static long PayTax(World world, Entity person, int percent)
    {
        var tax = (Of(world, person)?.Coins ?? 0) * percent / 100;
        if (tax > 0)
        {
            Change(world, person, -tax, day => day with { Tax = day.Tax + tax });
        }
        return tax;
    }

    /// <summary>The family pays all, or it keeps its coins and the city gives the goods. The answer is what it paid.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">Somebody of the family.</param>
    /// <param name="price">The coins that the city wants.</param>
    /// <param name="usual">The same at the normal price.</param>
    /// <param name="good">What the family buys.</param>
    /// <param name="isOwn">The store has its own price, so a new price of the city changes nothing here.</param>
    /// <param name="isGiven">The family is too poor to pay, also when its coins are enough for this one load.</param>
    internal static long Spend(World world, Entity person, long price, long usual, Good good, bool isOwn, bool isGiven)
    {
        var group = PriceRules.GroupOf(good);
        var paid = !isGiven && (Of(world, person)?.Coins ?? 0) >= price ? price : 0;
        Change(world, person, -paid, day => day with
        {
            Spent = day.Spent + paid,
            Given = day.Given + price - paid,
            Food = day.Food + (group == PriceGroup.Food ? usual : 0),
            Fuel = day.Fuel + (group == PriceGroup.Fuel ? usual : 0),
            Comfort = day.Comfort + (group == PriceGroup.Comfort ? usual : 0),
            AtBase = isOwn ? day.AtBase : day.AtBase.With(good, (int)usual),
            AtOwn = isOwn ? day.AtOwn.With(good, (int)price) : day.AtOwn,
        });
        return paid;
    }

    internal static void Give(World world, Entity person, long coins) => Change(world, person, coins, day => day);

    /// <summary>
    /// Each person takes a part of the coins of the old family along: the partners, and the children of a widow. Call it with
    /// the wedding, because the families are others after it.
    /// </summary>
    internal static void Marry(World world, Entity woman, Entity man, Action marry)
    {
        var (hers, his) = (Leftover(world, woman), Leftover(world, man));
        marry();
        Return(world, hers);
        Return(world, his);
    }

    /// <summary>Somebody goes out of the family and takes a part of the coins along.</summary>
    internal static void Divide(World world, Entity person, Action part)
    {
        var left = Leftover(world, person);
        part();
        Return(world, left);
    }

    /// <summary>
    /// The family keeps the coins. After the last one of it, the married children divide them, and without children they go to
    /// the city. Call it before the death.
    /// </summary>
    internal static void Bury(World world, Entity person, Action die)
    {
        var (city, left) = (Ownership.Of(world, person), Leftover(world, person));
        die();
        left.People.Remove(person);
        if (left.People.Count == 0)
        {
            left.People.AddRange(world.All<Family>().Where(item => (item.Component.Mother == person.Id || item.Component.Father == person.Id)
                && world.Has<Citizen>(item.Entity) && !world.Has<Leaving>(item.Entity) && Ownership.Of(world, item.Entity) == city).Select(item => item.Entity));
        }
        if (left.People.Count == 0)
        {
            CoinRules.Change(world, city, chest => chest with { Coins = chest.Coins + left.Purse.Coins });
            return;
        }
        Return(world, left);
    }

    /// <summary>Somebody of a family that goes away reached the edge of the map. The coins are gone for the city.</summary>
    internal static void TakeAway(World world, Entity person)
    {
        if (world.TryGet<Purse>(person, out var purse))
        {
            CoinRules.Change(world, Ownership.Of(world, person), chest => chest with { Gone = chest.Gone + purse.Coins });
        }
    }

    /// <summary>The purse goes to the head of today, for example when somebody came back into a family.</summary>
    internal static void Tidy(World world)
    {
        foreach (var (person, purse) in world.All<Purse>())
        {
            if (!world.Has<Leaving>(person) && FamilyUnits.HeadOf(world, person) is var head && head != person)
            {
                world.Remove<Purse>(person);
                Join(world, head, purse.Coins, purse, 1);
            }
        }
    }

    // The whole purse in the hand, with the people to whom it belongs.
    private static (Purse Purse, List<Entity> People) Leftover(World world, Entity person)
    {
        var head = FamilyUnits.HeadOf(world, person);
        if (!world.TryGet<Purse>(head, out var purse))
        {
            return (new(0, Days.Of(world.Now), PurseDay.None, PurseDay.None), []);
        }
        var people = People(world, head);
        world.Remove<Purse>(head);
        return (purse, people);
    }

    // One family stays one, with its days. When it falls apart, each person takes a part, and the first one the rest.
    private static void Return(World world, (Purse Purse, List<Entity> People) left)
    {
        if (left.People.Count == 0)
        {
            return;
        }
        var heads = left.People.Select(person => FamilyUnits.HeadOf(world, person)).ToArray();
        if (heads.All(head => head == heads[0]) && !world.Has<Purse>(heads[0]))
        {
            world.Set(heads[0], left.Purse);
            return;
        }
        var part = left.Purse.Coins / heads.Length;
        Give(world, heads[0], left.Purse.Coins - (part * heads.Length));
        foreach (var head in heads)
        {
            Join(world, head, part, left.Purse, heads.Length);
        }
    }

    // The coins come with their part of the last days. Without them, the look into the future would forget the work of a year
    // after each wedding.
    private static void Join(World world, Entity person, long coins, Purse from, int parts)
    {
        Give(world, person, coins);
        var (head, days) = (FamilyUnits.HeadOf(world, person), from.At(world.Now));
        var purse = world.Get<Purse>(head);
        world.Set(head, purse with
        {
            Today = purse.Today.Plus(days.Today, parts),
            Before = purse.Before.Plus(days.Before, parts),
            Past = purse.Past.Plus(days.Past, parts),
        });
    }

    private static List<Entity> People(World world, Entity head)
    {
        List<Entity> people = [];
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (FamilyUnits.HeadOf(world, person) == head && !world.Has<Leaving>(person))
            {
                people.Add(person);
            }
        }
        return people;
    }

    private static void Change(World world, Entity person, long coins, Func<PurseDay, PurseDay> day)
    {
        var head = FamilyUnits.HeadOf(world, person);
        var purse = (world.TryGet<Purse>(head, out var known) ? known : new(0, Days.Of(world.Now), PurseDay.None, PurseDay.None)).At(world.Now);
        world.Set(head, purse with { Coins = purse.Coins + coins, Today = day(purse.Today) });
    }
}
