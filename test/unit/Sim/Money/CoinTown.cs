using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;

namespace Terra.Sim.Tests.Money;

// Six families in a village with a well, a store, a bakery with bread, and a market.
internal sealed class CoinTown
{
    public CoinTown(bool hasCoins = true, bool hasMarket = true, int families = 6)
    {
        Town = new SmallTown(96);
        if (hasCoins)
        {
            CoinRules.Allow(Town.World);
        }
        Town.Building(BuildingType.Well, 40, 30, goods: [(Good.Water, 8)]);
        Store = Town.Building(BuildingType.Store, 30, 44, goods: [(Good.Bread, 80), (Good.Wood, 80), (Good.Stone, 40), (Good.Straw, 12)]);
        Market = hasMarket ? Town.Building(BuildingType.Market, 44, 44, goods: [(Good.Bread, 60)]) : default;
        for (var i = 0; i < families; i++)
        {
            Homes.Add(Town.Building(BuildingType.Hut, 24 + (i * 6), 36));
            Couples.Add(Couple(26 + (i * 6), 40));
        }
    }

    public SmallTown Town { get; }

    public World World => Town.World;

    public Entity Store { get; }

    public Entity Market { get; }

    public List<Entity> Homes { get; } = [];

    public List<(Entity Wife, Entity Man)> Couples { get; } = [];

    public Chest Chest => CoinRules.Of(World)!;

    public (Entity Wife, Entity Man) Couple(int c, int r)
    {
        var (wife, man) = (Town.Person(c, r), Town.Person(c + 1, r));
        foreach (var one in (Entity[])[wife, man])
        {
            World.Set(one, Needs.Fresh);
        }
        World.Set(man, World.Get<Citizen>(man) with { Sex = Sex.Male });
        World.Set(wife, new Family(man.Id, 0, 0, World.Now));
        World.Set(man, new Family(wife.Id, 0, 0));
        return (wife, man);
    }

    public void Bake(int bread = 80)
    {
        var held = World.Get<Stock>(Store).Held;
        World.Set(Store, new Stock(held.With(Good.Bread, bread - held[Good.Bread]).With(Good.Wood, 80 - held[Good.Wood])));
    }

    // The bread comes from nowhere, so the test looks only at the coins.
    public void Days(int days)
    {
        for (var i = 0; i < days * 4; i++)
        {
            Bake();
            Town.Run(Calendar.TicksPerDay / 4);
        }
    }

    public void UntilSale() => Town.Until(() => CoinRules.Sells(World), 3 * Calendar.TicksPerDay);
}
