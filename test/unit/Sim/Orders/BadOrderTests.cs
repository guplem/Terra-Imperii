using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Civilizations;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Orders;

// In a LAN game, an order comes from another computer. It can say anything.
public sealed class BadOrderTests
{
    private const int Person = 2;
    private const int Store = 3;
    private const int Far = 999_999;
    private static readonly DealParts Wood = new([DealPart.Goods(Good.Wood, 1)]);
    private static readonly DealParts Peace = new([DealPart.Peace]);
    private static readonly CellList Long = new(Enumerable.Range(0, 5_000).Select(i => new Cell(i % 60, i / 60)));

    public static TheoryData<string, Order> Bad() => new()
    {
        { "unknown building", new PlaceBuilding((BuildingType)200, 20, 20, 0) },
        { "building of an unknown people", new PlaceBuilding(BuildingType.Hut, 20, 20, 0, (Civilization)250) },
        { "replacement of an unknown people", new Replace(Store, BuildingType.Hut, (Civilization)250) },
        { "building that nobody taught", new PlaceBuilding(BuildingType.BrickHouse, 20, 20, 0, Civilization.Egypt) },
        { "unknown turn", new PlaceBuilding(BuildingType.Hut, 20, 20, 4) },
        { "negative turn", new PlaceBuilding(BuildingType.Hut, 20, 20, -1) },
        { "slant of nothing", new PlaceBuilding(BuildingType.Hut, 20, 20, 0, Slant: new(0, 0, 0)) },
        { "slant of a whole turn", new PlaceBuilding(BuildingType.Hut, 20, 20, 0, Slant: new(90, 0, 0)) },
        { "slant far from its place", new PlaceBuilding(BuildingType.Hut, 20, 20, 0, Slant: new(30, int.MinValue, 0)) },
        { "slant far outside", new PlaceBuilding(BuildingType.Hut, int.MaxValue, int.MinValue, 0, Slant: new(30, 0, 0)) },
        { "place far outside", new PlaceBuilding(BuildingType.Hut, int.MaxValue, int.MinValue, 0) },
        { "farm with no list", new PlaceFarm(20, 20, 0, null!) },
        { "farm with an unknown turn", new PlaceFarm(20, 20, 9, new([new Cell(24, 20)])) },
        { "farm with a field far outside", new PlaceFarm(20, 20, 0, new([new Cell(int.MaxValue, int.MinValue)])) },
        { "farm of an unknown type", new PlaceFarm(20, 20, 0, new([new Cell(24, 20)]), (BuildingType)250) },
        { "road with no list", new PlaceRoad(null!) },
        { "empty road", new PlaceRoad(new([])) },
        { "endless road", new PlaceRoad(Long) },
        { "canal with no list", new PlaceCanal(null!) },
        { "empty canal", new PlaceCanal(new([])) },
        { "endless canal", new PlaceCanal(Long) },
        { "canal far outside", new PlaceCanal(new([new Cell(int.MaxValue, int.MinValue)])) },
        { "canal as a house", new PlaceBuilding(BuildingType.Canal, 20, 20, 0) },
        { "endless field", new PlaceFarm(20, 20, 0, Long) },
        { "unknown bridge", new PlaceBridge((BuildingType)200, new(20, 20), 0) },
        { "bridge with an unknown turn", new PlaceBridge(BuildingType.Footbridge, new(20, 20), 5) },
        { "bridge far outside", new PlaceBridge(BuildingType.Footbridge, new(int.MaxValue, int.MinValue), 1) },
        { "bridge that is a house", new PlaceBridge(BuildingType.Hut, new(20, 20), 0) },
        { "bridge with no length", new PlaceBuilding(BuildingType.Footbridge, 20, 20, 0) },
        { "peace with nobody", new GiveIn(Far) },
        { "job for nobody", new AssignJob(Far, Store) },
        { "lock for nobody", new FixJob(Far, true) },
        { "lock for a store", new FixJob(Store, true) },
        { "keeper for nobody", new ChooseKeeper(Store, Far) },
        { "keeper of a store", new ChooseKeeper(Store, 1) },
        { "job for a store", new AssignJob(Store, Store) },
        { "site that is gone", new CancelSite(Far) },
        { "first place for nothing", new GoFirst(Far, true) },
        { "a sale at nothing", new SellHere(Far, true) },
        { "a sale in a city with no coins", new SellHere(Store, true) },
        { "a price in a city with no coins", new ChoosePrice(Good.Bread, 5) },
        { "a feast in a city with no coins", new HoldFeast() },
        { "a price of an unknown good", new ChoosePrice((Good)250, 1) },
        { "a price of a good that no family buys", new ChoosePrice(Good.Stone, 1) },
        { "a price over the highest one", new ChoosePrice(Good.Bread, 21) },
        { "an own price of an unknown good", new FreePrice(1, (Good)250) },
        { "an own price below zero", new FixPrice(1, Good.Bread, -1) },
        { "an own price over the highest one", new FixPrice(1, Good.Bread, 21) },
        { "an own price of a store that is not there", new FixPrice(987_654, Good.Bread, 3) },
        { "a pay in a city with no coins", new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 9, 0)) },
        { "a pay of a place in a city with no coins", new ChooseOwnPay(1, new(PayWay.Thing, 9, 0)) },
        { "a pay for no work", new ChoosePay((PaidWork)77, default, new(PayWay.Thing, 9, 0)) },
        { "a pay that is too high", new ChoosePay(PaidWork.Place, BuildingType.Quarry, new(PayWay.Thing, 900, 0)) },
        { "a pay below zero", new ChooseOwnPay(1, new(PayWay.Thing, -1, 0)) },
        { "a pay with an unknown way", new ChooseOwnPay(1, new((PayWay)9, 1, 0)) },
        { "a pay with no numbers", new ChoosePay(PaidWork.Site, default, null!) },
        { "a tax with no step", new ChooseTax(4) },
        { "a price below zero", new ChoosePrice(Good.Bread, -1) },
        { "first place for a ready store", new GoFirst(Store, true) },
        { "demolition of nothing", new Demolish(Far) },
        { "unknown replacement", new Replace(Store, (BuildingType)200) },
        { "visit of nothing", new GoOut(Person, Far) },
        { "visit of a store", new GoOut(Person, Store) },
        { "visit of nobody", new GoOut(Far, Store) },
        { "errand with no errand", new Send(Person, null!) },
        { "unknown errand", new Send(Person, new((ErrandKind)77, Store)) },
        { "haul of an unknown good", new Send(Person, new(ErrandKind.Haul, Store, Store, (Good)200, 1)) },
        { "haul of too much", new Send(Person, new(ErrandKind.Haul, Store, Store, Good.Wood, int.MaxValue)) },
        { "haul of less than nothing", new Send(Person, new(ErrandKind.Haul, Store, Store, Good.Wood, -4)) },
        { "haul from a place that is gone", new Send(Person, new(ErrandKind.Haul, Store, Far, Good.Wood, 1)) },
        { "craft in a store", new Send(Person, new(ErrandKind.Craft, Store)) },
        { "chop a store", new Send(Person, new(ErrandKind.Chop, Store)) },
        { "gather from a store", new Send(Person, new(ErrandKind.Gather, Store)) },
        { "sow a store", new Send(Person, new(ErrandKind.Sow, Store)) },
        { "build a ready store", new Send(Person, new(ErrandKind.Build, Store)) },
        { "errand to eat", new Send(Person, new(ErrandKind.Eat, Store)) },
        { "errand to dress", new Send(Person, new(ErrandKind.Dress, Store)) },
        { "hunt of a store", new Send(Person, new(ErrandKind.Hunt, Store)) },
        { "hunt of a herd that is gone", new Send(Person, new(ErrandKind.Hunt, Far, Store, Good.StoneSpear)) },
        { "hunt with an unknown good", new Send(Person, new(ErrandKind.Hunt, Far, Store, (Good)200)) },
        { "throw at a store", new Perform(Person, Act.Throw(new(Store))) },
        { "herd of a store", new Send(Person, new(ErrandKind.Herd, Store)) },
        { "clothes from empty hands", new Perform(Person, new(Deed.Dress)) },
        { "wool of a store", new Perform(Person, new(Deed.Shear, Store)) },
        { "errand to sleep in a store", new Send(Person, new(ErrandKind.Sleep, Store)) },
        { "meal of an unknown good", new Perform(Person, new(Deed.Eat, 0, (Good)200, 1)) },
        { "haul with a store in place of a cart", new Send(Person, new(ErrandKind.Haul, Store, Store, Good.Wood, 1, Store)) },
        { "haul with a cart that is gone", new Send(Person, new(ErrandKind.Haul, Store, Store, Good.Wood, 1, Far)) },
        { "walk home of no cart", new Send(Person, new(ErrandKind.Park, Store)) },
        { "poles of a store", new Perform(Person, Act.TakePoles(new(Store))) },
        { "end with a cart that nobody leads", new Perform(Person, Act.LetGo()) },
        { "action with no action", new Perform(Person, null!) },
        { "unknown action", new Perform(Person, new((Deed)99)) },
        { "walk to a place and to nothing", new Perform(Person, new(Deed.Walk, Far, Place: new Position(5_000, 5_000))) },
        { "walk to nothing", new Perform(Person, new(Deed.Walk)) },
        { "stride to nowhere", new Perform(Person, new(Deed.Stride)) },
        { "stride of a free person", new Perform(Person, Act.StrideTo(new Position(61_000, 61_000))) },
        { "wait for ever", new Perform(Person, Act.Wait(int.MaxValue)) },
        { "wait for less than nothing", new Perform(Person, Act.Wait(-5)) },
        { "drop an unknown good", new Perform(Person, Act.Drop((Good)200, 1)) },
        { "drop nothing", new Perform(Person, Act.Drop(Good.None, 1)) },
        { "step with no order", new AddStep(null!) },
        { "chain in a chain", new AddStep(new AddStep(new GoOut(Person, Store))) },
        { "building as a step", new AddStep(new CancelSite(Store)) },
        { "step with no errand", new AddStep(new Send(Person, null!)) },
        { "step to cut a store", new AddStep(new Send(Person, new(ErrandKind.Chop, Store))) },
        { "step to a thing that is gone", new AddStep(new Send(Person, new(ErrandKind.Chop, Far))) },
        { "step of nobody", new AddStep(new Perform(Far, Act.WalkTo(new Position(61_000, 61_000)))) },
        { "step outside of the land", new AddStep(new Perform(Person, Act.WalkTo(new Position(int.MaxValue, 0)))) },
        { "step that waits", new AddStep(new Perform(Person, Act.Wait(5))) },
        { "step that takes wood in the hand", new AddStep(new Perform(Person, Act.Take(new(Store), Good.Wood, 1))) },
        { "step that takes a tool from a person", new AddStep(new Perform(Person, Act.Take(new(Person), Good.StoneAxe, 1))) },
        { "step to work in nothing", new AddStep(new AssignJob(Person, Far)) },
        { "step to visit a store", new AddStep(new GoOut(Person, Store)) },
        { "end of a step that is not there", new DropStep(Person, 3) },
        { "end of a step of nobody", new DropStep(Far, 0) },
        { "action of a building", new Perform(Store, Act.Wait(5)) },
        { "control of a building", new TakeControl(Store) },
        { "release of a free person", new ReleaseControl(Person) },
        { "answer to nobody", new AnswerMessenger(Far, Choice.Accept) },
        { "answer to a person who asked nothing", new AnswerMessenger(Person, Choice.Accept) },
        { "unknown answer", new AnswerMessenger(Person, (Choice)77) },
        { "gift to a city that is not there", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, 1)]), DealParts.None) },
        { "gift to ourselves", new ProposeDeal(0, new([DealPart.Goods(Good.Wood, 1)]), DealParts.None) },
        { "gift of an unknown good", new ProposeDeal(Far, new([new(DealKind.Goods, new((Good)200, 1), 1)]), DealParts.None) },
        { "gift that nobody can carry", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, int.MaxValue)]), DealParts.None) },
        { "gift of less than nothing", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, -3)]), DealParts.None) },
        { "end of no agreement", new EndAgreement(Far) },
        { "end of a store", new EndAgreement(Store) },
        { "deal with a city that is not there", new ProposeDeal(Far, Wood, Peace) },
        { "deal with ourselves", new ProposeDeal(0, Wood, Peace) },
        { "deal with no lists", new ProposeDeal(Far, null!, null!) },
        { "empty deal", new ProposeDeal(Far, DealParts.None, DealParts.None) },
        { "deal with no part", new ProposeDeal(Far, new([null!]), Peace) },
        { "deal about an unknown thing", new ProposeDeal(Far, new([new((DealKind)77, Load.None)]), Peace) },
        { "deal with an unknown good", new ProposeDeal(Far, new([new(DealKind.Goods, new((Good)200, 1), 1)]), Peace) },
        { "deal with endless loads", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, int.MaxValue)]), Peace) },
        { "deal with a load of less than nothing", new ProposeDeal(Far, new([new(DealKind.Goods, new(Good.Wood, -5), 1)]), Peace) },
        { "deal about nothing twice", new ProposeDeal(Far, new([DealPart.Peace, DealPart.Peace]), DealParts.None) },
        { "peace with no length", new ProposeDeal(Far, new([DealPart.PeaceFor(0)]), DealParts.None) },
        { "peace for ever", new ProposeDeal(Far, new([DealPart.PeaceFor(int.MaxValue)]), DealParts.None) },
        { "wood for a season", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, 1) with { Seasons = 1 }]), DealParts.None) },
        { "deal about the land of nobody", new ProposeDeal(Far, new([DealPart.Land(-3)]), Peace) },
        { "lesson about an unknown piece", new ProposeDeal(Far, new([DealPart.Teach((Piece)200)]), Peace) },
        { "home in a store", new MoveHome(Person, Store) },
        { "home that is gone", new MoveHome(Person, Far) },
        { "home for a building", new MoveHome(Store, Store) },
        { "end of no deal", new EndDeal(Far) },
        { "no deal off the list", new CloseDeal(Far) },
        { "deal with more loads than people carry", new ProposeDeal(Far, new([DealPart.Goods(Good.Wood, DealPart.MostLoads + 1)]), Peace) },
        { "study of an unknown statistic", new Study((Statistic)200) },
        { "study of what is no practice", new Study(Statistic.ChildrenBorn) },
        { "lesson in a store", new Send(Person, new(ErrandKind.Learn, Store)) },
        { "house that nobody knows how to build", new PlaceBuilding(BuildingType.BrickHouse, 20, 20, 0) },
        { "more of an unknown work", new ChooseImportance((BuildingType)200, Importance.High) },
        { "more work in a house", new ChooseImportance(BuildingType.Hut, Importance.High) },
        { "more work in a market where nobody works", new ChooseImportance(BuildingType.Market, Importance.High) },
        { "unknown wish for a work", new ChooseImportance(BuildingType.WoodCamp, (Importance)77) },
        { "building of another people", new PlaceBuilding(BuildingType.Mill, 20, 20, 0) },
        { "replacement of another people", new Replace(Store, BuildingType.Bakery) },
        { "least of an unknown good", new FixShelf(Store, (Good)200, 1, 2) },
        { "least of nothing", new FixShelf(Store, Good.None, 1, 2) },
        { "least below zero", new FixShelf(Store, Good.Wood, -1, 2) },
        { "least over the most", new FixShelf(Store, Good.Wood, 3, 2) },
        { "most without an end", new FixShelf(Store, Good.Wood, 3, int.MaxValue) },
        { "least of water in a store", new FixShelf(Store, Good.Water, 1, 2) },
        { "least in a place that is gone", new FixShelf(Far, Good.Wood, 1, 2) },
        { "least of a person", new FixShelf(Person, Good.Wood, 1, 2) },
        { "work for an unknown good", new AskFor(Store, (Good)200, AskForm.Bring, 2) },
        { "work of an unknown form", new AskFor(Store, Good.Wood, (AskForm)77, 2) },
        { "work for no unit", new AskFor(Store, Good.Wood, AskForm.Bring, 0) },
        { "work without an end", new AskFor(Store, Good.Wood, AskForm.Bring, int.MaxValue) },
        { "work of a store that makes nothing", new AskFor(Store, Good.Wood, AskForm.Once, 2) },
        { "water for a store", new AskFor(Store, Good.Water, AskForm.Bring, 2) },
        { "work of a place that is gone", new AskFor(Far, Good.Wood, AskForm.Bring, 2) },
        { "work of a person", new AskFor(Person, Good.Wood, AskForm.Bring, 2) },
        { "end of an unknown good", new StopAsking(Store, (Good)200, true) },
        { "end of a line that is not there", new StopAsking(Store, Good.Wood, true) },
        { "numbers of an unknown good back", new FreeShelf(Store, (Good)200) },
        { "numbers of a place that is gone back", new FreeShelf(Far, Good.Wood) },
        { "mark on nobody", new Remember(Far, true) },
        { "mark on a store", new Remember(Store, true) },
        { "visit to a store", new Send(Person, new(ErrandKind.Mourn, Store)) },
        { "goodbye to a store", new Perform(Person, new(Deed.Mourn, Store)) },
        { "job of a soldier with no route", new StartDuty(Person, DutyKind.Defend, 0, null!) },
        { "unknown job of a soldier", new StartDuty(Person, (DutyKind)77, 0, new([new Cell(1, 1)])) },
        { "defence of two places", new StartDuty(Person, DutyKind.Defend, 0, new([new Cell(1, 1), new Cell(2, 2)])) },
        { "patrol with no way", new StartDuty(Person, DutyKind.Patrol, 0, new([new Cell(1, 1)])) },
        { "endless patrol", new StartDuty(Person, DutyKind.Patrol, 0, Long) },
        { "advance far outside", new StartDuty(Person, DutyKind.Advance, 0, new([new Cell(int.MaxValue, int.MinValue)])) },
        { "attack on nobody", new StartDuty(Person, DutyKind.Attack, Far, new([])) },
        { "attack on a store", new StartDuty(Person, DutyKind.Attack, Store, new([])) },
        { "attack on oneself", new StartDuty(Person, DutyKind.Attack, Person, new([])) },
        { "escort of nobody", new StartDuty(Person, DutyKind.Escort, 0, new([])) },
        { "follow of oneself", new StartDuty(Person, DutyKind.Follow, Person, new([])) },
        { "soldier who is a store", new StartDuty(Store, DutyKind.Defend, 0, new([new Cell(1, 1)])) },
        { "end of no job of a soldier", new EndDuty(Person) },
        { "drill in a store", new Send(Person, new(ErrandKind.Train, Store)) },
        { "unknown blow", new Perform(Person, Act.Strike((Attack)77, new Position(5_000, 5_000))) },
        { "blow at nowhere", new Perform(Person, new(Deed.Strike)) },
        { "shield toward nowhere", new Perform(Person, new(Deed.Guard)) },
        { "shield for ever", new Perform(Person, Act.Guard(new Position(5_000, 5_000), int.MaxValue)) },
        { "dodge to nowhere", new Perform(Person, new(Deed.Dodge)) },
        { "drill in no place", new Perform(Person, new(Deed.Train, Far)) },
        { "order from another version", new FromTheFuture() },
        { "no order", null! },
    };

    private sealed record FromTheFuture : Order;

    [Theory]
    [MemberData(nameof(Bad))]
    public void An_order_that_makes_no_sense_is_refused_and_the_game_goes_on(string name, Order order)
    {
        var town = new SmallTown();
        if (name.EndsWith("of another people", StringComparison.Ordinal))
        {
            MaizePeople.Settle(town);
        }
        Assert.Equal(Person, town.Person(30, 30).Id);
        Assert.Equal(Store, town.Building(BuildingType.Store, 40, 40).Id);
        town.Order(order);
        town.Run(1);
        Assert.True(town.World.All<RefusedOrder>().Count == 1, name);
        Assert.NotEqual(0UL, town.World.StateHash());
        town.Run(30);
        Assert.Single(town.World.All<Building>());
        Assert.False(town.World.Has<Errand>(new(Person)));
    }
}
