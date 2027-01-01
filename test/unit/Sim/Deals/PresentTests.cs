using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Work;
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
        _town.Until(() => _town.World.All<Journey>().Count > 0, Day);
        Assert.Equal(DealState.Agreed, Assert.Single(_town.World.All<Deal>()).Component.State);
        Assert.All(_town.World.All<Journey>(), item => Assert.Equal((Purpose.BringGift, 0), (item.Component.Purpose, Ownership.Of(_town.World, item.Entity))));
        _town.Until(() => _town.Feels.Points(RelationCause.Gift) > 0, Day);
        var first = _town.Feels.Points(RelationCause.Gift);
        Assert.True(_town.World.All<Promise>().Single().Component.Left < 5);
        _town.Until(() => _town.World.All<Deal>().Count == 0, 6 * Day);
        Assert.Equal(70 - (5 * Market.Most(Good.Wood)), _town.Total(Good.Wood, 0));
        Assert.True(_town.Feels.Points(RelationCause.Gift) > first);
        Assert.Equal(0, _town.Feels.Points(RelationCause.KeptDeal));
        Assert.False(_town.IsNews(NoticeKind.DealAgreed));
    }

    [Fact]
    public void One_present_takes_three_people_and_leaves_in_the_morning()
    {
        _town.AddFamilies(true);
        // Else the families need the bread.
        _town.World.Set(_town.Ours, new Stock(Amounts.Of((Good.Wood, 70), (Good.Bread, 200), (Good.Stone, 40))));
        DealParts many = new([DealPart.Goods(Good.Wood, 3), DealPart.Goods(Good.Bread, 3), DealPart.Goods(Good.Stone, 3)]);
        while (Clock.TimeOfDay(_town.World.Now) <= Clock.NightStart)
        {
            _town.Run(50);
        }
        Assert.Equal(Refusal.None, DealTalks.Propose(_town.World, 0, _town.City, many, DealParts.None));
        _town.Until(() => _town.World.All<Journey>().Count > 0, 2 * Day);
        Assert.True(DealRules.Leaves(_town.World, 0, _town.City, Purpose.BringGift) == Departure.Now);
        var most = 0;
        _town.Until(() =>
        {
            most = Math.Max(most, _town.World.All<Journey>().Count(item => item.Component.Purpose == Purpose.BringGift));
            return _town.World.All<Deal>().Count == 0;
        }, 9 * Day);
        Assert.Equal(3, most);
    }

    // One person carries it for days, and the last good waits for its turn.
    [Fact]
    public void A_large_present_of_several_goods_comes_whole()
    {
        var town = new DealTown([(Good.Wood, 70), (Good.Bread, 200), (Good.Stone, 70)], [(Good.Bread, 90)]);
        town.Fix(1);
        Assert.Equal(Refusal.None, DealTalks.Propose(town.World, 0, town.City, new([DealPart.Goods(Good.Wood, 6), DealPart.Goods(Good.Stone, 6), DealPart.Goods(Good.Bread, 6)]), DealParts.None));
        town.Until(() => (town.World.All<Deal>().Count == 0 && town.World.Now > 1) || town.IsNews(NoticeKind.PartLapsed), 60 * Day);
        Assert.False(town.IsNews(NoticeKind.PartLapsed));
    }

    // A weak person carries two of three sacks. The number on the screen says so, and somebody brings the rest.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Weak_people_bring_all_of_it_in_more_walks(bool isPresent)
    {
        var town = new DealTown([(Good.Grain, 60), (Good.Bread, 90)], [(Good.Bread, 90)]);
        foreach (var (person, citizen) in town.World.All<Citizen>())
        {
            town.World.Set(person, citizen with { Strength = 44 });
        }
        var (whole, had) = (DealPart.Goods(Good.Grain, 2).Whole.Amount, town.Town.Stored(town.Theirs, Good.Grain));
        town.Agree(0, [DealPart.Goods(Good.Grain, 2)], isPresent ? [] : [DealPart.Goods(Good.Bread, 1)]);
        town.Until(() => town.World.All<Deal>().Count == 0, 6 * Day);
        Assert.False(town.IsNews(NoticeKind.PartLapsed));
        town.Run(Day / 2);
        Assert.True(town.Total(Good.Grain, town.City) >= had + whole - 1, $"{town.Total(Good.Grain, town.City)}");
    }

    // The goods burned, or hungry people ate them. Who comes for them waits a while and goes home.
    [Fact]
    public void A_fetcher_with_empty_hands_brings_no_load()
    {
        var town = new DealTown([(Good.Stone, 2), (Good.Bread, 90)]);
        town.Agree(0, [DealPart.Goods(Good.Stone, 1)], DealPart.Peace);
        town.World.Set(town.Ours, new Stock(Amounts.Of((Good.Bread, 60))));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Fetch, Stage: Stage.Collect }), 2 * Day);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Fetch, Stage: Stage.Return }), Day);
        Assert.Equal(1, town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods).Component.Left);
    }

    [Fact]
    public void Nobody_owes_a_present()
    {
        _town.Town.Order(DealTown.Present(_town.City, Good.Stone, 6));
        _town.Until(() => _town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Go), 2 * Day);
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
