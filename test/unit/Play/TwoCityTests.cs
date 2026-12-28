using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Goods;
using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The screen of the player counts and commands only the own city.</summary>
public sealed class TwoCityTests
{
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void The_numbers_of_the_top_bar_are_only_ours()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Wood, 60), (Good.Bread, 10)], [(Good.Wood, 200), (Good.Bread, 60)]);
        town.Building(BuildingType.Hut, 80, 60).For(town, city);
        Assert.Equal((60, 10), (CityGoods.Count(town.World)[(int)Good.Wood].Total, CityGoods.Count(town.World)[(int)Good.Bread].Total));
        Assert.Equal((2, 0), (CityState.Of(town.World).People, CityState.Of(town.World).Beds));
        Assert.Equal((2, 2), (CityWords.Free(town.World).Count, CityWords.Idle(town.World).Count));
        Assert.Equal(60, CityGoods.Free(town.World)[Good.Wood]);
    }

    [Fact]
    public void A_market_shows_only_the_goods_of_its_own_city()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 10)], [(Good.Bread, 60), (Good.StoneAxe, 3), (Good.StonePick, 3), (Good.StoneFieldTools, 3)]);
        town.Building(BuildingType.Bakery, 30, 30, 0, (Good.Bread, 5), (Good.Flour, 4));
        var (ours, theirs) = (CityGoods.Of(town.World, Ownership.FirstCity), CityGoods.Of(town.World, city));
        Assert.Equal((15, 4, 0), (ours[Good.Bread], ours[Good.Flour], ours[Good.StoneAxe]));
        Assert.Equal((60, 3), (theirs[Good.Bread], theirs[Good.StoneAxe]));
    }

    [Fact]
    public void The_goals_hints_and_remarks_do_not_see_the_buildings_of_a_neighbor()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60)]);
        var well = Goals.Steps(town.World).ToList().FindIndex(goal => goal.Name == "Mill");
        town.Building(BuildingType.Mill, 80, 40).For(town, city);
        town.Building(BuildingType.WoodCamp, 70, 40).For(town, city);
        Assert.False(Goals.IsDone(town.World, well));
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), notice => notice.Text.Contains("Mill", StringComparison.Ordinal));
        var hints = new Hints();
        hints.CameraMoved();
        hints.Watch(town.World);
        Assert.Equal(1, hints.Current);
    }

    [Fact]
    public void The_days_of_food_and_wood_are_only_ours()
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 60)]);
        var before = CityState.Of(town.World);
        Assert.True(before.FoodDays > 0);
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 5), (Good.Wood, 200))));
        town.Settler(90, 60).For(town, city);
        Assert.Equal(before, CityState.Of(town.World));
        town.World.Set(ours, Stock.Empty);
        Assert.True(CityState.Of(town.World).FoodDays < before.FoodDays);
    }

    [Fact]
    public void A_notice_about_people_goes_to_one_of_ours_and_a_foreign_site_brings_no_help()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        var guest = town.World.Ours<Needs>()[0].Entity;
        guest.For(town, city);
        town.World.Set(guest, Needs.Fresh with { Food = 0, Health = 1 });
        var own = town.World.Ours<Needs>()[0].Entity;
        town.World.Set(own, Needs.Fresh with { Food = 0 });
        town.Site(BuildingType.Hut, 80, 60).For(town, city);
        foreach (var (kind, count) in (ReadOnlySpan<(NoticeKind, int)>)[(NoticeKind.LittleFood, 1), (NoticeKind.NoHome, 1)])
        {
            town.World.Set(town.World.Create(), new Terra.Sim.Notices.Notice(kind, Severity.Danger, SmallTown.At(9, 9), own.Id, count, 0, 0));
        }
        var notices = CityWords.AllNotices(town.World, English).ToDictionary(notice => notice.Key);
        Assert.Equal((own.Id, own.Id), (notices["notice.LittleFood"].Target, notices["notice.NoHome"].Target));
        Assert.Equal(BuildingType.Hut, notices["notice.NoHome"].Build);
    }

    [Fact]
    public void A_foreign_thing_has_a_panel_with_no_orders()
    {
        var (town, city, ours, theirs) = Neighbors.Two([], []);
        var guest = town.Settler(60, 60).For(town, city);
        Assert.Equal([Command.Center], Commands.Shared(town.World, [theirs.Id]));
        Assert.Equal([Command.Center], Commands.Shared(town.World, [guest.Id]));
        Assert.Contains(Command.Demolish, Commands.Shared(town.World, [ours.Id]));
        Assert.NotEqual(Kind.Of(town.World, ours.Id), Kind.Of(town.World, theirs.Id));
    }

    [Fact]
    public void A_box_and_a_double_click_take_only_our_people()
    {
        var (town, city, ours, _) = Neighbors.Two([], []);
        var own = town.Settler(20, 60).Id;
        var guest = town.Settler(21, 60).For(town, city).Id;
        var selection = new Selection();
        selection.Box(town.World, [own, guest, ours.Id], false);
        Assert.Equal([own], selection.Items);
        selection.SameKind(town.World, own, [own, guest], false);
        Assert.Equal([own], selection.Items);
        selection.Box(town.World, [guest], false);
        Assert.Empty(selection.Items);
    }

    [Fact]
    public void A_right_click_never_gives_work_in_another_city_and_never_commands_a_guest()
    {
        var (town, city, _, theirs) = Neighbors.Two([], []);
        var own = town.Settler(60, 60).Id;
        var guest = town.Settler(62, 60).For(town, city).Id;
        var click = new SmartClick(town.World);
        var mill = town.Building(BuildingType.Mill, 70, 40).For(town, city);
        Assert.Equal("refusal.NotOurs", click.At([own], mill.Id, SmallTown.At(70, 40))!.Text);
        Assert.Equal("order.go", click.At([own], theirs.Id, SmallTown.At(88, 57))!.Text);
        Assert.Null(click.At([guest], 0, SmallTown.At(60, 62)));
    }

    [Fact]
    public void The_plans_of_the_mayor_stay_a_secret()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 80, 70, 0), 100, city);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 20, 70, 0), 100);
        Assert.Equal(20, Assert.Single(Waiting.Drafts(town.World)).Building.Column);
    }

    [Fact]
    public void The_pointer_knows_whose_land_a_building_would_take()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        var land = new ForeignLand();
        Assert.Equal(city, land.Host(town.World, Draft.At(town.World, BuildingType.Hut, SmallTown.At(80, 60), 0)));
        Assert.Null(land.Host(town.World, Draft.At(town.World, BuildingType.Hut, SmallTown.At(20, 60), 0)));
        Assert.Null(land.Host(town.World, Draft.Road(town.World, new(78, 60), new(80, 60))));
    }

    [Fact]
    public void A_group_keeps_only_our_people_and_a_look_at_a_neighbor_takes_no_group_away()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        var (mine, guest) = (town.Settler(20, 20), town.Settler(22, 20));
        guest.For(town, city);
        var selection = new Selection();
        selection.Set([mine.Id, guest.Id]);
        Assert.True(selection.SaveGroup(town.World, 1));
        Assert.Equal([mine.Id], selection.Group(1));
        selection.Set([guest.Id]);
        Assert.False(selection.SaveGroup(town.World, 1));
        Assert.Equal([mine.Id], selection.Group(1));
    }
}
