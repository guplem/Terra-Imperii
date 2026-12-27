using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Sim.Money;

/// <summary>Does the orders of the player about the money.</summary>
internal static class CoinOrders
{
    public static Refusal Do(World world, Order order, int city) => order switch
    {
        SellHere sell => Shops.Choose(world, new(sell.Store), sell.IsOn),
        ChooseCoins choose => Levers.Choose(world, city, choose.Lever, choose.Step),
        HoldFeast => CityFeast.Hold(world, city),
        _ => throw new ArgumentException($"{order} is not about money.", nameof(order)),
    };
}
