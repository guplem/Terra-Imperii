using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Sim.Work;

/// <summary>A person wants to earn more than at this place, or left it for that reason.</summary>
/// <param name="Place">The badly paid place.</param>
/// <param name="Since">The tick when the wish began, or when the person left.</param>
/// <param name="HasLeft">The person works at a better paid place since then.</param>
public sealed record PayWish(int Place, long Since, bool HasLeft = false);

/// <summary>
/// Who came alone to a place and earns clearly less there than other work pays, looks for a free job with a better pay after two days. Only the
/// numbers of the player count. A nearly empty chest makes each pay smaller, so another job is no better then. With the usual numbers, nobody has such a wish.
/// </summary>
internal static class BetterPay
{
    /// <summary>A short time with a bad pay is no reason to go.</summary>
    internal const int Patience = 2 * Calendar.TicksPerDay;

    /// <summary>Who left does not come back alone for so long, while the pay there is still low.</summary>
    private const int Remembers = Budget.Days * Calendar.TicksPerDay;

    /// <summary>In percent of the usual pay. A fifth less is not much, and rounding alone makes a part of it.</summary>
    private const int Clearly = 100 - FeltPay.Little;

    /// <summary>Nobody walks from that place to this one only to make both equal, because the pay here is much worse, each against what is usual for its work.</summary>
    public static bool IsClearlyLess(World world, int city, Workplace place, Workplace than) =>
        HasChoice(world, city) && !place.IsSite && !than.IsSite && IsClearlyLess(Number(world, city, place), Number(world, city, than));

    /// <summary>
    /// The pay is low, so nobody comes here from work that pays clearly better. Else the place that somebody left for its pay would take the next
    /// person at once. What the city cannot miss calls people all the same.
    /// </summary>
    public static bool IsShunned(World world, int city, Workplace place) => HasChoice(world, city) && !place.IsSite && !place.IsUrgent
        && !(place.Workers.Count == 0 && IsNeeded(world, city, place)) && Number(world, city, place) < FeltPay.Little;

    /// <summary>The person left this place because of its pay. In a hunger and in the cold, people come back all the same.</summary>
    public static bool Avoids(World world, Entity person, Workplace place) =>
        !place.IsUrgent && world.TryGet<PayWish>(person, out var wish) && wish.HasLeft && wish.Place == place.Entity.Id;

    /// <summary>Looks at the wishes of all people, and says who goes now and where. One person goes at a time.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="openings">Its work.</param>
    /// <param name="canGo">There is a way for this person.</param>
    public static (Entity Person, Workplace To)? Next(World world, int city, Openings openings, Func<Entity, Workplace, bool> canGo)
    {
        if (!HasChoice(world, city))
        {
            foreach (var (person, _) in Ownership.All<PayWish>(world, city).ToArray())
            {
                world.Remove<PayWish>(person);
            }
            return null;
        }
        var places = openings.Usual.Select(place => (Place: place, Number: Number(world, city, place))).ToArray();
        var best = places.Select(item => item.Number).DefaultIfEmpty(0).Max();
        Forget(world, city, places, best);
        (Entity, Workplace)? next = null;
        foreach (var (place, number) in places.Where(item => IsClearlyLess(item.Number, best)))
        {
            foreach (var person in place.Workers.Where(person => !HireSystem.Stays(world, person) && !(place.Sellers > 0 && Shops.SellerOf(world, place.Entity) == person)))
            {
                if (world.TryGet<PayWish>(person, out var wish) && (wish.Place == place.Entity.Id || wish.HasLeft))
                {
                    if (next is null && !wish.HasLeft && world.Now - wish.Since >= Patience && CanMiss(world, city, place, number)
                        && places.Where(item => item.Place != place && IsClearlyLess(number, item.Number) && openings.DayOf(item.Place) > openings.DayOf(place) && openings.IsFree(item.Place))
                            .OrderByDescending(item => openings.DayOf(item.Place)).ThenBy(item => item.Place.Entity.Id).Select(item => item.Place).FirstOrDefault(to => canGo(person, to)) is { } to)
                    {
                        next = (person, to);
                    }
                    continue;
                }
                world.Set(person, new PayWish(place.Entity.Id, world.Now));
            }
        }
        return next;
    }

    /// <summary>The person goes now. The wish stays, so that the game can say why, and the person does not turn round at once.</summary>
    public static void Leave(World world, Entity person) =>
        world.Set(person, world.Get<PayWish>(person) with { Since = world.Now, HasLeft = true });

    // Food and firewood come before a better pay. A work with about its usual pay, and one that the city cannot miss, keep their first person.
    private static bool CanMiss(World world, int city, Workplace place, int number) => !place.IsUrgent && place.Importance != Importance.High
        && place.Workers.Count > (IsNeeded(world, city, place) ? place.Sellers + 1 : number < FeltPay.Little ? 0 : 1);

    // Without its first person, people would have no water or bread, or could buy nothing. What the player called important counts too.
    private static bool IsNeeded(World world, int city, Workplace place) => place.Importance == Importance.High || place.IsStore
        || place.Building.Kind.Counter > 0 || place.Building.Role == Role.Water || Supply.IsForFood(world, city, place.Building.Type);

    // The pay is good again, the person does other work, or it is long ago.
    private static void Forget(World world, int city, (Workplace Place, int Number)[] places, int best)
    {
        foreach (var (person, wish) in Ownership.All<PayWish>(world, city).ToArray())
        {
            var isLow = places.Any(item => item.Place.Entity.Id == wish.Place && IsClearlyLess(item.Number, best));
            var isHere = world.TryGet<Job>(person, out var job) && job.Workplace == wish.Place;
            var isOver = wish.HasLeft ? isHere || world.Now - wish.Since >= Remembers : !isHere || HireSystem.Stays(world, person);
            if (!isLow || isOver)
            {
                world.Remove<PayWish>(person);
            }
        }
    }

    private static bool IsClearlyLess(int number, int than) => than - number > Clearly;

    private static int Number(World world, int city, Workplace place) => FeltPay.NumberOf(world, place.Entity, city);

    // All numbers are the usual ones in most cities, and then nobody has to look.
    private static bool HasChoice(World world, int city) =>
        CoinRules.Pays(world, city) && (Ownership.All<PayBase>(world, city).Count > 0 || Ownership.All<OwnPay>(world, city).Count > 0);
}
