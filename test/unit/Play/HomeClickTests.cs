using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

public sealed class HomeClickTests
{
    private readonly Texts _texts = Texts.Load("en");
    private readonly SmallTown _town = new(200, (c, _) => c is >= 150 and < 154 ? Ground.Sea : Ground.Grass);
    private readonly Entity _store;
    private readonly Entity _home;

    public HomeClickTests()
    {
        _store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 60));
        _home = _town.Building(BuildingType.Hut, 22, 38, 2);
    }

    private Foretold Ask(Entity person, Entity home)
    {
        var click = new SmartClick(_town.World);
        return click.Words(_texts).Of(click.At([person.Id], home.Id, _town.World.Get<Position>(home))!, home.Id, 1);
    }

    [Fact]
    public void A_click_on_a_home_moves_the_whole_family_and_says_it_first()
    {
        var couple = _town.Couple(28, 35);
        var deed = Ask(couple.Man, _home);
        Assert.Equal(("Live here from now on", $"The family of {PersonWords.Name(_town.World, _texts, couple.Man.Id)} moves in and stays, 2 people", true), (deed.Title, deed.Result, deed.HasPin));
        Assert.Equal([_home.Id], deed.Touched);
        _town.Order(Assert.IsType<MoveHome>(Assert.Single(deed.Orders)));
        _town.Run(1);
        Assert.Equal((_home.Id, _home.Id), (_town.HomeOf(couple.Woman), _town.HomeOf(couple.Man)));

        // On the own home, it is only a walk again.
        Assert.IsNotType<MoveHome>(Ask(couple.Man, _home).Orders[0]);
    }

    [Fact]
    public void A_far_home_says_what_is_far_from_it()
    {
        var far = _town.Building(BuildingType.Hut, 186, 186, 2);
        var person = _town.Settler(40, 40);
        Assert.DoesNotContain(Ask(person, far).Orders, order => order is MoveHome);
        var town = new SmallTown(200);
        var store = town.Building(BuildingType.Store, 30, 30);
        var quarry = town.Building(BuildingType.Quarry, 40, 30);
        far = town.Building(BuildingType.Hut, 186, 186, 2);
        person = town.Settler(32, 36);
        town.World.Set(person, new Resident(town.Building(BuildingType.Hut, 28, 40, 2).Id));
        town.World.Set(person, new Sim.Work.Job(quarry.Id, true));
        town.Run(200);
        var click = new SmartClick(town.World);
        var deed = click.Words(_texts).Of(click.At([person.Id], far.Id, town.World.Get<Position>(far))!, far.Id, 1);
        Assert.Equal($"{PersonWords.Name(town.World, _texts, person.Id)} moves in and stays. Their work stays far away, because you chose it. No store is near, so the food is a long walk away", deed.Result);
        Assert.True(town.World.Has<Building>(store));
    }

    [Fact]
    public void A_full_home_says_why_in_the_list_of_the_long_click()
    {
        for (var i = 0; i < 6; i++)
        {
            _town.World.Set(_town.Settler(24 + i, 44), new Resident(_home.Id));
        }
        var person = _town.Settler(28, 35);
        var menu = new DeedMenu(_texts, new(_town.World));
        menu.Open([person.Id], _home.Id, _town.World.Get<Position>(_home));
        Assert.Contains(menu.Rows, row => $"{row.Title}{row.Result}".Contains("This home has no beds for the whole family", StringComparison.Ordinal));

        // The pointer says it before the click, and the list still has the walk.
        var click = new SmartClick(_town.World);
        Assert.Equal((Answer.No, "order.home-full"), click.At([person.Id], _home.Id, _town.World.Get<Position>(_home)) is { } no ? (no.Answer, no.Text) : default);
        Assert.Contains(menu.Rows, row => row.Key == SmartClick.WaitKey);
    }

    [Fact]
    public void People_of_two_families_only_walk_to_a_home()
    {
        var (couple, other) = (_town.Couple(28, 35), _town.Settler(30, 36));
        var click = new SmartClick(_town.World);
        Response At(params int[] people) => click.At(people, _home.Id, _town.World.Get<Position>(_home))!;
        Assert.IsType<MoveHome>(Assert.Single(At(couple.Man.Id, couple.Woman.Id).Orders));
        Assert.Equal(("order.go", 2), (At(couple.Man.Id, other.Id).Text, At(couple.Man.Id, other.Id).Orders.Count));
    }

    [Fact]
    public void A_chosen_home_has_a_pin_and_a_release()
    {
        var couple = _town.Couple(28, 35);
        _town.Order(new MoveHome(couple.Man.Id, _home.Id));
        _town.Run(1);
        Assert.True(FamilyWords.IsHomeChosen(_town.World, [], couple.Woman.Id));
        var release = new MoveHome(couple.Woman.Id, 0);
        Assert.False(FamilyWords.IsHomeChosen(_town.World, [release], couple.Woman.Id));
        _town.Order(release);
        _town.Run(1);
        Assert.False(FamilyWords.IsHomeChosen(_town.World, [], couple.Man.Id));
        Assert.Equal(_home.Id, _town.HomeOf(couple.Man));
    }

    [Fact]
    public void The_warning_of_a_store_says_what_the_player_can_do()
    {
        string Text() => CityWords.AllNotices(_town.World, _texts).Single(notice => notice.Key == "notice.StoreRunsOut").Text;
        Warn();
        Assert.EndsWith("needs a farm, a camp or a hunt near it", Text());
        var other = _town.Building(BuildingType.Store, 60, 30, 0, (Good.Bread, 90));
        GiveMoreToTheOther();
        Assert.EndsWith("Send somebody to this store", Text());
        _town.Carrier(_store, 32, 32);
        Assert.EndsWith("build a farm near it", Text());
        _town.WaitUntil(Clock.NightStart - 100);
        Warn();
        GiveMoreToTheOther();
        Assert.EndsWith("leave for it in the morning", Text());
        _town.World.Set(_store, new Sim.Work.StoreCall(1, true, Sim.Work.StoreState.NoWay, 0));
        Assert.EndsWith("Build a road or a bridge", Text());

        void Warn() => _town.World.Set(_town.World.Create(), new Terra.Sim.Notices.Notice(NoticeKind.StoreRunsOut, Severity.Warning, _town.World.Get<Building>(_store).Middle, _store.Id, 4, 0, 0));
        void GiveMoreToTheOther()
        {
            _town.World.Set(other, new Stock(Amounts.Of((Good.Bread, 90))));
            _town.World.Set(_store, new Sim.Work.StoreNeed(Amounts.Empty, 4, 1, true, true));
            _town.World.Set(other, new Sim.Work.StoreNeed(Amounts.Of((Good.Bread, 40)), 4, 1, false, false));
        }
    }

    [Fact]
    public void A_store_says_who_lives_near_it_and_how_long_their_food_lasts()
    {
        var town = new SmallTown(200);
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 40));
        var hut = town.Building(BuildingType.Hut, 30, 40, 2);
        var couple = town.Couple(30, 37);
        town.Order(new MoveHome(couple.Man.Id, hut.Id));
        town.Run(210);
        Assert.Null(StoreWords.Near(town.World, _texts, store));
        town.Building(BuildingType.Store, 160, 160);
        town.Run(200);
        Assert.StartsWith("This store is the nearest one for 2 people. The food near it lasts them for", StoreWords.Near(town.World, _texts, store), StringComparison.Ordinal);
    }
}
