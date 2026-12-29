using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Diplomacy;

// The panel of a square: who the neighbors are, what they feel, and how each order goes on.
public sealed class SquareRowTests
{
    private static readonly Texts English = Texts.Load("en");

    private static ProposeDeal Give(DealTown town, Good good, int loads, params DealPart[] gets) => new(town.City, new([DealPart.Goods(good, loads)]), new(gets));

    private static SquareOrder Only(DealTown town) => Assert.Single(SquareRows.Orders(town.World, English));

    private static string Now(DealTown town) => SquareRows.Now(town.World, English).Words;

    [Fact]
    public void A_neighbor_has_a_face_and_words_and_says_why_no_order_is_possible()
    {
        var town = new DealTown();
        var row = Assert.Single(SquareRows.Neighbors(town.World, English));
        Assert.Equal((town.City, "We get on well", null), (row.City, row.Mood, row.Obstacle));
        Assert.Equal("Deals with neighbors begin here", Now(town));
        for (var i = 1; i <= Squares.MostOrders; i++)
        {
            town.Town.Order(Give(town, Good.Wood, 1, DealPart.Goods(Good.Stone, 1 + (i % 5))));
        }
        town.Run(1);
        Assert.Equal("10 of 10", SquareRows.Count(town.World, English));
        Assert.Equal("There are 10 orders already", SquareRows.Neighbors(town.World, English)[0].Obstacle);
    }

    [Fact]
    public void An_order_says_what_is_missing_and_then_where_its_messenger_is()
    {
        var town = new DealTown([(Good.Wood, 2), (Good.Bread, 90)]);
        town.Fix(1);
        town.Town.Order(Give(town, Good.Wood, 2, DealPart.Goods(Good.Stone, 1)));
        town.Run(1);
        Assert.Equal(("4 logs for 2 stones", OrderStep.Lacks, "Not enough wood: 0 of 4"), (Only(town).Text, Only(town).Step, Only(town).State));
        town.Until(() => Only(town).State == "Not enough wood: 2 of 4", DealTown.Day / 2);
        town.World.Set(town.Ours, new Stock(Amounts.Of((Good.Wood, 20), (Good.Bread, 90))));
        Assert.Equal(("We gather wood: 2 of 4", OrderStep.Gathers, 2, 4), (Only(town).State, Only(town).Step, Only(town).Bar!.Held, Only(town).Bar!.Most));
        town.Until(() => Only(town).State == "The messenger walks there", 2 * DealTown.Day);
        Assert.Equal("A messenger is on the way", Now(town));
        town.Until(() => Only(town).State == "The messenger comes home", DealTown.Day);
        town.Until(() => !Only(town).IsOpen, DealTown.Day);
        Assert.Equal("There are answers", Now(town));
    }

    // A yes stays with both sides, until the last load is home.
    [Fact]
    public void An_accepted_order_shows_both_sides_and_who_walks_for_them()
    {
        var town = new DealTown(theirs: [(Good.Bread, 90), (Good.Stone, 200)]);
        town.Fix(1);
        town.Agree(0, [DealPart.Goods(Good.Wood, 2)], DealPart.Goods(Good.Stone, 1));
        var row = Only(town);
        Assert.Equal((OrderStep.Yes, "They said yes"), (row.Step, row.State));
        Assert.Equal(("They come for it", "0 of 4"), (row.Agreed!.Gives[0].State, row.Agreed.Gives[0].Count));
        town.Until(() => Only(town).Agreed!.Gets[0].State == "We go for it", 100);
        town.Until(() => Only(town).Agreed!.Gets[0].State == "On the way home", DealTown.Day);
        town.Until(() => Only(town).Agreed!.Gets[0].State == "Here already", DealTown.Day);
        town.Until(() => SquareRows.Orders(town.World, English).Count == 0, 3 * DealTown.Day);
    }

    [Fact]
    public void Two_orders_for_one_neighbor_go_one_after_the_other()
    {
        var town = new DealTown();
        town.Town.Order(Give(town, Good.Wood, 1, DealPart.Goods(Good.Stone, 1)));
        town.Town.Order(Give(town, Good.Wood, 1, DealPart.Peace));
        town.Run(1);
        Assert.Equal("Waits for its turn", SquareRows.Orders(town.World, English)[1].State);
    }

    [Fact]
    public void Only_a_no_of_the_neighbor_is_a_no()
    {
        var town = new DealTown();
        void Set(Objection why) => town.World.Set(town.World.Create(), new Deal(0, town.City, new([DealPart.Goods(Good.Bread, 1)]), new([DealPart.Goods(Good.Stone, 1)]), DealState.Refused, town.World.Now, Why: why));
        Set(Objection.TooLittle);
        Set(Objection.Hungry);
        Assert.Equal(["They said no: they want more for their stone", "No deal: our people need the food"], SquareRows.Orders(town.World, English).Select(row => row.State));
    }

    [Fact]
    public void Who_came_to_deal_stands_first_and_an_offer_that_we_accept_is_in_the_list()
    {
        var town = new DealTown();
        var deal = town.World.Create();
        town.World.Set(deal, new Deal(town.City, 0, new([DealPart.Goods(Good.Stone, 1)]), new([DealPart.Goods(Good.Wood, 1)]), DealState.Offered, town.World.Now));
        var person = Terra.Sim.Cities.Ownership.All<Citizen>(town.World, town.City)[0].Entity;
        town.World.Set(person, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        Assert.Equal([(town.City, person.Id)], SquareRows.Visitors(town.World));
        Assert.Equal("Somebody came to deal", Now(town));
        town.World.Remove<Journey>(person);
        DealRules.Agree(town.World, deal, town.World.Get<Deal>(deal));
        Assert.Equal(("2 logs for 2 stones", "We said yes", null), (Only(town).Text, Only(town).State, Only(town).Close));
    }

    [Fact]
    public void Without_a_square_the_button_says_that_one_is_necessary()
    {
        var town = new DealTown(squares: false);
        var deal = town.World.Create();
        town.World.Set(deal, new Deal(town.City, 0, new([DealPart.Goods(Good.Stone, 1)]), new([DealPart.Goods(Good.Wood, 1)]), DealState.Offered, town.World.Now));
        town.World.Set(Terra.Sim.Cities.Ownership.All<Citizen>(town.World, town.City)[0].Entity, new Journey(0, Purpose.Propose, deal.Id, Stage.Wait, 0, Load.None, Load.None));
        (string?, bool) Now() => (DealRows.Theirs(town.World, English, town.City)!.Obstacle, DealRows.Theirs(town.World, English, town.City)!.NeedsSquare);
        Assert.Equal(("It needs a square", true), Now());
        var site = town.Town.Site(BuildingType.Square, 7, 50);
        Assert.Equal(("The square is not ready yet", false), Now());
        Assert.Equal("The square is not ready yet", SquareRows.Neighbors(town.World, English)[0].Obstacle);
        town.World.Remove<Site>(site);
        Assert.Equal((null, false), Now());
    }

    // The page of the neighbor still shows the orders of a square that is gone.
    [Fact]
    public void An_order_without_a_square_says_that_it_needs_one()
    {
        var town = new DealTown();
        town.Town.Order(Give(town, Good.Wood, 1, DealPart.Goods(Good.Stone, 1)));
        town.Run(1);
        foreach (var square in Squares.Of(town.World, 0).ToArray())
        {
            town.World.Destroy(square);
        }
        Assert.Equal((OrderStep.Lacks, "It needs a square"), (Only(town).Step, Only(town).State));
    }

    // The top bar and the menu tell only what the city can use.
    [Fact]
    public void What_waits_for_a_neighbor_is_in_no_number_of_the_city()
    {
        var town = new DealTown([(Good.Wood, 30), (Good.Bread, 90)]);
        int[] Now() => [CityGoods.Count(town.World)[(int)Good.Wood].Total, CityGoods.Free(town.World)[Good.Wood], CityGoods.Of(town.World, 0)[Good.Wood]];
        Assert.Equal([30, 30, 30], Now());
        town.World.Set(town.Square, new Stock(Amounts.Of((Good.Wood, 6))));
        town.World.Set(town.Square, new Gathered(Amounts.Of((Good.Wood, 4))));
        Assert.Equal([32, 32, 32], Now());
    }
}
