using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What the pointer says before the click is what the people then do.</summary>
public sealed class WordsComeTrueTests
{
    private const int Long = 5_000;

    private static readonly Texts English = Texts.Load("en");

    private SmallTown _town = new();

    private int[] People(int count, int c = 20, int r = 20) => [.. Enumerable.Range(0, count).Select(i => _town.Person(c + i, r).Id)];

    private Foretold Ask(int[] people, Entity target)
    {
        var click = new SmartClick(_town.World);
        return click.Words(English).Of(click.At(people, target.Id, _town.World.Get<Position>(target))!, target.Id, people.Length);
    }

    private Foretold Click(int[] people, Entity target)
    {
        var deed = Ask(people, target);
        foreach (var order in deed.Orders)
        {
            _town.Order(order);
        }
        _town.Run(2);
        return deed;
    }

    private Errand HaulOf(int person)
    {
        _town.Until(() => _town.World.TryGet<Errand>(new(person), out var errand) && errand.Kind == ErrandKind.Haul, Long);
        return _town.World.Get<Errand>(new(person));
    }

    private Entity City(string name)
    {
        var city = _town.World.Create();
        _town.World.Set(city, new City(name, SmallTown.At(60, 60)));
        return city;
    }

    [Fact]
    public void A_click_cancels_the_own_errand_so_its_goods_leave_the_room_free()
    {
        _town.Building(BuildingType.Store, 30, 24);
        var site = _town.Site(BuildingType.WoodCamp, 24, 30);
        var cost = _town.World.Get<Building>(site).Kind.Cost[Good.Wood];
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, cost - 2))));
        var people = People(1);
        Click(people, _town.Tree(24, 26));
        Assert.Equal(site.Id, HaulOf(people[0]).To);
        Assert.Contains("to the nearest site", Click(people, _town.Tree(20, 26)).Result, StringComparison.Ordinal);
        Assert.Equal(site.Id, HaulOf(people[0]).To);
    }

    [Fact]
    public void Another_amount_for_the_same_home_replaces_the_one_on_the_way()
    {
        var store = _town.Building(BuildingType.Store, 30, 24, 0, (Good.Bread, 20));
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        _town.World.Set(hut, new Household(3, true, 0, false, false));
        var people = People(1);
        _town.World.Set(new(people[0]), new Resident(hut.Id));
        var click = new SmartClick(_town.World);
        var room = Storage.Room(_town.World, hut, Good.Bread);
        _town.World.Set(new(people[0]), new Errand(ErrandKind.Haul, hut.Id, store.Id, Good.Bread, room));
        Assert.Equal("order.carry", click.Bring(people, new(store.Id, Good.Bread, 1), hut.Id).Text);

        // The promise of somebody else still counts.
        Assert.Equal("refusal.NoRoom", click.Bring(People(1, 30, 30), new(store.Id, Good.Bread, 1), hut.Id).Text);
    }

    [Fact]
    public void A_tree_in_the_fog_is_no_part_of_the_words()
    {
        _town = new(200);
        var people = People(3);
        Sights.Begin(_town.World, new(IsMapKnown: false, HasFog: true));
        _town.Run(2);
        var edge = Enumerable.Range(20, 170).First(c => Sights.Of(_town.World, 0, SmallTown.At(c, 20)) == View.Unknown);
        var tree = _town.Tree(edge - 2, 20);
        _town.Tree(edge + 1, 20);
        _town.Tree(edge + 2, 20);
        var deed = Click(people, tree);
        Assert.Equal(("Cut this tree", tree.Id), (deed.Title, Assert.Single(deed.Touched)));
        Assert.All(people, person => Assert.True(_town.World.Has<Errand>(new(person))));
    }

    [Fact]
    public void A_tree_over_the_water_is_no_part_of_the_words()
    {
        _town = new(ground: (c, _) => c is >= 26 and < 30 ? Ground.Sea : Ground.Grass);
        var near = _town.Tree(24, 26);
        _town.Tree(30, 26);
        Assert.Equal("Cut this tree", Ask(People(2), near).Title);
    }

    [Fact]
    public void A_load_that_fits_only_in_part_says_so()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        var most = Storage.Room(_town.World, store, Good.Wood);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Wood, most - 1))));
        var people = People(1);
        _town.World.Set(new(people[0]), new Hands(Good.Wood, 2, Good.None));
        Assert.Contains("There is room only for 1 log. The rest goes to another place with room, or on the ground", Ask(people, store).Result, StringComparison.Ordinal);

        // From a pile, nobody takes more than fits.
        var other = People(1, 24, 24);
        var pile = Piles.Drop(_town.World, SmallTown.At(26, 26), Good.Wood, 5);
        Assert.Equal(("Bring 1 log to the store", "Still here after that: 4 logs"), Ask(other, pile) is var deed ? (deed.Title, deed.Result) : default);
    }

    [Fact]
    public void A_worker_whom_the_player_leads_keeps_the_job()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        var jobs = _town.World.Get<Building>(mill).Kind.Jobs;
        foreach (var worker in People(jobs, 24, 24))
        {
            _town.World.Set(new(worker), new Job(mill.Id, false));
            _town.World.Set(new(worker), new Controlled());
        }
        Assert.True(Ask(People(1), mill).IsRefused);
    }

    [Fact]
    public void A_tree_on_the_land_of_a_neighbor_makes_them_complain()
    {
        var veii = City("Veii");
        var store = _town.Building(BuildingType.Store, 40, 40);
        _town.World.Set(store, new Owner(veii.Id));
        Assert.Contains("the land of Veii", Ask(People(1), _town.Tree(36, 36)).Result, StringComparison.Ordinal);
        Assert.DoesNotContain("the land of", Ask(People(1, 10, 10), _town.Tree(5, 5)).Result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_carrier_for_a_site_says_that_a_cart_comes_too()
    {
        _town.Building(BuildingType.Store, 6, 28, 0, (Good.Wood, 60), (Good.Stone, 60));
        _town.Run(1);
        var site = _town.Site(BuildingType.Store, 50, 28);
        var deed = Ask(People(1, 10, 28), site);
        Assert.Contains(deed.Orders, order => order is Send { Errand.By: not 0 });
        Assert.Contains("With a cart", deed.Result, StringComparison.Ordinal);
    }

    [Fact]
    public void Another_farm_is_not_the_old_farm()
    {
        var (old, next) = (_town.Building(BuildingType.Mill, 10, 10), _town.Building(BuildingType.Mill, 30, 30));
        var people = People(1);
        _town.World.Set(new(people[0]), new Job(old.Id, true));
        Assert.Contains("Leaves the work in another building of this kind", Ask(people, next).Result, StringComparison.Ordinal);
        _town.World.Set(new(people[0]), new Job(_town.Building(BuildingType.WoodCamp, 40, 10).Id, true));
        Assert.Contains("Leaves the old work: Wood camp", Ask(people, next).Result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_site_is_no_building_yet_and_a_full_order_for_it_is_enough()
    {
        var store = _town.Building(BuildingType.Store, 30, 24, 0, (Good.Wood, 40));
        var site = _town.Site(BuildingType.WoodCamp, 24, 30);
        var cost = _town.World.Get<Building>(site).Kind.Cost[Good.Wood];
        var people = People(1);
        var click = new SmartClick(_town.World);
        var wait = click.All(people, site.Id, _town.World.Get<Position>(site)).Single(choice => choice.Key == SmartClick.WaitKey);
        Assert.Equal("Go to this site", click.Words(English).Of(wait.Response!, site.Id).Title);
        _town.World.Set(new(People(1, 34, 34)[0]), new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Wood, cost));
        Assert.Equal("order.no-need", click.Bring(people, new(store.Id, Good.Wood, 1), site.Id).Text);
    }
}
