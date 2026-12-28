using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Terrain;

namespace Terra.Sim.Tests.Money;

// Six families in a village with a well, a store, a bakery with bread, and a market.
internal sealed class CoinTown
{
    private readonly Entity[] _camps = [];

    /// <param name="hasCoins">The city has a chest.</param>
    /// <param name="hasMarket">So it pays.</param>
    /// <param name="families">Each one has a home.</param>
    /// <param name="hasWork">Three wood camps never have enough, so each family gets a full pay. Without them, most people only carry.</param>
    public CoinTown(bool hasCoins = true, bool hasMarket = true, int families = 6, bool hasWork = false)
    {
        Town = new SmallTown(96);
        if (hasCoins)
        {
            CoinRules.Allow(Town.World);
        }
        Town.Building(BuildingType.Well, 40, 30, goods: [(Good.Water, 12)]);
        Store = Town.Building(BuildingType.Store, 30, 44, goods: [(Good.Bread, 80), (Good.Wood, 80), (Good.Stone, 40), (Good.Straw, 12)]);
        Market = hasMarket ? Town.Building(BuildingType.Market, 44, 44, goods: [(Good.Bread, 60)]) : default;
        for (var i = 0; i < families; i++)
        {
            Homes.Add(Town.Building(BuildingType.Hut, 24 + (i * 6), 36));
            Couples.Add(Couple(26 + (i * 6), 40));
        }
        if (hasWork)
        {
            _camps = [.. Enumerable.Range(0, 3).Select(i => Town.Building(BuildingType.WoodCamp, 28 + (i * 12), 16))];
            Plant();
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
        var wood = _camps.Length > 0 ? 12 : 80;
        World.Set(Store, new Stock(held.With(Good.Bread, bread - held[Good.Bread]).With(Good.Wood, wood - held[Good.Wood])));
        foreach (var camp in _camps)
        {
            var logs = World.Get<Stock>(camp).Held;
            World.Set(camp, new Stock(logs.With(Good.Wood, -logs[Good.Wood])));
        }
        Plant();
    }

    // The wood grows again at once.
    private void Plant()
    {
        if (_camps.Length == 0)
        {
            return;
        }
        var trees = World.All<Tree>().Select(item => Cell.Of(World.Get<Position>(item.Entity))).ToHashSet();
        for (var i = 0; i < 60; i++)
        {
            var (c, r) = (24 + (i % 20 * 2), 4 + (i / 20 * 3));
            if (!trees.Contains(new Cell(c, r)))
            {
                Town.Tree(c, r);
            }
        }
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
