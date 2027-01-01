using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The clicks with Shift, and the list above the card of a person.
public sealed class PersonStepTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();
    private readonly List<Order> _waiting = [];
    private readonly SmartClick _click;
    private readonly int _me;

    public PersonStepTests()
    {
        _me = _town.Person(20, 20).Id;
        _click = new(_town.World) { IsAdding = true, Waiting = () => _waiting };
    }

    private World World => _town.World;

    private IReadOnlyList<StepRow> Rows(int? person = null) =>
        PersonSteps.Of(World, English, _waiting, person ?? _me, PersonNow.Of(World, English, person ?? _me));

    private Response Shift(Entity target) => SmartClick.AsSteps(_click.At([_me], target.Id, World.Get<Position>(target))!);

    private void Walk(int c, int r) => _waiting.AddRange(SmartClick.AsSteps(_click.At([_me], 0, SmallTown.At(c, r))!).Orders);

    // The time goes on after a pause.
    private void Send()
    {
        _waiting.ForEach(_town.Order);
        _waiting.Clear();
        _town.Run(2);
    }

    [Fact]
    public void Go_here_go_there_cut_this_tree_and_work_give_four_rows_in_order()
    {
        var (tree, store) = (_town.Tree(30, 30), _town.Building(BuildingType.Store, 40, 40));
        Walk(26, 20);
        Walk(26, 28);
        _waiting.AddRange(Shift(tree).Orders);
        _waiting.Add(new AddStep(new AssignJob(_me, store.Id)));

        // In a pause, the list shows the clicks already, after what the person does now.
        Assert.Equal([0, 1, 2, 3, 4], Rows().Select(row => row.Number));
        Assert.All(Rows(), row => Assert.Null(row.Step));
        Send();
        var rows = Rows();
        Assert.Equal(["Goes where you said", "Goes to this place", "Cuts a tree", "Works in the store"], rows.Select(row => row.Words));
        Assert.Equal([1, 2, 3, 4], rows.Select(row => row.Number));
        Assert.Equal([false, false, false, true], rows.Select(row => row.HasPin));
        Assert.All(rows, row => Assert.True(row.Step > 0));
        Assert.Equal(SmallTown.At(26, 20), rows[0].At);
        Assert.Equal(World.Get<Position>(tree), rows[2].At);
    }

    [Fact]
    public void After_a_tree_a_click_on_a_store_means_the_logs_of_this_tree()
    {
        var (tree, store) = (_town.Tree(30, 30), _town.Building(BuildingType.Store, 12, 20));
        Assert.IsType<AssignJob>(Assert.IsType<AddStep>(Assert.Single(Shift(store).Orders)).Order);
        _waiting.AddRange(Shift(tree).Orders);
        var bring = Assert.IsType<Send>(Assert.IsType<AddStep>(Assert.Single(Shift(store).Orders)).Order);
        Assert.Equal((ErrandKind.Haul, store.Id, tree.Id, Good.Wood), (bring.Errand.Kind, bring.Errand.To, bring.Errand.From, bring.Errand.Good));
        Assert.Equal("Then: bring its logs here", _click.Words(English).Of(_click.At([_me], store.Id, World.Get<Position>(store))!, store.Id, 1).Title);
        _waiting.Add(new AddStep(bring));
        Assert.Equal("Brings its logs to the store", Rows()[^1].Words);
        _click.IsAdding = false;
        Assert.Equal("order.work", _click.At([_me], store.Id, World.Get<Position>(store))!.Text);
    }

    [Fact]
    public void The_list_of_a_store_offers_a_tool_for_the_hand()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.StoneAxe, 2), (Good.Wood, 4));
        var menu = new DeedMenu(English, _click);
        menu.Open([_me], store.Id, World.Get<Position>(store));
        foreach (var key in (string[])["take", "StoneAxe", "1"])
        {
            Assert.Null(menu.Choose(menu.Rows.ToList().FindIndex(row => row.Key == key)));
        }
        Assert.Equal((SmartClick.HoldKey, "Keep it in the hand"), (menu.Rows[0].Key, menu.Rows[0].Title));
        var orders = menu.Choose(0)!.Response!;
        Assert.Equal(new Perform(_me, Act.Take(store, Good.StoneAxe, 1)), Assert.IsType<AddStep>(orders.Orders[^1]).Order);

        // With no Shift, a walk comes first, and it ends the older orders.
        Assert.Equal(2, orders.Orders.Count);
        Assert.Equal(orders.Orders[^1], Assert.Single(SmartClick.AsSteps(orders).Orders));
        _waiting.AddRange(orders.Orders);
        Send();
        Assert.Equal("Takes 1 stone axe", Rows()[^1].Words);
    }

    [Fact]
    public void A_person_who_decides_alone_has_one_row_with_no_number_and_no_cross()
    {
        _town.Run(3);
        var row = Assert.Single(Rows());
        Assert.Equal((0, null), (row.Number, row.Step));
        Assert.Equal(PersonNow.Of(World, English, _me).Brief, row.Words);
    }

    [Fact]
    public void One_order_alone_has_a_cross_and_a_stranger_has_none()
    {
        var tree = _town.Tree(40, 20);
        _town.Order(new Send(_me, FirstLoad.Cut(tree.Id)));
        _town.Run(2);
        Assert.Equal((1, 0), (Rows()[0].Number, Rows()[0].Step));
        var stranger = _town.Person(22, 20);
        World.Set(stranger, new Owner(1));
        Assert.Equal((0, null), (Assert.Single(Rows(stranger.Id)).Number, Rows(stranger.Id)[0].Step));

        // The cross counts at once, also in a pause.
        _waiting.Add(new DropStep(_me, 0));
        Assert.Equal(0, Rows()[0].Number);
    }

    [Fact]
    public void A_click_with_Shift_says_then_only_after_another_order()
    {
        var tree = _town.Tree(30, 30);
        string Title() => _click.Words(English).Of(_click.At([_me], tree.Id, World.Get<Position>(tree))!, tree.Id, 1).Title;
        Assert.DoesNotContain("Then", Title(), StringComparison.Ordinal);
        Walk(26, 20);
        Assert.StartsWith("Then: ", Title(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_pause_shows_no_step_that_the_rules_refuse()
    {
        for (var i = 0; i < 9; i++)
        {
            Walk(20 + i, 30);
        }
        Assert.Equal(8, Rows().Count(row => row.Number > 0));
    }

    [Fact]
    public void The_reason_names_the_step_while_its_thing_is_there()
    {
        var tree = _town.Tree(30, 30);
        var (cut, name) = (new Send(_me, FirstLoad.Cut(tree.Id)), PersonWords.Name(World, English, _me));
        string Told() => PersonSteps.LeftOut(World, English, _me, cut, Refusal.NoWayThere);
        Assert.Equal($"{name} leaves one order out (cuts a tree): there is no way to that place", Told());
        World.Destroy(tree);
        Assert.Equal($"{name} leaves one order out: there is no way to that place", Told());
    }

    [Fact]
    public void A_click_with_no_Shift_ends_the_list()
    {
        Walk(26, 20);
        Walk(26, 28);
        Send();
        Assert.Equal(2, Rows().Count);
        _waiting.Add(new Perform(_me, Act.WalkTo(SmallTown.At(10, 10))));
        Assert.Equal(SmallTown.At(10, 10), Rows()[^1].At);
        Assert.Equal(2, Rows().Count);
    }
}
