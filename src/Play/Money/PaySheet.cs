using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Money;

/// <summary>What one work pays, for a panel and for the page of the chest.</summary>
/// <param name="Work">The kind of work.</param>
/// <param name="Type">The type of the building. It counts only for the work of a place.</param>
/// <param name="Place">The place, or 0 for the whole city.</param>
/// <param name="Rate">The numbers of now, also when the order of the player still waits.</param>
/// <param name="IsOwn">The player chose them for this place alone.</param>
public sealed record PayRow(PaidWork Work, BuildingType Type, int Place, PayRate Rate, bool IsOwn)
{
    public PayKind Kind => PayRules.KindOf(Work, Type);

    /// <summary>The number of the product, or of the day. A place whose people only bring has none.</summary>
    public bool HasCoins => Rate.Way == PayWay.Day || !Kind.IsOnlyToBring;

    /// <summary>With pay for the day, the way with a load is in the time.</summary>
    public bool HasBring => Rate.Way == PayWay.Thing;

    /// <summary>The city has this number only where people bring much. In all other places it is a choice of the place.</summary>
    public bool ShowsBring => HasBring && (Kind.Bring > 0 || Rate.Bring > 0);

    public int MostCoins => PayRules.MostCoins(Kind, Rate.Way);

    public int MostToBring => PayRules.MostToBring(Kind);

    /// <summary>The same worth in the other way.</summary>
    public PayRow Turned => this with { Rate = PayRules.Turn(Kind, Rate) };
}

/// <summary>The pays that the player can choose, and the orders for them.</summary>
public static class PaySheet
{
    /// <summary>What this place pays, or null when nobody gets coins there.</summary>
    /// <param name="world">The world.</param>
    /// <param name="waiting">The orders that the rules did not do yet. They count at once, so a click in a pause shows.</param>
    /// <param name="place">The building or the site.</param>
    public static PayRow? Of(World world, IEnumerable<Order> waiting, Entity place)
    {
        if (!CoinWords.HasCoins(world) || Ownership.Of(world, place) != Ownership.FirstCity || PlaceParts.WorkPlaces(world, place) == 0)
        {
            return null;
        }
        var (work, type) = PayRules.WorkOf(world, place);
        var all = City(world, waiting, work, type);
        var order = waiting.OfType<ChooseOwnPay>().LastOrDefault(item => item.Place == place.Id);
        var own = order is not null ? order.Rate : PayRules.IsOwn(world, place) ? PayRules.Of(world, place, Ownership.FirstCity) : null;
        return all with { Place = place.Id, Rate = own ?? all.Rate, IsOwn = own is not null };
    }

    /// <summary>One row for each work that the city has: its places, then the sites, then the soldiers.</summary>
    public static IReadOnlyList<PayRow> City(World world, IEnumerable<Order> waiting)
    {
        if (!CoinWords.HasCoins(world))
        {
            return [];
        }
        var types = world.Ours<Building>().Where(item => !Crews.IsSite(world, item.Entity) && Shops.Jobs(world, item.Entity) > 0).Select(item => item.Component.Type).Distinct().Order();
        List<PayRow> rows = [.. types.Select(type => City(world, waiting, PaidWork.Place, type)), City(world, waiting, PaidWork.Site, default)];
        if (world.Ours<Building>().Any(item => item.Component.Role == Role.Training) || world.Ours<Duty>().Any() || world.Ours<Sim.Diplomacy.Journey>().Any() || PayRules.Base(world, Ownership.FirstCity, PaidWork.Service) != PayKind.ForTime.Usual)
        {
            rows.Add(City(world, waiting, PaidWork.Service, default));
        }
        return rows;
    }

    /// <summary>The order for these numbers.</summary>
    public static Order OrderOf(PayRow row) => row.Place == 0 ? new ChoosePay(row.Work, row.Type, row.Rate) : new ChooseOwnPay(row.Place, row.Rate);

    private static PayRow City(World world, IEnumerable<Order> waiting, PaidWork work, BuildingType type) => new(
        work, type, 0,
        waiting.OfType<ChoosePay>().LastOrDefault(item => item.Work == work && item.Type == type)?.Rate ?? PayRules.Base(world, Ownership.FirstCity, work, type), false);
}
