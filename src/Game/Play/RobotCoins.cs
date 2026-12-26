using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Game.Play;

/// <summary>What a robot game asks about the money.</summary>
internal sealed partial class Robot
{
    // `pays` (the city pays for work), `earned:3` (so many families have coins from their work), `sells` (families pay in the market),
    // `bought:3` (so many families paid there), `chest:500` (so many coins lie in it) `sells-here:Store`,
    // and `coin:pay` or `coin:sale` (one is on the screen now).
    private bool? Coins(string[] parts, int number) => parts[0] switch
    {
        "pays" => CoinRules.Pays(play.World) == (number != 0),
        "sells" => CoinRules.Sells(play.World) == (number != 0),
        "earned" => play.World.Ours<Purse>().Count(item => item.Component.Today.Earned + item.Component.Before.Earned > 0) >= number,
        "bought" => play.World.Ours<Purse>().Count(item => item.Component.Today.Spent + item.Component.Before.Spent > 0) >= number,
        "coin" => GetParent().GetChildren().OfType<Goods.CoinsView>().Single().Shows(parts[1] == "pay"),
        "chest" => (CoinRules.Of(play.World)?.Coins ?? 0) >= (long)number * CoinRules.Hundred,
        "sells-here" => play.World.Ours<Building>().Any(item => $"{item.Component.Type}" == parts[1] && Shops.IsOpen(play.World, item.Entity)) == (number != 0),
        _ => null,
    };
}
