using Terra.Play.Asks;
using Terra.Play.Words;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Asks;

// What the panel says about the wishes of the player for one place.
public sealed class AskRowTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();
    private readonly Entity _ground;
    private readonly Entity _store;

    public AskRowTests()
    {
        _ground = _town.Building(BuildingType.TrainingGround, 8, 8, 0, (Good.Spear, 1));
        _store = _town.Building(BuildingType.Store, 24, 8, 0, (Good.Wood, 6));
    }

    private World World => _town.World;

    private AskRow Row(Entity place, params Order[] waiting) => Assert.Single(AskRows.Of(World, English, waiting, place));

    [Fact]
    public void A_line_shows_at_once_what_the_player_ordered_also_in_a_pause()
    {
        var row = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 8));
        Assert.Equal((AskForm.Once, "0/8", "Make 8 spears. Ready: 0"), (row.Form, row.Meter.Text, row.Sentence));

        row = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 8), new AskFor(_ground.Id, Good.Spear, AskForm.Keep, 6));
        Assert.Equal((AskForm.Keep, "1/6"), (row.Form, row.Meter.Text));

        row = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Always, 0));
        Assert.Equal((AskForm.Always, "1/12"), (row.Form, row.Meter.Text));
        Assert.Empty(AskRows.Of(World, English, [new AskFor(_ground.Id, Good.Spear, AskForm.Once, 8), new StopAsking(_ground.Id, Good.Spear, false)], _ground));
    }

    [Fact]
    public void Only_a_material_that_the_city_lacks_is_a_trouble()
    {
        var wood = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 2));
        Assert.Equal((false, "Carriers bring wood"), (wood.Meter.IsShort, wood.Wait));
        var wool = Row(_ground, new AskFor(_ground.Id, Good.Sling, AskForm.Once, 2));
        Assert.Equal((true, "The city has no wool to give"), (wool.Meter.IsShort, wool.Wait));
    }

    [Fact]
    public void The_price_has_the_materials_and_the_time_of_the_people_of_today()
    {
        var row = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 8));
        var price = AskRows.Price(World, English, _ground, row);
        Assert.Equal(("6/8", true), (price[0].Signs[0].Number, price[0].Signs[0].IsMissing));
        var alone = price.Single();
        Assert.EndsWith("with one person", alone.Name, StringComparison.Ordinal);

        World.Set(_town.Person(20, 20), new Job(_ground.Id, true));
        World.Set(_town.Person(21, 20), new Job(_ground.Id, true));
        var two = AskRows.Price(World, English, _ground, row).Single();
        Assert.EndsWith("with 2 people", two.Name, StringComparison.Ordinal);
        Assert.NotEqual(alone.Work, two.Work);
        Assert.Empty(AskRows.Price(World, English, _store, Row(_store, new AskFor(_store.Id, Good.Stone, AskForm.Bring, 5))));
    }

    [Fact]
    public void The_panel_leads_to_a_place_that_makes_what_is_missing()
    {
        var row = Row(_ground, new AskFor(_ground.Id, Good.Sling, AskForm.Once, 2));
        Assert.Null(AskRows.Maker(World, _ground, row));
        var fold = _town.Building(BuildingType.Sheepfold, 40, 40);
        Assert.Equal(fold, AskRows.Maker(World, _ground, row));
        Assert.Null(AskRows.Maker(World, _ground, Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 2))));
    }

    [Fact]
    public void A_new_line_offers_only_what_is_possible_there()
    {
        Assert.Equal([(Good.Spear, false), (Good.Sling, false), (Good.Shield, false), (Good.Wood, true)], AskRows.Choices(World, [], _ground));
        Assert.Equal([(Good.Wood, true)], AskRows.Choices(World, [], _store));
        Assert.DoesNotContain((Good.Spear, false), AskRows.Choices(World, AskRows.Of(World, English, [new AskFor(_ground.Id, Good.Spear, AskForm.Once, 1)], _ground), _ground));
        Assert.Empty(AskRows.Choices(World, [], _town.Building(BuildingType.Hut, 40, 20)));
    }

    [Fact]
    public void Another_number_never_ends_the_line_and_never_leaves_the_room()
    {
        var row = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Once, 2));
        Assert.Equal(1, AskRows.Change(_ground, row, -5).Amount);
        Assert.Equal(11, AskRows.Change(_ground, row, 50).Amount);
        Assert.Equal(new AskFor(_ground.Id, Good.Spear, AskForm.Always, 0), AskRows.Change(_ground, row, AskForm.Always));

        // One spear is here already, so only 11 new ones fit.
        var always = Row(_ground, new AskFor(_ground.Id, Good.Spear, AskForm.Always, 0));
        Assert.Equal(11, AskRows.Change(_ground, always, AskForm.Once).Amount);
        Assert.Equal(new AskFor(_store.Id, Good.Stone, AskForm.Bring, 5), AskRows.Begin(World, _store, Good.Stone, true));
    }
}
