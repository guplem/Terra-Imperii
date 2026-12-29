using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// An offer of goods that asks for nothing. Our people bring it, and nobody has to say yes first.
public sealed class PresentTests
{
    private const int Day = DealTown.Day;

    private readonly DealTown _town = new();

    [Fact]
    public void Our_people_bring_each_load_and_each_one_makes_friends()
    {
        _town.Town.Order(DealTown.Present(_town.City, Good.Wood, 5));
        _town.Run(2);
        Assert.Equal(DealState.Agreed, Assert.Single(_town.World.All<Deal>()).Component.State);
        Assert.All(_town.World.All<Journey>(), item => Assert.Equal((Purpose.BringGift, 0), (item.Component.Purpose, Ownership.Of(_town.World, item.Entity))));
        Assert.Equal(2, _town.World.All<Journey>().Count);
        _town.Until(() => _town.Feels.Points(RelationCause.Gift) > 0, Day);
        var first = _town.Feels.Points(RelationCause.Gift);
        Assert.Equal(4, _town.World.All<Promise>().Single().Component.Left);
        _town.Until(() => _town.World.All<Deal>().Count == 0, 3 * Day);
        Assert.Equal(70 - (5 * Market.Most(Good.Wood)), _town.Town.Stored(_town.Ours, Good.Wood));
        Assert.True(_town.Feels.Points(RelationCause.Gift) > first);
        Assert.Equal(0, _town.Feels.Points(RelationCause.KeptDeal));
        Assert.False(_town.IsNews(NoticeKind.DealAgreed));
    }

    [Fact]
    public void One_present_takes_three_people_and_leaves_in_the_morning()
    {
        _town.AddFamilies(true);
        _town.Rest();
        DealParts many = new([DealPart.Goods(Good.Wood, 3), DealPart.Goods(Good.Bread, 3), DealPart.Goods(Good.Stone, 3)]);
        while (Clock.TimeOfDay(_town.World.Now) <= DiplomacySystem.LastStart)
        {
            _town.Run(50);
        }
        _town.Rest();
        Assert.Equal(Refusal.None, DealTalks.Propose(_town.World, 0, _town.City, many, DealParts.None));
        Assert.Empty(_town.World.All<Journey>());
        _town.Until(() => _town.World.All<Journey>().Count > 0, Day);
        Assert.True(DealRules.IsTimeToGo(_town.World));
        var most = 0;
        _town.Until(() =>
        {
            most = Math.Max(most, _town.World.All<Journey>().Count(item => item.Component.Purpose == Purpose.BringGift && item.Component.Stage != Stage.Return));
            return _town.World.All<Deal>().Count == 0;
        }, 5 * Day);
        Assert.Equal(3, most);
    }

    [Fact]
    public void A_present_can_always_go_and_stops_no_deal()
    {
        _town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Stone, 1));
        _town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Bread, 1));
        DealParts one = new([DealPart.Goods(Good.Stone, 1)]);
        _town.Rest();
        Assert.Equal(Refusal.EnoughDeals, DealTalks.Propose(_town.World, 0, _town.City, one, new([DealPart.Goods(Good.Bread, 1)])));
        Assert.Equal(Refusal.None, DealTalks.Propose(_town.World, 0, _town.City, one, DealParts.None));
        Assert.Equal(2, DealRules.Running(_town.World, 0, _town.City));
    }

    [Fact]
    public void Nobody_owes_a_present()
    {
        _town.Town.Order(DealTown.Present(_town.City, Good.Stone, 6));
        _town.Run(2);
        var deal = Assert.Single(_town.World.All<Deal>()).Entity;
        Assert.False(DealRules.IsBreach(_town.World, deal, 0));
        _town.Town.Order(new EndDeal(deal.Id));
        _town.Run(Day);
        Assert.Empty(_town.World.All<Deal>());
        Assert.False(_town.IsNews(NoticeKind.WeBrokeADeal));

        // Who already carried a load brought it.
        Assert.True(_town.Feels.Points(RelationCause.Gift) > 0);
    }

    [Fact]
    public void Goods_that_are_gone_are_no_broken_word()
    {
        _town.Agree(0, [DealPart.Goods(Good.Stone, 2)]);
        _town.World.Set(_town.Ours, Stock.Empty);
        _town.Until(() => _town.World.All<Deal>().Count == 0, 6 * Day);
        Assert.True(_town.IsNews(NoticeKind.PartLapsed));
        Assert.Empty(Grievances.Of(_town.World, _town.City, 0));
    }

    [Fact]
    public void What_never_came_stays_with_the_deal()
    {
        var deal = _town.Agree(0, [DealPart.Goods(Good.Stone, 3)], DealPart.Peace);
        var (promise, known) = _town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods);
        _town.World.Set(promise, known with { Left = 2 });
        DealRules.Forget(_town.World, promise);
        Assert.Equal(new([DealPart.Goods(Good.Stone, 2)]), _town.World.Get<Deal>(deal).LostBy(0));
        Assert.Empty(_town.World.Get<Deal>(deal).LostBy(_town.City).Items);
    }
}
