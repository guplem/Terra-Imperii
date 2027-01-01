using Terra.Sim.Money;
using Terra.Sim.Notices;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class CoinNoticeTests
{
    // The forecast repeats the last days, and a turn of the season can make it wrong. What the chest really did counts more.
    [Theory]
    [InlineData(-20_000, true)]
    [InlineData(20_000, false)]
    public void The_city_warns_of_an_empty_chest_only_when_the_chest_did_not_grow(int grown, bool warns)
    {
        var town = new CoinTown();
        town.UntilSale();
        town.Town.Run(300);
        CoinRules.Change(town.World, 0, chest => chest with
        {
            ShortIn = 2,
            Percent = PayPart.Usual,
            Past = new([CoinDay.None with { Chest = chest.Coins - grown }, CoinDay.None with { Chest = chest.Coins }]),
        });
        town.Town.Run(150);
        Assert.Equal(2, town.Chest.ShortIn);
        Assert.Equal(warns, town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.ChestFalls));
    }
}
