using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>An order goes on to its end here, and the words from before the click are still true.</summary>
public sealed class OrdersComeTrueTests
{
    private const int Long = 5_000;

    private static readonly Texts English = Texts.Load("en");

    private readonly SmallTown _town = new();

    private World World => _town.World;

    private Foretold Click(int[] people, Entity target) => Give(new SmartClick(World), people, target, null);

    private Foretold Give(SmartClick click, int[] people, Entity target, Response? response)
    {
        response ??= click.At(people, target.Id, World.Get<Position>(target))!;
        var deed = click.Words(English).Of(response, target.Id, people.Length);
        foreach (var order in deed.Orders)
        {
            _town.Order(order);
        }
        _town.Run(2);
        return deed;
    }

    private int OnTheWay(Entity into) => World.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Haul && item.Component.To == into.Id).Sum(item => item.Component.Amount);

    // A site that needs one more log, and nobody can build yet.
    private Entity AlmostFull()
    {
        var site = _town.Site(BuildingType.WoodCamp, 24, 30);
        World.Set(site, new Stock(World.Get<Building>(site).Kind.Cost.With(Good.Wood, -1)));
        World.Set(site, new WorkDone(World.Get<Building>(site).Kind.Work - 1));
        return site;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_missing_log_needs_one_person_also_when_one_is_on_the_way(bool isFromTheList)
    {
        var store = _town.Building(BuildingType.Store, 40, 24, 0, (Good.Wood, 20));
        var site = AlmostFull();
        var (a, b) = (_town.Person(20, 20).Id, _town.Person(21, 20).Id);
        World.Set(new(a), new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Wood, 1));
        var click = new SmartClick(World);
        Give(click, [b, a], site, isFromTheList ? click.Bring([b, a], new(store.Id, Good.Wood, 1), site.Id) : null);
        Assert.Equal((false, 1), (Construction.CanBuild(World, site), OnTheWay(site)));
        _town.Until(() => OnTheWay(site) == 0, Long);
        Assert.Empty(World.All<Pile>());
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(5, true)]
    public void A_neighbor_complains_only_after_many_trees(int count, bool complains)
    {
        var veii = World.Create();
        World.Set(veii, new City("Veii", SmallTown.At(40, 40)));
        World.Set(_town.Building(BuildingType.Store, 40, 40), new Owner(veii.Id));
        var trees = Enumerable.Range(0, count).Select(i => _town.Tree(32 + (i % 3 * 2), 32 + (i / 3 * 2))).ToArray();
        var deed = Click([.. Enumerable.Range(0, count).Select(i => _town.Person(20 + i, 20).Id)], trees[0]);
        Assert.Contains("the land of Veii", deed.Result, StringComparison.Ordinal);
        Assert.Contains(complains ? "They complain when they see this" : "Many trees make them complain", deed.Result, StringComparison.Ordinal);
        _town.Until(() => trees.All(tree => !World.Has<Terra.Sim.Terrain.Tree>(tree)), Long);
        Assert.Equal(complains, Grievances.IsOpen(World, Assert.Single(Grievances.Of(World, veii.Id, Ownership.FirstCity)).Grievance));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_cart_with_more_than_the_room_says_so(bool isLed)
    {
        var store = _town.Building(BuildingType.Store, 6, 28);
        _town.Run(1);
        World.Set(store, new Stock(Amounts.Of((Good.Wood, Storage.Room(World, store, Good.Wood) - 1))));
        var cart = World.All<Carrier>()[0].Entity;
        var at = SmallTown.At(30, 30);
        World.Set(cart, at);
        World.Set(cart, World.Get<Carrier>(cart) with { Load = Good.Wood, Amount = 10, Poles = at with { X = at.X + 1_400 } });
        var me = _town.Person(34, 30);
        if (isLed)
        {
            World.Set(me, World.Get<Carrier>(cart).Poles);
            World.Set(cart, World.Get<Carrier>(cart) with { Leader = me.Id });
        }
        var deed = Click([me.Id], cart);
        Assert.StartsWith("Bring 10 logs", deed.Title, StringComparison.Ordinal);
        Assert.Contains("There is room only for 1 log. The rest stays on the cart", deed.Result, StringComparison.Ordinal);
        _town.Until(() => World.Get<Carrier>(cart).Leader == me.Id, Long);
        _town.Until(() => World.Get<Carrier>(cart).Leader == 0, Long);
        Assert.Equal((0, 9), (Storage.Room(World, store, Good.Wood), World.Get<Carrier>(cart).Amount));
    }

    [Fact]
    public void Another_click_on_the_site_does_not_end_the_delivery()
    {
        var store = _town.Building(BuildingType.Store, 40, 24, 0, (Good.Wood, 20));
        var site = AlmostFull();
        var me = _town.Person(20, 20);
        World.Set(me, new Hands(Good.Stone, 1, Good.None));
        var click = new SmartClick(World);
        Give(click, [me.Id], site, click.Bring([me.Id], new(store.Id, Good.Wood, 1), site.Id));
        World.Set(me, new Hands(Good.Stone, 1, Good.None));
        Assert.Contains("1 log", Click([me.Id], site).Result, StringComparison.Ordinal);
        Assert.Equal(1, OnTheWay(site));
        _town.Until(() => Storage.Room(World, site, Good.Wood) == 0, Long);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(6)]
    public void Nothing_is_on_the_way_from_an_empty_store(int x)
    {
        // The store far from the site is worth a cart.
        var isByCart = x == 6;
        var store = _town.Building(BuildingType.Store, x, 28, 0, (Good.Wood, isByCart ? 60 : 1));
        _town.Run(1);
        var site = isByCart ? _town.Site(BuildingType.Store, 50, 28) : AlmostFull();
        var (me, other) = (_town.Person(10, 28).Id, _town.Person(12, 28).Id);
        Click([me], site);
        Assert.Equal(isByCart, World.Get<Errand>(new(me)).By != 0);
        World.Set(store, new Stock(Amounts.Empty));
        Assert.All((int[][])[[me], [other], [me, other]], people =>
            Assert.Equal("order.site-waits", new SmartClick(World).At(people, site.Id, World.Get<Position>(site))!.Text));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_log_in_a_pile_is_for_one_person(bool isOneOnTheWay)
    {
        var site = AlmostFull();
        World.Set(site, new Stock(World.Get<Building>(site).Kind.Cost.With(Good.Wood, -3)));
        var pile = Piles.Drop(World, SmallTown.At(26, 24), Good.Wood, 1);
        var (a, b) = (_town.Person(20, 20).Id, _town.Person(21, 20).Id);
        if (isOneOnTheWay)
        {
            World.Set(new(a), new Errand(ErrandKind.Haul, site.Id, pile.Id, Good.Wood, 1));
        }
        var had = World.Get<Stock>(site).Held[Good.Wood];
        var deed = Click([a, b], site);
        Assert.Contains("1 log", deed.Result, StringComparison.Ordinal);
        Assert.Equal(1, OnTheWay(site));
        _town.Until(() => OnTheWay(site) == 0, Long);
        Assert.Equal(had + 1, World.Get<Stock>(site).Held[Good.Wood]);
    }
}
