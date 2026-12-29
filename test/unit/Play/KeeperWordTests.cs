using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class KeeperWordTests
{
    private readonly Texts _texts = Texts.Load("en");
    private readonly SmallTown _town = new();
    private readonly Entity _home;
    private readonly Entity _store;
    private readonly (Entity Woman, Entity Man) _couple;

    public KeeperWordTests()
    {
        _store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 60), (Good.Berries, 20));
        _town.Building(BuildingType.Well, 36, 31);
        _home = _town.Building(BuildingType.Hut, 22, 38, 2);
        _couple = _town.Couple(28, 35);
        _town.Run(1);
    }

    [Fact]
    public void The_player_reads_each_step_of_the_walk()
    {
        var keeper = new Entity(KeeperWords.Of(_town.World, _home.Id));
        Assert.Equal("Keeps the home", PersonWords.Job(_town.World, _texts, keeper.Id));
        _town.Until(() => _town.World.TryGet<Errand>(keeper, out var errand) && errand.Kind == ErrandKind.Fetch, 200);
        _town.Run(2);
        var now = PersonNow.Of(_town.World, _texts, keeper.Id);
        Assert.Equal(("Goes to fetch bread, berries and fruit", _store.Id, "brings it home"), (now.Doing, now.Goal, now.Then));
        Assert.StartsWith("The pantry", now.Why, StringComparison.Ordinal);
        _town.Until(() => _town.World.TryGet<Errand>(keeper, out var errand) && errand is { Kind: ErrandKind.Fetch, From: 0 }, 1_000);
        Assert.Matches("^Brings 8 loaves, 2 .* home$", PersonNow.Of(_town.World, _texts, keeper.Id).Doing);
        Assert.Equal("Brings a basket home", PersonNow.Of(_town.World, _texts, keeper.Id).Brief);
        Assert.StartsWith("8 loaves, 2 ", PersonWords.Hands(_town.World, _texts, keeper.Id), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ErrandKind.Chop, Good.Wood, OwnReason.StoreIsFar, "Cuts a tree for the home", "It is for the winter fire at home, and quicker than a walk to the store", "brings the first logs home")]
    [InlineData(ErrandKind.Gather, Good.Berries, OwnReason.EmptyPurse, "Picks berries for the home", "It is for the meals at home, and the family cannot pay for food", "brings the food home")]
    public void The_player_reads_why_a_family_helps_itself(ErrandKind kind, Good good, OwnReason why, string doing, string reason, string then)
    {
        var person = _couple.Woman;
        var source = kind == ErrandKind.Chop ? _town.Tree(50, 50) : _town.Wild(Sim.Wilds.WildType.BerryBush, 50, 50);
        _town.World.Set(person, SmallTown.At(50, 51));
        _town.World.Set(person, new Errand(kind, source.Id, 0, good, 2) { ForHome = _home.Id, Why = why });
        _town.World.Set(person, new Sim.Actions.Doing(Sim.Actions.Act.Work(kind == ErrandKind.Chop ? Sim.Actions.Deed.Chop : Sim.Actions.Deed.Gather, source), _town.World.Now, 0));
        var now = PersonNow.Of(_town.World, _texts, person.Id);
        Assert.Equal((doing, reason, then), (now.Doing, now.Why, now.Then));
    }

    [Fact]
    public void A_long_click_on_the_own_home_chooses_the_keeper()
    {
        var keeper = KeeperWords.Of(_town.World, _home.Id);
        var other = keeper == _couple.Woman.Id ? _couple.Man : _couple.Woman;
        var menu = new DeedMenu(_texts, new(_town.World));
        menu.Open([other.Id], _home.Id, _town.World.Get<Position>(_home));
        var row = menu.Rows.ToList().FindIndex(row => row.Key == SmartClick.KeepKey);
        Assert.Equal("Keep this home, pinned", menu.Rows[row].Title);
        var order = Assert.IsType<ChooseKeeper>(Assert.Single(menu.Choose(row)!.Response!.Orders));
        _town.Order(order);
        _town.Run(2);
        Assert.Equal((other.Id, true), (KeeperWords.Of(_town.World, _home.Id), KeeperWords.IsChosen(_town.World, _home.Id)));
        menu.Open([other.Id], _home.Id, _town.World.Get<Position>(_home));
        Assert.DoesNotContain(menu.Rows, row => row.Key == SmartClick.KeepKey);

        // The right click on the face gives the choice back to the family.
        _town.Order(new ChooseKeeper(_home.Id, 0));
        _town.Run(1);
        Assert.Empty(_town.World.All<RefusedOrder>());
        Assert.False(KeeperWords.IsChosen(_town.World, _home.Id));
    }
}
