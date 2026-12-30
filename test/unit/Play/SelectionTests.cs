using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class SelectionTests
{
    private readonly SmallTown _town = new();
    private readonly Selection _selection = new();

    [Fact]
    public void A_click_replaces_and_shift_adds_or_takes_away()
    {
        _selection.Click(1, false);
        _selection.Click(2, true);
        Assert.Equal([1, 2], _selection.Items);
        _selection.Click(1, true);
        Assert.Equal([2], _selection.Items);
        _selection.Click(0, true);
        Assert.Equal([2], _selection.Items);
        _selection.Click(0, false);
        Assert.Empty(_selection.Items);
    }

    [Fact]
    public void A_box_prefers_people_then_buildings_and_leaves_trees_out()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20).Id;
        var tree = _town.Tree(30, 30).Id;
        var person = _town.Person(25, 25).Id;
        _selection.Box(_town.World, [hut, _town.Person(26, 25, 7).Id, tree, person], false);
        Assert.Equal([person], _selection.Items);
        _selection.Box(_town.World, [hut, tree], false);
        Assert.Equal([hut], _selection.Items);
        _selection.Box(_town.World, [person], true);
        Assert.Equal([hut, person], _selection.Items);
        _selection.Box(_town.World, [person], true);
        Assert.Equal([hut], _selection.Items);
        _selection.Box(_town.World, [tree], false);
        Assert.Empty(_selection.Items);
    }

    [Fact]
    public void A_double_click_takes_each_visible_thing_of_the_same_type()
    {
        var (first, second) = (_town.Building(BuildingType.Hut, 10, 10).Id, _town.Building(BuildingType.Hut, 20, 10).Id);
        var hidden = _town.Building(BuildingType.Hut, 40, 40).Id;
        var site = _town.Site(BuildingType.Hut, 30, 10).Id;
        var mill = _town.Building(BuildingType.Mill, 10, 20).Id;
        _selection.SameKind(_town.World, first, [first, second, site, mill], false);
        Assert.Equal([first, second], _selection.Items);
        Assert.False(_selection.Has(hidden));
    }

    [Fact]
    public void A_group_comes_back_without_the_ones_that_are_gone()
    {
        var (a, b) = (_town.Person(20, 20), _town.Person(21, 20));
        _selection.Set([a.Id, b.Id]);
        _selection.SaveGroup(_town.World, 3);
        _selection.Click(0, false);
        _town.World.Destroy(a);
        Assert.True(_selection.LoadGroup(_town.World, 3));
        Assert.Equal([b.Id], _selection.Items);
        Assert.False(_selection.LoadGroup(_town.World, 4));
        Assert.Equal([b.Id], _selection.Items);
    }

    [Fact]
    public void Tab_goes_through_the_types_and_back_to_all()
    {
        var (hut, person) = (_town.Building(BuildingType.Hut, 20, 20).Id, _town.Person(25, 25).Id);
        _selection.Set([hut, person]);
        _selection.NextType(_town.World);
        Assert.Equal([hut], _selection.Active(_town.World));
        _selection.NextType(_town.World);
        Assert.Equal([person], _selection.Active(_town.World));
        _selection.NextType(_town.World);
        Assert.Equal([hut, person], _selection.Active(_town.World));
        _selection.NextType(_town.World, true);
        Assert.Equal([person], _selection.Active(_town.World));
        _town.World.Destroy(new(person));
        _selection.DropGone(_town.World);
        Assert.Equal([hut], _selection.Active(_town.World));
        Assert.Null(_selection.Focus);
    }

    [Fact]
    public void A_mixed_selection_shows_only_the_shared_commands()
    {
        var world = _town.World;
        var person = _town.Person(25, 25).Id;
        var (hut, camp) = (_town.Building(BuildingType.Hut, 20, 20).Id, _town.Building(BuildingType.WoodCamp, 30, 20).Id);
        Assert.Equal([Command.GiveWork, Command.TakeControl, Command.Attack, Command.Hold, Command.Remember, Command.Center], Commands.Shared(world, [person]));
        Assert.Equal([Command.BuildAnother, Command.Replace, Command.Demolish, Command.Center], Commands.Shared(world, [hut]));
        Assert.Equal([Command.Center], Commands.Shared(world, [person, hut]));
        Assert.Equal([Command.Replace, Command.Demolish, Command.Center], Commands.Shared(world, [hut, camp]));
        Assert.Empty(Commands.Shared(world, []));
        world.Set(new(person), new Job(camp, true));
        world.Set(new(person), new Terra.Sim.Citizens.Hands(Good.Wood, 1, Good.None));
        Assert.Equal([Command.GiveWork, Command.TakeControl, Command.Attack, Command.Hold, Command.Fix, Command.PutDown, Command.Remember, Command.Center], Commands.Shared(world, [person]));
        Assert.Equal([Command.ShowWorkers, Command.FixWorkers, Command.ChangeImportance, Command.BuildAnother, Command.Replace, Command.Demolish, Command.Center], Commands.Shared(world, [camp]));
        Assert.Equal([Command.First, Command.BuildAnother, Command.CancelSite, Command.Center], Commands.Shared(world, [_town.Site(BuildingType.Hut, 40, 40).Id]));
        world.Set(new(hut), new Demolition(0, null));
        Assert.Equal([Command.KeepBuilding, Command.Center], Commands.Shared(world, [hut]));
        Assert.Equal([Command.BuildAnother, Command.Demolish, Command.Center], Commands.Shared(world, [_town.Building(BuildingType.Road, 5, 5).Id]));
    }

    // The street changes one home after the other, and each family stays until then.
    [Fact]
    public void A_home_that_waits_for_its_new_house_says_why_and_the_player_can_keep_it()
    {
        var world = _town.World;
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        _town.Settler(20, 30);
        _town.Know(BuildingType.BrickHouse);
        _town.Until(() => world.Has<Terra.Sim.Homes.Household>(hut), 200);
        _town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        _town.Run(1);
        var texts = Texts.Load("en");
        Assert.Equal("Next here: Brick house. Needs bricks: build a kiln", BuildingWords.State(world, texts, hut.Id));

        // The hunger takes the short line of the panel, and the reason of the wait keeps its own.
        Assert.Equal("No food", Terra.Play.Panels.BuildingNow.Of(world, texts, hut.Id).Words);
        Assert.Equal("Next here: Brick house. Needs bricks: build a kiln", BuildingWords.Change(world, texts, hut));
        world.Set(hut, new Stock(Amounts.Of((Good.Bread, 8), (Good.Wood, 2))));
        var now = Terra.Play.Panels.BuildingNow.Of(world, texts, hut.Id);
        Assert.Equal(("Needs a brick kiln", Terra.Play.Words.Level.Low), (now.Words, now.Level));
        _town.Building(BuildingType.Store, 40, 20, 0, (Good.Bricks, 14), (Good.Stone, 4), (Good.Wood, 8));
        _town.Run(100);
        Assert.Equal("Next here: Brick house. It waits for 2 loads of bricks, and its people stay until then", BuildingWords.State(world, texts, hut.Id));
        Assert.Equal("Needs a brick kiln", Terra.Play.Panels.BuildingNow.Of(world, texts, hut.Id).Words);

        // Both are there, so nobody has to keep a home first to take it down.
        Command[] both = [Command.KeepHome, Command.Demolish];
        Assert.Equal([Command.BuildAnother, .. both, Command.Center], Commands.Shared(world, [hut.Id]));
        Assert.NotEqual(Commands.Key(both[0]), Commands.Key(both[1]));
        _town.Order(Assert.Single(CommandOrders.Of(world, Command.KeepHome, [hut.Id])));
        _town.Run(1);
        Assert.Contains(Command.Replace, Commands.Shared(world, [hut.Id]));
    }

    // Each season says something else, and each time it is true.
    [Fact]
    public void A_home_that_waits_for_beds_names_the_spring_only_in_the_cold_months()
    {
        var world = _town.World;
        Entity[] huts = [_town.Building(BuildingType.Hut, 16, 20), _town.Building(BuildingType.Hut, 36, 20)];
        _town.Building(BuildingType.Store, 20, 40, 0, (Good.Bricks, 40), (Good.Stone, 20), (Good.Wood, 60));
        for (var i = 0; i < 4; i++)
        {
            _town.Couple(16 + i, 32);
        }
        _town.Know(BuildingType.BrickHouse);
        _town.Until(() => world.All<Terra.Sim.Homes.Resident>().Count == 8, 400);
        foreach (var hut in huts)
        {
            _town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        }
        _town.Run(1);
        var waits = Assert.Single(huts, world.Has<Terra.Sim.Homes.HomeChange>);
        world.Set(waits, new Stock(Amounts.Of((Good.Bread, 8), (Good.Wood, 2))));
        Assert.Equal("Waits for its turn", Terra.Play.Panels.BuildingNow.Of(world, Texts.Load("en"), waits.Id).Words);
        Assert.DoesNotContain("spring", BuildingWords.State(world, Texts.Load("en"), waits.Id), StringComparison.Ordinal);
        Assert.DoesNotContain("primavera", BuildingWords.State(world, Texts.Load("es"), waits.Id), StringComparison.Ordinal);
    }

    [Fact]
    public void Two_commands_that_show_together_never_have_the_same_key()
    {
        var person = _town.Person(25, 25).Id;
        _town.World.Set(new(person), new Job(1, true));
        foreach (var id in (int[])[person, _town.Building(BuildingType.WoodCamp, 30, 20).Id, _town.Site(BuildingType.Hut, 40, 40).Id])
        {
            var keys = Commands.Shared(_town.World, [id]).Select(Commands.Key).ToArray();
            Assert.Equal(keys.Distinct(), keys);
            Assert.DoesNotContain(keys, key => "WASDQE".Contains(key, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void A_click_on_a_plant_means_the_farm()
    {
        var farm = _town.Farm(20, 20, 20);
        Assert.Equal(farm.Id, Kind.Owner(_town.World, _town.World.Get<Field>(farm).Plot(3).Id));
        Assert.Equal(farm.Id, Kind.Owner(_town.World, farm.Id));
    }
}
