using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// How a wrong ends. The player always has something to do about it, and never pays for nothing.
public sealed class AmendsTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Fact]
    public void A_payment_comes_back_when_the_building_is_gone_before_the_messenger_is_home()
    {
        var (town, city, ours, mill) = Warned();
        var person = new Entity(town.Messenger(Purpose.Warn));
        var (good, before) = (town.Visitor()!.Gets.Good, town.Stored(ours, town.Visitor()!.Gets.Good));
        town.Order(new AnswerMessenger(person.Id, Choice.Pay));
        town.Until(() => town.World.Get<Hands>(person).Holds(good) > 0, Day);
        town.World.Destroy(mill);
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.Equal(before, town.Stored(ours, good));
        Assert.Empty(town.World.All<Agreement>());
        Assert.True(IsNews(town, "notice.MatterSolved"));
        Assert.True(town.Feels(city).Trust >= 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_no_building_left_the_messenger_takes_nothing_and_blames_nobody(bool pays)
    {
        var (town, city, ours, mill) = Warned();
        var person = new Entity(town.Messenger(Purpose.Warn));
        var (good, before) = (town.Visitor()!.Gets.Good, town.Stored(ours, town.Visitor()!.Gets.Good));
        town.World.Destroy(mill);
        if (pays)
        {
            town.Order(new AnswerMessenger(person.Id, Choice.Pay));
        }
        town.Run(200);
        Assert.NotEqual(Stage.Wait, town.World.Get<Journey>(person).Stage);
        town.Until(() => !town.World.Has<Journey>(person), Day);
        Assert.Equal(before, town.Stored(ours, good));
        Assert.Empty(town.World.All<Agreement>());
        Assert.True(IsNews(town, "notice.MatterSolved"));
        Assert.Equal(0, town.Feels(city).Points(RelationCause.IgnoredMessenger));
    }

    [Fact]
    public void A_payment_counts_for_the_building_that_stands_there_now()
    {
        var (town, city, _, mill) = Warned();
        var person = new Entity(town.Messenger(Purpose.Warn));
        town.World.Destroy(mill);
        var next = town.Building(BuildingType.Mill, 78, 60);
        town.Run(250);
        town.Order(new AnswerMessenger(person.Id, Choice.Pay));
        town.Until(() => !town.World.Has<Journey>(person), Day);
        var wrong = Assert.Single(Grievances.Of(town.World, city, 0)).Grievance;
        Assert.Equal((next.Id, Talks.Settled), (wrong.Place, wrong.Talks));
    }

    [Fact]
    public void Nobody_fetches_the_rest_of_a_payment_for_a_building_that_is_gone()
    {
        var (town, city, _, mill) = Warned();
        var wrong = Grievances.Of(town.World, city, 0)[0].Entity;
        var debt = town.World.Create();
        town.World.Set(debt, new Agreement(city, 0, Load.None, new(Good.Wood, 2), 1, true, 90 * Day, 0, 0, 3, wrong.Id));
        town.World.Destroy(mill);
        town.Run(400);
        Assert.False(town.World.Has<Agreement>(debt));
    }

    [Fact]
    public void Gifts_pay_for_the_trees_and_open_the_doors_with_no_messenger()
    {
        var (town, city, _, _) = Closed();
        var wrong = town.World.Create();
        town.World.Set(wrong, new Grievance(city, 0, GrievanceCause.Trees, Zone.West, 0, SmallTown.At(70, 60), 24, Talks.Failed, 0, 2));
        Give(town);
        Assert.Equal(Stance.Closed, town.Feels(city).Stance);
        Assert.InRange(town.World.Get<Grievance>(wrong).Points, 10, 20);
        Give(town);
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
        Assert.Equal(Talks.Settled, town.World.Get<Grievance>(wrong).Talks);
        Assert.True(IsNews(town, "notice.DoorsOpened"));
        Assert.True(town.World.Now < Day, "The player waits for nobody.");
    }

    [Fact]
    public void A_gift_opens_no_doors_while_our_building_stands_there_and_opens_them_after_that()
    {
        var (town, city, _, _) = Closed();
        var mill = town.Building(BuildingType.Mill, 78, 60);
        town.Run(250);
        Give(town);
        Assert.Equal(Stance.Closed, town.Feels(city).Stance);
        town.World.Destroy(mill);
        Give(town);
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
    }

    [Fact]
    public void A_gift_counts_also_when_their_store_is_full()
    {
        var (town, city, _, theirs) = Closed();
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 60), (Good.Grain, 80))));
        Assert.Equal(0, Storage.Room(town.World, theirs, Good.Grain));
        var all = town.Total(Good.Grain);
        Give(town, Good.Grain, 3);
        Assert.Contains(town.World.All<Pile>(), pile => pile.Component.Good == Good.Grain);
        Assert.Equal(Stance.Open, town.Feels(city).Stance);
        Assert.Equal(all, town.Total(Good.Grain));
        Assert.All(town.World.All<Pile>(), pile => Assert.Equal(city, Ownership.Of(town.World, pile.Entity)));
    }

    [Fact]
    public void Goods_of_a_visitor_find_room_also_over_the_most_of_the_host()
    {
        var (town, _, _, theirs) = Closed();
        town.World.Set(theirs, Shelves.None.With(Good.Grain, 0, 0));
        var before = town.Stored(theirs, Good.Grain);
        Give(town, Good.Grain, 3);
        Assert.Equal(before + 3, town.Stored(theirs, Good.Grain));
    }

    [Theory]
    [InlineData(GrievanceCause.Building, Purpose.Warn)]
    [InlineData(GrievanceCause.Trees, Purpose.WarnOfTrees)]
    public void The_last_warning_is_a_danger_because_silence_closes_the_doors(GrievanceCause cause, Purpose purpose)
    {
        var (town, _, _, _) = Warned(cause, purpose);
        town.Run(120);
        Assert.Equal(Severity.Danger, town.World.All<Notice>().Single(item => item.Component.Kind == NoticeKind.MessengerWaits).Component.Severity);
    }

    // The last warning about a mill, or about trees, stands at our store.
    private static (SmallTown Town, int City, Entity Ours, Entity Mill) Warned(GrievanceCause cause = GrievanceCause.Building, Purpose purpose = Purpose.Warn)
    {
        var (town, city, ours, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        var mill = cause == GrievanceCause.Building ? town.Building(BuildingType.Mill, 78, 60) : default;
        var at = mill == default ? SmallTown.At(78, 60) : town.World.Get<Building>(mill).Middle;
        town.World.Set(town.World.Create(), new Grievance(city, 0, cause, Zone.West, mill.Id, at, 30, Talks.Refused, -2 * Day, 1, true));
        town.Until(() => town.Messenger(purpose) != 0, 2 * Day);
        return (town, city, ours, mill);
    }

    private static (SmallTown Town, int City, Entity Ours, Entity Theirs) Closed()
    {
        var all = Neighbors.Two(Full, Fed);
        all.Town.World.Set(all.Town.World.Create(), new Relation(all.City, 0, RelationReasons.None, Stance.Closed, 0, 0));
        return all;
    }

    // One rested person carries a full load to the neighbor.
    private static void Give(SmallTown town, Good good = Good.Wood, int amount = 2)
    {
        foreach (var (person, _) in Ownership.All<Needs>(town.World, Ownership.FirstCity))
        {
            town.World.Set(person, Needs.Fresh);
        }
        town.Order(new SendGift(town.World.All<City>()[0].Entity.Id, good, amount));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.BringGift, Stage: not Stage.Return }), 20);
        town.Until(() => town.World.All<Journey>().All(item => item.Component.Purpose != Purpose.BringGift || item.Component.Stage == Stage.Return), Day);
    }

    private static bool IsNews(SmallTown town, string key) => town.World.All<Notice>().Any(item => item.Component.Key == key);
}
