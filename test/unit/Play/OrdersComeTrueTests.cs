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
    [InlineData(true)]
    [InlineData(false)]
    public void The_rest_of_a_load_goes_where_there_is_room(bool hasOther)
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        World.Set(store, new Stock(Amounts.Of((Good.Wood, Storage.Room(World, store, Good.Wood) - 1))));
        var other = hasOther ? _town.Building(BuildingType.Store, 40, 40) : default;
        var me = _town.Person(20, 20);
        World.Set(me, new Hands(Good.Wood, 2, Good.None));
        var deed = Click([me.Id], store);
        Assert.Contains("There is room only for 1 log. The rest goes to another place with room, or on the ground", deed.Result, StringComparison.Ordinal);
        _town.Until(() => World.Get<Hands>(me).Load == Good.None && !World.Has<Errand>(me), Long);
        Assert.Equal(0, Storage.Room(World, store, Good.Wood));
        Assert.Equal(1, hasOther ? _town.Stored(other, Good.Wood) : World.All<Pile>().Sum(item => item.Component.Amount));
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
}
