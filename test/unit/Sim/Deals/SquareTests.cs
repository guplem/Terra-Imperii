using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// An order to deal waits in the square, a worker brings the goods together, and then walks there with it.
public sealed class SquareTests
{
    private const int Day = DealTown.Day;
    private static readonly int Wood = Market.Most(Good.Wood);
    private static readonly int Stone = Market.Most(Good.Stone);

    private static ProposeDeal Order(DealTown town, Good gives, int loads, Good gets, int price = 1) =>
        new(town.City, new([DealPart.Goods(gives, loads)]), new([DealPart.Goods(gets, price)]));

    private static Deal[] Deals(DealTown town) => [.. town.World.All<Deal>().Select(item => item.Component)];

    [Fact]
    public void Without_a_square_nobody_takes_an_order()
    {
        var town = new DealTown(squares: false);
        town.Town.Order(Order(town, Good.Wood, 1, Good.Stone));
        town.Run(2);
        Assert.Equal(Refusal.NeedsSquare, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
        Assert.Empty(Deals(town));
    }

    [Fact]
    public void An_order_waits_for_the_goods_and_leaves_when_all_are_there()
    {
        // The city has one load and a half, and the order needs two.
        var town = new DealTown([(Good.Wood, Wood + 1), (Good.Bread, 90)]);
        town.Town.Order(Order(town, Good.Wood, 2, Good.Stone));
        town.Until(() => town.InSquare(Good.Wood) == Wood + 1, Day);
        town.Run(500);
        var bundle = Assert.Single(Squares.Bundles(town.World, 0));
        Assert.Equal((Good.Wood, 2 * Wood, Wood + 1, town.City), (bundle.Good, bundle.Need, bundle.Held, bundle.Neighbor));
        Assert.Equal(DealState.Waiting, Assert.Single(Deals(town)).State);
        Assert.Empty(town.World.All<Journey>());

        town.World.Set(town.Ours, new Stock(Amounts.Of((Good.Wood, 40), (Good.Bread, 90))));
        town.Until(() => Deals(town)[0].State == DealState.Offered, 2 * Day);
        Assert.Equal(2 * Wood, town.InSquare(Good.Wood));
        Assert.Equal(40 - (Wood - 1), town.Town.Stored(town.Ours, Good.Wood));
    }

    [Fact]
    public void The_goods_of_a_deal_count_for_nobody_else()
    {
        var town = new DealTown([(Good.Wood, 2 * Wood), (Good.Bread, Market.Most(Good.Bread))]);
        foreach (var good in (Good[])[Good.Wood, Good.Bread])
        {
            town.World.Set(town.World.Create(), new Deal(0, town.City, new([DealPart.Goods(good, 1)]), new([DealPart.Peace]), DealState.Agreed, 0));
            var deal = town.World.All<Deal>()[^1].Entity;
            Promises.Begin(town.World, deal, 0, town.City, DealPart.Goods(good, 1));
        }
        town.Until(() => town.InSquare(Good.Wood) == Wood && town.InSquare(Good.Bread) == Market.Most(Good.Bread), Day);
        Assert.Equal(Wood, Pantry.Wood(town.World));
        Assert.Equal(0, Pantry.Count(town.World, 0, Good.Bread));
        Assert.False(Storage.Offers(town.World, town.Square, Good.Wood));
        // Another site finds only what is free.
        Assert.Equal(Wood, new FreeGoods(town.World, 0).Has(Good.Wood, town.Ours) ? 0 : Wood);
    }

    [Fact]
    public void An_order_that_the_player_takes_back_frees_the_goods()
    {
        var town = new DealTown();
        town.Town.Order(Order(town, Good.Wood, 1, Good.Stone));
        town.Until(() => Deals(town) is [{ State: DealState.Offered }], Day);
        var messenger = Assert.Single(town.World.All<Journey>()).Entity;
        town.Town.Order(new EndDeal(town.World.All<Deal>()[0].Entity.Id));
        town.Run(DealSystem.Interval + 20);
        Assert.Empty(Deals(town));
        Assert.True(!town.World.TryGet<Journey>(messenger, out var journey) || journey.Stage == Stage.Return);
        town.Until(() => town.InSquare(Good.Wood) == 0, Day);
        town.Run(Day / 4);
        Assert.False(town.IsNews(NoticeKind.WeBrokeADeal));
        Assert.Equal(70, town.Total(Good.Wood, 0) + town.OnTheGround(Good.Wood));
        Assert.Empty(Grievances.Of(town.World, town.City, 0));
    }

    [Fact]
    public void Hungry_people_get_the_food_of_an_offer_back()
    {
        var town = new DealTown([(Good.Bread, 80), (Good.Wood, 60)]);
        town.Town.Order(Order(town, Good.Bread, 1, Good.Stone));
        town.Until(() => Deals(town) is [{ State: DealState.Offered }], 2 * Day);
        town.World.Set(town.Ours, new Stock(Amounts.Of((Good.Wood, 60))));
        town.Starve(0);
        town.World.Tick();
        for (var i = 0; i < DealSystem.Interval + 20; i++)
        {
            town.Starve(0);
            town.World.Tick();
        }
        Assert.Equal((DealState.Refused, Objection.Hungry), (Deals(town)[0].State, Deals(town)[0].Why));
        Assert.True(town.IsNews(NoticeKind.DealLapsed), "No messenger brings this news, so a notice says it.");
        Assert.True(Storage.Offers(town.World, town.Square, Good.Bread) || town.InSquare(Good.Bread) == 0);
        Assert.Empty(Grievances.Of(town.World, town.City, 0));
    }

    [Fact]
    public void No_more_than_ten_orders_wait_and_answered_ones_do_not_count()
    {
        var town = new DealTown([(Good.Bread, 90)]);
        for (var i = 1; i <= Squares.MostOrders + 1; i++)
        {
            town.Town.Order(Order(town, i > 6 ? Good.Stone : Good.Wood, ((i - 1) % 6) + 1, Good.Bread));
        }
        town.Run(2);
        Assert.Equal(Refusal.ListFull, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
        Assert.Equal(Squares.MostOrders, Squares.Open(town.World, 0));
        var first = town.World.All<Deal>()[0];
        town.World.Set(first.Entity, first.Component with { State = DealState.Refused });
        Assert.Equal(Squares.MostOrders - 1, Squares.Open(town.World, 0));
        town.Town.Order(new EndDeal(first.Entity.Id));
        town.Run(2);
        Assert.False(town.World.Has<Deal>(first.Entity));
    }

    [Fact]
    public void Two_messengers_are_faster_than_one()
    {
        var one = Time(1);
        var two = Time(2);
        Assert.True(two < one, $"{two} < {one}");

        static int Time(int workers)
        {
            var town = new DealTown();
            var third = town.Town.City(60, 20, "Cumae");
            town.Town.Building(BuildingType.Store, 58, 14, 0, (Good.Bread, 90), (Good.Stone, 40)).For(town.Town, third);
            town.Town.Settler(60, 22).For(town.Town, third);
            town.Fix(workers);
            for (var i = 0; i < 5; i++)
            {
                // A lesson that nobody can want, so each answer is a no and no goods follow.
                town.World.Set(town.World.Create(), new Deal(0, i % 2 == 0 ? town.City : third, DealParts.None, new([DealPart.Goods(Good.Stone, i + 1)]), DealState.Waiting, 0));
            }
            var ticks = 0;
            town.Until(() =>
            {
                ticks++;
                Assert.True(town.World.All<Journey>().Count(item => item.Component.Purpose == Purpose.Propose && Ownership.Of(town.World, item.Entity) == 0) <= workers);
                return Squares.Open(town.World, 0) == 0;
            }, 8 * Day);
            return ticks;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Who_gets_the_goods_fetches_them_and_no_load_is_lost(bool isOurs)
    {
        // Nobody eats grain while there is bread, and no mill is here. So each sack is always somewhere.
        (Good, int)[] goods = [(Good.Grain, 30), (Good.Bread, 90)];
        var (town, sack) = (new DealTown(goods, goods), Market.Most(Good.Grain));
        town.Agree(town.Side(isOurs), [DealPart.Goods(Good.Grain, 2)], DealPart.Goods(Good.Bread, 1));
        HashSet<(int City, Good Good)> carried = [];
        town.Until(() =>
        {
            foreach (var (person, journey) in town.World.All<Journey>())
            {
                Assert.Equal(Purpose.Fetch, journey.Purpose);
                if (town.World.Get<Hands>(person) is { Amount: > 0 } hands)
                {
                    carried.Add((Ownership.Of(town.World, person), hands.Load));
                }
            }
            Assert.Equal(60, town.Everything(Good.Grain));
            return Deals(town).Length == 0;
        }, 5 * Day);
        Assert.Equal([(town.Side(!isOurs), Good.Grain), (town.Side(isOurs), Good.Bread)], carried.OrderBy(item => item.Good == Good.Bread));
        Assert.False(town.IsNews(NoticeKind.PartLapsed));
        town.Run(Day / 3);
        Assert.Equal(30 + (2 * sack * (isOurs ? -1 : 1)), town.Total(Good.Grain, 0));
    }

    [Fact]
    public void Without_a_square_they_fetch_at_the_store_and_our_part_waits()
    {
        var town = new DealTown(squares: false);
        Ownership.Give(town.World, town.Town.Building(BuildingType.Square, 100, 50), town.City);
        town.Agree(0, [DealPart.Goods(Good.Wood, 1)], DealPart.Goods(Good.Stone, 1));
        town.Until(() => town.World.All<Promise>().All(item => item.Component.Giver != 0), 3 * Day);
        town.Run(8 * Day);
        // The stone still waits in their square for the day when we can fetch it.
        Assert.Equal(1, Assert.Single(town.World.All<Promise>()).Component.Left);
        town.Town.Building(BuildingType.Square, 7, 50);
        town.Until(() => Deals(town).Length == 0, 4 * Day);
        Assert.Equal(40 + Stone, town.Total(Good.Stone, 0) + town.OnTheGround(Good.Stone));
    }

    [Fact]
    public void A_square_that_goes_away_leaves_its_goods_and_the_orders_wait()
    {
        var town = new DealTown([(Good.Wood, Wood), (Good.Bread, 90)]);
        town.Town.Order(Order(town, Good.Wood, 2, Good.Stone));
        town.Until(() => town.InSquare(Good.Wood) == Wood, Day);
        town.Town.Order(new Demolish(town.Square.Id));
        town.Until(() => !town.World.Has<Building>(town.Square), Day);
        // Some of the post comes back too.
        Assert.InRange(town.Total(Good.Wood, 0) + town.OnTheGround(Good.Wood), Wood, Wood + 3);
        Assert.Equal(DealState.Waiting, Deals(town)[0].State);
    }

    [Fact]
    public void Somebody_comes_alone_only_while_there_is_something_to_do()
    {
        var town = new DealTown();
        town.Run(100);
        Assert.Empty(HireSystem.Workers(town.World, town.Square));
        town.Town.Order(new ProposeDeal(town.City, DealParts.None, new([DealPart.Goods(Good.Stone, 6)])));
        town.Until(() => HireSystem.Workers(town.World, town.Square).Count == 1, 200);
        town.Until(() => Squares.Open(town.World, 0) == 0, 2 * Day);
        town.Until(() => HireSystem.Workers(town.World, town.Square).Count == 0, Day);
    }

    [Fact]
    public void An_accepted_offer_of_theirs_needs_a_square_and_the_goods()
    {
        var town = new DealTown([(Good.Wood, 1), (Good.Bread, 90)], squares: false);
        Assert.Equal(Refusal.NothingThere, Answer(new([DealPart.Goods(Good.Wood, 1)]), new([DealPart.Peace])));
        Assert.Equal(Refusal.NeedsSquare, Answer(new([DealPart.Goods(Good.Bread, 1)]), new([DealPart.Goods(Good.Stone, 1)])));
        town.Town.Building(BuildingType.Square, 7, 50);
        Assert.Equal(Refusal.None, Answer(new([DealPart.Goods(Good.Bread, 1)]), new([DealPart.Goods(Good.Stone, 1)])));

        Refusal Answer(DealParts ours, DealParts theirs)
        {
            var deal = town.World.Create();
            town.World.Set(deal, new Deal(town.City, 0, theirs, ours, DealState.Offered, 0));
            var person = Ownership.All<Needs>(town.World, town.City)[0].Entity;
            town.World.Set(person, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
            return Outcomes.Answer(town.World, 0, person, Choice.Accept);
        }
    }

    [Fact]
    public void Before_the_first_square_nobody_comes_only_to_talk()
    {
        var town = Neighbors.Two(DealTown.Rich, DealTown.Rich, squares: false);
        for (var i = 0; i < 2 * Day; i++)
        {
            if (i % 200 == 0)
            {
                town.Town.Refresh(0);
                town.Town.Refresh(town.City);
            }
            town.Town.World.Tick();
            Assert.DoesNotContain(town.Town.World.All<Journey>(), item => item.Component.Host == 0);
        }
        town.Town.Building(BuildingType.Square, 7, 50);
        town.Town.Until(() =>
        {
            town.Town.Refresh(town.City);
            return town.Town.Visitor() is not null;
        }, 2 * Day);
    }
}
