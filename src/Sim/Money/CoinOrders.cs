using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Sim.Money;

/// <summary>Does the orders of the player about the money.</summary>
internal static class CoinOrders
{
    public static Refusal Do(World world, Order order, int city) => order switch
    {
        SellHere sell => Shops.Choose(world, new(sell.Store), sell.IsOn),
        ChooseTax tax => Budget.ChooseTax(world, city, tax.Step),
        ChoosePrice price => PriceRules.Choose(world, city, price.Good, price.Coins),
        FixPrice fix => PriceRules.ChooseOwn(world, new(fix.Store), fix.Good, fix.Coins),
        FreePrice free => PriceRules.ChooseOwn(world, new(free.Store), free.Good, null),
        ChoosePay pay => PayRules.Choose(world, city, pay.Work, pay.Type, pay.Rate),
        ChooseOwnPay own => PayRules.ChooseOwn(world, city, new(own.Place), own.Rate),
        HoldFeast => CityFeast.Hold(world, city),
        _ => throw new ArgumentException($"{order} is not about money.", nameof(order)),
    };
}
