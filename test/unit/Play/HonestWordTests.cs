using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The words before a click promise nothing that the rules refuse, and they hide no loss.</summary>
public sealed class HonestWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private SmallTown _town = new();

    private Foretold Ask(int[] people, int target, Position at)
    {
        var click = new SmartClick(_town.World);
        return click.Words(English).Of(click.At(people, target, at)!, target, people.Length);
    }

    private Foretold Ask(int[] people, Entity target) => Ask(people, target.Id, _town.World.Get<Position>(target));

    [Fact]
    public void A_site_with_trees_says_that_they_come_first()
    {
        _town.Tree(30, 30);
        var site = _town.Site(BuildingType.WoodCamp, 30, 30);
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 20));
        var (one, other) = (_town.Person(20, 20).Id, _town.Person(21, 20).Id);
        Assert.Equal(("Build: Wood camp", "Cuts the trees, brings the material and builds until it is ready"), Ask([one], site) is var deed ? (deed.Title, deed.Result) : default);
        Assert.Equal("2 people cut the trees, bring the material and build until it is ready", Ask([one, other], site).Result);
    }

    [Fact]
    public void A_place_that_is_too_far_in_the_cold_says_so_before_the_click()
    {
        _town = new(160);
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        var temple = _town.Building(BuildingType.Temple, 90, 20);
        _town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart + 10);
        var person = _town.Settler(21, 25, 25, Needs.Fresh with { Warmth = 200 });
        _town.World.Set(person, new Resident(hut.Id));
        Assert.Equal(English["refusal.TooCold"], Ask([person.Id], temple).Title);
        _town.World.Set(person, Needs.Fresh);
        Assert.False(Ask([person.Id], _town.Building(BuildingType.Temple, 30, 20)).IsRefused);
    }

    [Fact]
    public void A_new_soldier_reads_which_work_ends()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 30, 30);
        var person = _town.Person(20, 20);
        _town.World.Set(person, new Job(camp.Id, true));
        var click = new SmartClick(_town.World);
        var words = click.Words(English).Of(click.Attack([person.Id], 0, SmallTown.At(26, 26))!, 0);
        Assert.Contains("Leaves the old work: Wood camp", words.Result, StringComparison.Ordinal);
        _town.Order(words.Orders[0]);
        _town.Run(1);
        Assert.True(_town.World.Has<Duty>(person) && !_town.World.Has<Job>(person));
    }

    [Fact]
    public void A_soldier_with_no_way_on_foot_reads_why_and_a_walker_reads_of_the_swim()
    {
        _town = new(ground: (c, _) => c is >= 26 and < 34 ? Ground.Sea : Ground.Grass);
        var click = new SmartClick(_town.World);
        Foretold Words(int column, bool isAttack)
        {
            var (people, place) = (new[] { _town.Person(20, 20).Id }, SmallTown.At(column, 20));
            return click.Words(English).Of((isAttack ? click.Attack(people, 0, place) : click.At(people, 0, place))!, 0);
        }
        Assert.StartsWith("A soldier needs a way on foot", Words(40, true).Title, StringComparison.Ordinal);
        Assert.StartsWith("Take this place", Words(24, true).Title, StringComparison.Ordinal);
        Assert.Contains("Swims there", Words(40, false).Result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_child_brings_no_load_by_order()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        var child = _town.Person(20, 20, 10);
        _town.World.Set(child, new Hands(Good.Wood, 1, Good.None));
        Assert.StartsWith("Go to the store", Ask([child.Id], store).Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Who_leaves_the_city_takes_no_orders()
    {
        var (leaver, other) = (_town.Person(20, 20), _town.Person(22, 20));
        _town.World.Set(leaver, new Leaving(SmallTown.At(2, 2), 0));
        var tree = _town.Tree(30, 30);
        Assert.Equal("This person is leaving for ever", Ask([leaver.Id], tree).Title);
        Assert.Equal("This person is leaving for ever", new SmartClick(_town.World).Attack([leaver.Id], 0, SmallTown.At(26, 26)) is { } no ? English[no.Text] : "");
        Assert.Equal(other.Id, Assert.IsType<Send>(Assert.Single(Ask([leaver.Id, other.Id], tree).Orders)).Person);
    }

    [Fact]
    public void The_rest_of_a_tree_stays_when_no_place_has_room()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Wood, Storage.Room(_town.World, store, Good.Wood) - 2))));
        Assert.Contains("The rest stays there, because no store has room", Ask([_town.Person(20, 20).Id], _town.Tree(24, 26)).Result, StringComparison.Ordinal);
    }
}
