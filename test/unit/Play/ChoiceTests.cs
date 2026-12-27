using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ChoiceTests
{
    private readonly SmallTown _town = new();
    private readonly SmartClick _click;

    public ChoiceTests() => _click = new(_town.World);

    private int[] People(int count) => [.. Enumerable.Range(0, count).Select(i => _town.Person(20 + i, 20).Id)];

    private IReadOnlyList<Choice> All(int[] people, Entity target) => _click.All(people, target.Id, _town.World.Get<Position>(target));

    private Entity Home(int person, int c, int r)
    {
        var hut = _town.Building(BuildingType.Hut, c, r);
        _town.World.Set(hut, new Household(3, true, 0, false, false));
        _town.World.Set(new(person), new Resident(hut.Id));
        return hut;
    }

    [Fact]
    public void A_store_offers_to_put_the_load_in_to_take_something_and_to_wait()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        var me = People(1);
        Assert.Equal(["first", "always", "put", "take", "wait"], All(me, store).Select(choice => choice.Key));
        Assert.Equal("refusal.HandsEmpty", All(me, store)[2].Response!.Text);
        _town.World.Set(new(me[0]), new Hands(Good.Wood, 2, Good.None));
        var full = All(me, store);
        Assert.Equal(["first", "take", "wait"], full.Select(choice => choice.Key));
        Assert.Equal((Answer.Carry, Answer.Go), (full[0].Response!.Answer, full[2].Response!.Answer));
    }

    [Fact]
    public void Bare_ground_has_one_action_and_each_place_begins_with_the_quick_click()
    {
        var me = People(2);
        Assert.Single(_click.All(me, 0, SmallTown.At(30, 30)));
        Assert.Empty(_click.All([], 0, SmallTown.At(30, 30)));
        foreach (var thing in (Entity[])[_town.Tree(30, 10), _town.Building(BuildingType.Mill, 30, 30), Piles.Drop(_town.World, SmallTown.At(40, 40), Good.Stone, 3)])
        {
            var (first, quick) = (All(me, thing)[0].Response!, _click.At(me, thing.Id, _town.World.Get<Position>(thing))!);
            Assert.Equal(quick.Text, first.Text);
            Assert.Equal(quick.Orders, first.Orders);
            Assert.InRange(All(me, thing).Count, 1, SmartClick.MostChoices);
        }
    }

    [Fact]
    public void A_person_brings_two_loaves_home_only_by_order()
    {
        var store = _town.Building(BuildingType.Store, 30, 24, 0, (Good.Bread, 9));
        var me = People(1);
        var home = Home(me[0], 12, 20);
        Assert.Contains(2, _click.Amounts(me, store.Id, Good.Bread));
        var response = _click.Bring(me, new(store.Id, Good.Bread, 2), _click.Home(me)!.Value.Id);
        Assert.Equal("Bring 2 loaves home", _click.Words(Texts.Load("en")).Of(response, store.Id).Title);
        _town.Order(Assert.Single(response.Orders));
        _town.Until(() => _town.World.Get<Hands>(new(me[0])).Holds(Good.Bread) == 2, 2_000);
        _town.Until(() => _town.World.Get<Hands>(new(me[0])) == Hands.Empty, 2_000);
        Assert.Equal((7, 2), (_town.Stored(store, Good.Bread), _town.Stored(home, Good.Bread)));
    }

    [Fact]
    public void Nobody_empties_the_shelf_of_a_family()
    {
        var me = People(1);
        var home = Home(People(1)[0], 12, 20);
        _town.World.Set(home, new Stock(Amounts.Of((Good.Bread, 3))));
        Assert.Empty(_click.Offers(home.Id));
        Assert.Equal("order.family-shelf", All(me, home).Single(choice => choice.Key == SmartClick.TakeKey).Response!.Text);
    }

    [Fact]
    public void A_group_shares_what_is_there_and_each_wrong_place_says_why()
    {
        var (from, into) = (_town.Building(BuildingType.Store, 30, 30, 0, (Good.Stone, 3)), _town.Building(BuildingType.Store, 10, 10));
        var mill = _town.Building(BuildingType.Mill, 40, 40);
        var people = People(3);
        Response Bring(int to, Good good = Good.Stone) => _click.Bring(people, new(from.Id, good, 2), to);
        Assert.Equal(3, Bring(into.Id).Orders.Cast<Send>().Sum(order => order.Errand.Amount));
        Assert.Equal("order.bring-where", Bring(from.Id).Text);
        Assert.Equal("order.bring-where", Bring(0).Text);
        Assert.Equal("order.no-need", Bring(mill.Id).Text);
        Assert.Equal("refusal.NothingThere", Bring(into.Id, Good.Bread).Text);
        Assert.Equal("refusal.TooYoung", _click.Bring([], new(from.Id, Good.Stone, 2), into.Id).Text);
    }
}
