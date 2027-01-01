using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Money;

public sealed class OwnHandsCoinTests
{
    // Six families in autumn, a store that sells wood, and a wood on the other side of the homes.
    private static CoinTown Autumn(long purse)
    {
        var town = new CoinTown();
        for (var i = 0; i < 40; i++)
        {
            town.Town.Tree(24 + (i % 20 * 2), 26 + (i / 20 * 3));
        }
        town.UntilSale();
        town.World.Set(town.Store, new Selling());
        Fill(town, purse);
        while (Clock.SeasonOf(town.World.Now) != Season.Autumn)
        {
            // There is always bread for the long way to the autumn, and no purse changes on the way.
            town.World.Set(town.Store, new Stock(town.World.Get<Stock>(town.Store).Held.With(Good.Bread, 80 - town.Town.Stored(town.Store, Good.Bread))));
            Fill(town, purse);
            town.Town.Run(500);
        }
        Fill(town, purse);
        return town;
    }

    // Also the families that came later: they share the homes.
    private static void Fill(CoinTown town, long purse)
    {
        foreach (var man in town.World.All<Purse>().Select(item => item.Entity).ToArray())
        {
            Purses.Give(town.World, man, (purse * CoinRules.Hundred) - Purses.Of(town.World, man)!.Coins);
        }
    }

    private static HashSet<(int, OwnReason)> Trees(CoinTown town, long purse)
    {
        HashSet<(int, OwnReason)> cut = [];
        // On the long way to the autumn the purses were empty, and who goes to a tree then still cuts it.
        for (var i = 0; i < 100; i++)
        {
            Fill(town, purse);
            town.Town.Run(20);
        }
        for (var i = 0; i < Calendar.TicksPerDay / 20; i++)
        {
            Fill(town, purse);
            town.Town.Run(20);
            cut.UnionWith(town.World.All<Errand>().Where(item => item.Component is { Kind: ErrandKind.Chop, ForHome: not 0 }).Select(item => (item.Component.To, item.Component.Why)));
        }
        return cut;
    }

    [Fact, Trait("Time", "Long")]
    public void A_poor_family_cuts_more_and_a_rich_one_buys_more()
    {
        var poor = Trees(Autumn(0), 0);
        var rich = Trees(Autumn(900), 900);
        Assert.True(poor.Count >= 4, $"{poor.Count}");
        Assert.Contains(poor, tree => tree.Item2 == OwnReason.EmptyPurse);
        Assert.True(rich.Count * 2 < poor.Count, $"{rich.Count} and {poor.Count}");
    }

    [Fact]
    public void A_family_gets_coins_only_for_the_logs_that_it_does_not_need()
    {
        var town = new CoinTown(families: 1);
        town.UntilSale();
        while (Clock.SeasonOf(town.World.Now) != Season.Autumn)
        {
            // There is always bread for the long way to the autumn.
            town.World.Set(town.Store, new Stock(town.World.Get<Stock>(town.Store).Held.With(Good.Bread, 80 - town.Town.Stored(town.Store, Good.Bread))));
            town.Town.Run(500);
        }
        var home = town.Homes[0];
        town.Town.Building(BuildingType.WoodCamp, 8, 16);
        var tree = town.Town.Tree(14, 30);
        town.World.Set(home, new Stock(Amounts.Of((Good.Bread, 8), (Good.Wood, Pantry.WinterLogs - 2))));
        foreach (var store in town.World.All<Stock>().Where(item => item.Component.Held[Good.Wood] > 0 && item.Entity != home).ToArray())
        {
            town.World.Set(store.Entity, new Stock(store.Component.Held.With(Good.Wood, -store.Component.Held[Good.Wood])));
        }
        foreach (var person in (Entity[])[town.Couples[0].Wife, town.Couples[0].Man])
        {
            town.World.Remove<Job>(person);
            town.World.Remove<Errand>(person);
            town.World.Remove<Stint>(person);
            town.World.Set(person, Needs.Fresh);
        }
        town.Town.Until(() => town.World.All<Errand>().Any(item => item.Component.ForHome == home.Id && item.Component.To == tree.Id), 4_000);
        var keeper = town.World.All<Errand>().Single(item => item.Component.ForHome == home.Id).Entity;
        town.Town.Until(() =>
        {
            Assert.False(town.World.Get<Errand>(keeper).ForHome != 0 && WageSystem.Of(town.World, keeper) is not null);
            return town.Town.Stored(home, Good.Wood) == Pantry.WinterLogs;
        }, 4_000);
        town.Town.Until(() => town.World.TryGet<Errand>(keeper, out var rest) && rest.Kind == ErrandKind.Haul && rest.ForHome == 0 && rest.Good == Good.Wood, 1_000);
        var earned = Purses.Of(town.World, keeper)!.Now(town.World.Now).Earned;
        town.Town.Until(() => !town.World.All<Pile>().Any(item => item.Component.Good == Good.Wood) && town.World.Get<Citizens.Hands>(keeper).Load == Good.None, 2_000);
        town.Town.Run(20);
        Assert.True(Purses.Of(town.World, keeper)!.Now(town.World.Now).Earned > earned);
        Assert.Equal(2, town.Town.Total(Good.Wood) - town.Town.Stored(home, Good.Wood));
    }

    [Fact]
    public void With_savings_the_same_price_is_worth_less_time()
    {
        var town = new CoinTown(families: 1);
        town.UntilSale();
        var man = town.Couples[0].Man;
        long Worth(long purse)
        {
            Fill(town, purse);
            return Thrift.Ticks(town.World, man, 2 * CoinRules.Hundred);
        }
        Assert.True(Worth(0) > Worth(20) && Worth(20) > Worth(900));
    }

    // Who earned little on the last days needs more time for the same price.
    [Fact]
    public void A_price_is_worth_more_time_to_who_earns_little()
    {
        var town = new CoinTown(families: 1);
        town.UntilSale();
        var man = town.Couples[0].Man;
        long Worth(long earned)
        {
            var purse = Purses.Of(town.World, man)!;
            town.World.Set(FamilyUnits.HeadOf(town.World, man), purse with { Past = new([new(earned, 0, 0), new(earned, 0, 0), new(earned, 0, 0)]) });
            return Thrift.Ticks(town.World, man, 2 * CoinRules.Hundred);
        }
        Assert.True(Worth(5_000) > Worth(8_000) && Worth(8_000) > Worth(12_000));

        // One day of luck or bad luck changes little.
        Assert.Equal(Worth(0), Worth(1_000));
    }

    [Fact]
    public void A_family_with_few_coins_can_choose_the_forest_to_save_them() =>
        Assert.Contains(Trees(Autumn(20), 20), tree => tree.Item2 == OwnReason.SavesCoins);
}
