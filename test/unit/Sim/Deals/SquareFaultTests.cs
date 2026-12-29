using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Deals;

// What happens when a deal does not go its usual way: nobody loses goods, gives them two times or gets the blame for nothing.
public sealed class SquareFaultTests
{
    private const int Day = DealTown.Day;
    private static readonly int Stone = Market.Most(Good.Stone);

    // Else a city that has no worker in its square keeps its goods, gets ours, and nobody is to blame.
    [Fact]
    public void A_guest_gets_the_promised_goods_from_the_store_when_nobody_brought_them_to_the_square()
    {
        var town = new DealTown();
        var deal = town.Agree(0, [DealPart.Peace], DealPart.Goods(Good.Stone, 1));
        var promise = town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods).Entity;
        var person = Ownership.All<Citizen>(town.World, 0)[0].Entity;
        town.World.Set(person, town.World.Get<Building>(town.Theirs).Entrance.Center);
        town.World.Set(person, new Journey(town.City, Purpose.Fetch, promise.Id, Stage.Collect, town.World.Now, Load.None, new(Good.Stone, Stone)));
        town.Until(() => town.World.Get<Hands>(person).Holds(Good.Stone) == Stone, 60);
        Assert.True(town.World.Has<Deal>(deal));
    }

    [Fact]
    public void Goods_that_lie_in_the_square_already_are_not_promised_a_second_time()
    {
        var town = new DealTown();
        var other = DealParts.None;
        town.Agree(town.City, [DealPart.Goods(Good.Stone, 2)], DealPart.Peace);
        Assert.Equal(2 * Stone, DealRules.ToBring(town.World, town.City, Good.Stone, other));
        town.World.Set(Squares.Of(town.World, town.City).First(), new Stock(Amounts.Of((Good.Stone, Stone))));
        Assert.Equal(Stone, DealRules.ToBring(town.World, town.City, Good.Stone, other));
        Assert.Equal(2 * Stone, DealRules.Owed(town.World, town.City, Good.Stone, other));
    }

    [Fact]
    public void A_present_that_ends_before_somebody_left_gives_nothing_away()
    {
        var town = new DealTown();
        var ours = town.Total(Good.Wood, 0);
        town.Town.Order(DealTown.Present(town.City, Good.Wood));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Load), 2 * Day);
        town.Town.Order(new EndDeal(Assert.Single(town.World.All<Deal>()).Entity.Id));
        town.Until(() => town.World.All<Journey>().Count == 0, Day);
        town.Until(() => town.Total(Good.Wood, 0) == ours, Day);
        Assert.Empty(town.World.All<Deal>());
        Assert.Equal(0, Relations.Of(town.World, town.City, 0).Points(RelationCause.Gift));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void Closed_doors_end_the_orders_of_a_neighbor_but_not_one_about_peace(bool isPeace, int left)
    {
        var town = new DealTown();
        town.World.Set(town.World.Create(), new Deal(town.City, 0, new([isPeace ? DealPart.Peace : DealPart.Goods(Good.Wood, 1)]), new([DealPart.Goods(Good.Stone, 6), DealPart.Goods(Good.Wood, isPeace ? 1 : 0)]), DealState.Waiting, town.World.Now));
        Relations.Change(town.World, town.City, 0, relation => relation with { Stance = Stance.Closed });
        SquareWork.Tick(town.World);
        Assert.Equal(left, town.World.All<Deal>().Count);
    }

    [Fact]
    public void The_old_orders_of_a_neighbor_end_also_when_its_square_is_gone()
    {
        var town = new DealTown();
        town.World.Destroy(Squares.Of(town.World, town.City).First());
        town.World.Set(town.World.Create(), new Deal(town.City, 0, new([DealPart.Goods(Good.Wood, 1)]), new([DealPart.Goods(Good.Stone, 1)]), DealState.Waiting, -3 * Day));
        SquareWork.Tick(town.World);
        Assert.Empty(town.World.All<Deal>());
    }

    // A weak person carried a part of the first load. Only the next one brings that rest, and the others carry whole loads.
    [Fact]
    public void Several_people_do_not_all_walk_for_the_same_rest()
    {
        var town = new DealTown();
        town.Agree(0, [DealPart.Peace], DealPart.Goods(Good.Stone, 6));
        var (entity, promise) = town.World.All<Promise>().First(item => item.Component.Part.Kind == DealKind.Goods);
        town.World.Set(entity, promise with { Extra = 1 });
        town.Until(() => town.World.All<Journey>().Count(item => item.Component.Purpose == Purpose.Fetch) >= 2, 2 * Day);
        Assert.Single(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.Fetch && item.Component.Gets.Amount < Stone);
    }
}
