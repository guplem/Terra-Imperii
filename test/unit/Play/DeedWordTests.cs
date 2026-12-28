using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DeedWordTests
{
    private static readonly Texts English = Texts.Load("en");

    // Not from a right click: a building of the menu, a change of a building, or a stroke in a fight by hand.
    private static readonly string[] Elsewhere = ["order.placed", "order.replace", "order.replace-some"];

    private readonly SmallTown _town = new(ground: (c, _) => c is >= 50 and < 54 ? Ground.Sea : Ground.Grass);

    private int[] People(int count, int c = 20, int r = 20) => [.. Enumerable.Range(0, count).Select(i => _town.Person(c + i, r).Id)];

    private Foretold Ask(int[] people, Entity target)
    {
        var click = new SmartClick(_town.World);
        return click.Words(English).Of(click.At(people, target.Id, _town.World.Get<Position>(target))!, target.Id, people.Length);
    }

    private (string, string) Read(int[] people, Entity target) => Ask(people, target) is var deed ? (deed.Title, deed.Result) : default;

    [Fact]
    public void Each_answer_has_its_words_before_the_click()
    {
        var spoken = DeedWords.Known.ToHashSet();
        var refused = DeedWords.Refusals.ToHashSet();
        Assert.Equal([], English.Keys.Where(key => key.StartsWith("order.", StringComparison.Ordinal))
            .Where(key => !spoken.Contains(key) && !refused.Contains(key) && !Elsewhere.Contains(key)));
        Assert.Equal([], spoken.Intersect(refused));
    }

    [Fact]
    public void A_tree_says_where_its_first_logs_go()
    {
        var tree = _town.Tree(30, 30);
        Assert.Equal(("Cut this tree", "The logs stay there, because no store has room"), Read(People(1), tree));
        _town.Building(BuildingType.Store, 10, 10);
        var (one, three) = (People(1), People(3));
        Assert.Equal(("Cut this tree", "Then brings 2 logs to the store. Carriers fetch the rest"), Read(one, tree));
        _town.Tree(31, 30);
        Assert.Equal(("Cut 2 trees", "Then 3 people bring 6 logs to the store. Carriers fetch the rest"), Read(three, tree));
        _town.World.Set(new(one[0]), new Hands(Good.Stone, 2, Good.None));
        Assert.StartsWith("Puts 2 stones on the ground first. Then brings", Ask(one, tree).Result, StringComparison.Ordinal);
    }

    [Fact]
    public void A_workplace_says_that_the_job_lasts_and_who_loses_one()
    {
        var (camp, mill) = (_town.Building(BuildingType.WoodCamp, 30, 30), _town.Building(BuildingType.Mill, 20, 30));
        var people = People(3);
        Assert.Equal("Food is short, and this work helps", Ask([people[0]], mill).Result);
        Assert.Equal("Food is short: works here for one day, then can go to help", Ask([people[0]], camp).Result);
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, 300), (Good.Wood, 90));
        _town.Settler(50, 50);
        var deed = Ask([people[0]], mill);
        Assert.Equal(("Mill: work here", "Works here, until something urgent is short", Lasts.FromNowOn), (deed.Title, deed.Result, deed.Lasts));
        _town.World.Set(new(people[0]), new Job(camp.Id, false));
        _town.World.Set(new(people[1]), new Job(mill.Id, false));
        var name = PersonWords.Name(_town.World, English, people[1]);
        Assert.Equal($"Works here, until something urgent is short. Leaves the old work: Wood camp. {name} loses the job here", Ask([people[0]], mill).Result);
        Assert.Contains("Only 1 of 2 can do this", Ask([people[0], people[2]], mill).Result, StringComparison.Ordinal);
        _town.Order(new AssignJob(people[0], mill.Id));
        _town.Run(1);
        Assert.False(_town.World.TryGet<Job>(new(people[1]), out var job) && job.Workplace == mill.Id);
        Assert.Equal("Already works here. Works here, until something urgent is short", Ask([people[0]], mill).Result);
        _town.Order(new FixJob(people[0], true));
        _town.Run(1);
        Assert.Equal("Already works here, and always stays", Ask([people[0]], mill).Result);
    }

    [Fact]
    public void A_site_says_that_its_people_do_all_the_work_and_which_job_they_leave()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 20), (Good.Straw, 6));
        var site = _town.Site(BuildingType.Hut, 30, 30);
        Assert.Equal(("Build: Hut", "3 people bring the material and build until it is ready"), Read(People(3), site));
        var people = People(1);
        _town.World.Set(new Entity(people[0]), new Job(_town.Building(BuildingType.Mill, 10, 30).Id, false));
        Assert.Equal("Brings the material and builds until it is ready. Leaves the old work: Mill", Ask(people, site).Result);
    }

    [Fact]
    public void Goods_say_what_goes_and_what_stays()
    {
        _town.Building(BuildingType.Store, 24, 24);
        var pile = Piles.Drop(_town.World, SmallTown.At(30, 30), Good.Wood, 5);
        Assert.Equal(("Bring 2 logs to the store", "Still here after that: 3 logs"), Read(People(1), pile));
        Assert.Equal(("Bring 5 logs to the store", "Then the 3 people go back to their own work"), Read(People(3), pile));

        // Who holds a log already goes straight to the store.
        var me = People(1);
        _town.World.Set(new(me[0]), new Hands(Good.Wood, 1, Good.None));
        Assert.Equal(("Bring 1 log to the store", "Still here after that: 5 logs"), Read(me, pile));
    }

    [Fact]
    public void Bare_ground_needs_no_words_and_a_refusal_says_the_same_as_after_the_click()
    {
        var click = new SmartClick(_town.World);
        var (words, people) = (click.Words(English), People(2));
        Foretold At(int c, int r) => words.Of(click.At(people, 0, SmallTown.At(c, r))!, 0);
        Assert.True(At(30, 30).IsQuiet);
        Assert.Equal(("Go there", "2 people swim there and get wet", false), (At(58, 30).Title, At(58, 30).Result, At(58, 30).IsQuiet));
        var far = words.Of(click.At(people, _town.Tree(58, 30).Id, SmallTown.At(58, 30))!, 0);
        Assert.Equal((true, "There is no way to that place", false), (far.IsRefused, far.Title, far.IsQuiet));
        var store = _town.Building(BuildingType.Store, 30, 30);
        Assert.Equal(("Go to the store", "2 people wait there for a minute"), Read([_town.Person(20, 24, 10).Id, _town.Person(21, 24, 10).Id], store));
        _town.World.Set(new(people[0]), new Duty(DutyKind.Defend, 0, new([new(20, 20)]), 0, 0, 0));
        Assert.Contains("No soldier any more", Ask(people, store).Result, StringComparison.Ordinal);
    }

    [Fact]
    public void The_look_before_a_click_changes_nothing_in_the_world()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, 9));
        var things = (Entity[])[_town.Tree(30, 30), _town.Site(BuildingType.Hut, 40, 40), _town.Building(BuildingType.Mill, 30, 20)];
        var people = People(4);
        var before = _town.World.StateHash();
        foreach (var thing in things)
        {
            Assert.NotEmpty(Ask(people, thing).Title);
            Assert.NotEmpty(new SmartClick(_town.World).All(people, thing.Id, _town.World.Get<Position>(thing)));
        }
        Assert.Equal(before, _town.World.StateHash());
    }

    [Fact]
    public void The_words_about_a_tree_come_true()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        var (me, tree) = (People(1, 24), _town.Tree(24, 26));
        var deed = Ask(me, tree);
        Assert.StartsWith("Then brings 2 logs to the store", deed.Result, StringComparison.Ordinal);
        foreach (var order in deed.Orders)
        {
            _town.Order(order);
        }
        _town.Until(() => _town.Stored(store, Good.Wood) == 2, 4_000);
        Assert.Equal(2, _town.Total(Good.Wood) - _town.World.All<Pile>().Sum(item => item.Component.Amount));
    }
}
