using Terra.Play.Cities;
using Terra.Play.Money;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;

namespace Terra.Game.Play;

/// <summary>What a robot game asks about the money.</summary>
internal sealed partial class Robot
{
    // `day` (the sun is up), `pays` (the city pays for work), `wages:3` (so many families have coins from their work), `sells` (families pay in the market),
    // `bought:3` (so many families paid there), `chest:500` (so many coins lie in it) `sells-here:Store`, `money` (the page of the chest),
    // `tax:2` (its step), `price:Bread:7` (of the city), `own-price:Store:Bread:3` (one of them has this price of its own), `feast` (one comes),
    // `pay:Quarry:9` (the number of the city), `own-pay:Quarry:12` (one of them has its own number, and 0: none has one),
    // and `coin:pay` or `coin:sale` (one is on the screen now).
    private bool? Coins(string[] parts, int number) => parts[0] switch
    {
        // Nobody works at night, so nobody gets a pay then.
        "day" => !Clock.IsNight(play.World.Now),
        "pays" => CoinRules.Pays(play.World) == (number != 0),
        "sells" => CoinRules.Sells(play.World) == (number != 0),
        "wages" => play.World.Ours<Purse>().Count(item => item.Component.Today.Earned + item.Component.Before.Earned > 0) >= number,
        "bought" => play.World.Ours<Purse>().Count(item => item.Component.Today.Spent + item.Component.Before.Spent > 0) >= number,
        "coin" => GetParent().GetChildren().OfType<Goods.CoinsView>().Single().Shows(parts[1] == "pay"),
        "chest" => (CoinRules.Of(play.World)?.Coins ?? 0) >= (long)number * CoinRules.Hundred,
        "money" => play.IsChestOpen == (number != 0),
        "tax" => CoinRules.BudgetOf(play.World).Tax == number,
        "price" => CoinRules.BudgetOf(play.World).Coins(Enum.Parse<Good>(parts[1])) == number,
        "own-price" => play.World.Ours<Building>().Any(item => $"{item.Component.Type}" == parts[1] && PriceRules.IsOwn(play.World, item.Entity, Enum.Parse<Good>(parts[2])) && PriceRules.At(play.World, item.Entity, Enum.Parse<Good>(parts[2]), Ownership.FirstCity).Coins == number * CoinRules.Hundred),
        "pay" => PaySheet.City(play.World, []).Any(row => PayWords.Key(row) == parts[1] && (row.HasCoins ? row.Rate.Coins : row.Rate.Bring) == number),
        "own-pay" => play.World.Ours<Building>().Where(item => $"{item.Component.Type}" == parts[1]).Select(item => PaySheet.Of(play.World, [], item.Entity)).Any(row => row is { IsOwn: true } && (number == 0 || row.Rate.Coins == number)) == (number != 0),
        "feast" => CityFeast.Next(play.World) is not null == (number != 0),
        "sells-here" => play.World.Ours<Building>().Any(item => $"{item.Component.Type}" == parts[1] && Shops.IsOpen(play.World, item.Entity)) == (number != 0),
        _ => null,
    };
}
