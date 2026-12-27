using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

// What can go wrong on the way.
public sealed class JourneyTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Fact]
    public void A_given_answer_stays()
    {
        var (town, _, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.Messenger(Purpose.Greet) != 0, 2 * Day);
        var person = new Entity(town.Messenger(Purpose.Greet));
        town.Order(new AnswerMessenger(person.Id, Choice.Welcome));
        town.Order(new AnswerMessenger(person.Id, Choice.SendAway));
        town.Run(1);
        Assert.Equal(Choice.Welcome, town.World.Get<Journey>(person).Answer);
        Assert.Equal(Refusal.NotReady, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
    }

    [Fact]
    public void Two_wrongs_send_one_messenger_and_not_two()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Meet(city);
        town.Building(BuildingType.Mill, 78, 60);
        town.Building(BuildingType.Mill, 78, 40);
        town.Until(() => town.World.All<Journey>().Count > 0, 2 * Day);
        // The pause between two messages is over, but the first messenger is still on the way.
        Relations.Change(town.World, city, 0, relation => relation with { LastMessage = 0 });
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, Needs.Fresh);
        }
        town.Run(800);
        Assert.Single(town.World.All<Journey>());
    }

    [Fact]
    public void A_messenger_with_a_closed_way_gives_up_after_a_day_and_lives_on()
    {
        var town = new SmallTown(110, (c, _) => c is 50 or 51 ? Ground.River : Ground.Grass);
        var city = town.City(90, 55);
        town.Building(BuildingType.Store, 14, 50, 0, Full);
        town.Building(BuildingType.Store, 88, 50, 0, (Good.Bread, 90)).For(town, city);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        var person = town.Settler(88, 58).For(town, city);
        town.Until(() => town.World.Has<Journey>(person), Day);
        town.Run(Day - 500);
        Assert.True(town.World.Has<Journey>(person));
        town.Until(() => !town.World.Has<Journey>(person), 1_000);
        Assert.DoesNotContain(town.Feels(city).Reasons.Items, reason => reason.Part == RelationPart.Trust);
        // The person comes home with an empty stomach, so one meal does not fill it.
        town.Until(() => town.NeedsOf(person).Food > 800, Day);
    }

    [Fact]
    public void A_messenger_from_a_far_city_has_the_time_to_arrive()
    {
        var town = new SmallTown(560, (_, _) => Ground.Grass);
        var city = town.City(545, 55);
        town.Building(BuildingType.Store, 14, 50, 0, Full);
        town.Building(BuildingType.Store, 543, 50, 0, (Good.Bread, 90)).For(town, city);
        town.Building(BuildingType.Well, 549, 50).For(town, city);
        var person = town.Settler(543, 58).For(town, city);
        town.Until(() => town.World.Has<Journey>(person), Day);

        // The land starts in its middle, so the other city is 700 m away for the rules. A sleep and a detour on the way take time too, so it arrives after more than a day.
        town.World.Set(person, town.World.Get<Journey>(person) with { Since = town.World.Now - (Day / 2) });
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Wait, Day);
    }

    [Fact]
    public void A_thirsty_carrier_drinks_at_our_well_before_the_way_home()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.World.Set(town.World.Create(), new Agreement(city, 0, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Deliver), Day);
        var carrier = town.World.All<Journey>().First(item => item.Component.Stage == Stage.Deliver).Entity;
        town.World.Set(carrier, Needs.Fresh with { Water = 400 });
        town.Until(() => town.World.Get<Journey>(carrier).Stage == Stage.Return, 1_500);
        Assert.True(town.NeedsOf(carrier).Water > 700);
    }

    [Theory]
    [InlineData(650)]
    [InlineData(300)]
    public void A_messenger_who_waits_stays_at_the_store_until_the_time_is_over_and_drinks_before_and_after(int water)
    {
        var (town, _, ours, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Go), 2 * Day);
        var person = town.World.All<Journey>()[0].Entity;
        town.World.Set(person, Needs.Fresh with { Water = water });
        town.Until(() => town.World.Get<Journey>(person).Stage == Stage.Wait, Day);
        for (var i = 0; town.World.Get<Journey>(person).Stage == Stage.Wait; i++)
        {
            Assert.True(Reach.At(town.World, town.World.Get<Position>(person), ours), $"The messenger left the store after {i} ticks.");
            town.Run(1);
        }
        town.World.Set(person, town.NeedsOf(person) with { Water = 300 });
        town.Until(() => town.NeedsOf(person).Water > 900, 1_000);
        town.Until(() => !town.World.Has<Journey>(person), Day);
    }

    [Fact]
    public void When_a_carrier_dies_the_goods_stay_on_the_ground_and_belong_to_the_same_city()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 40), (Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.World.Set(town.World.Create(), new Agreement(city, 0, new(Good.Bread, 12), new(Good.Stone, 2), 1, true, 0, 0, 0));
        town.Until(() => town.World.All<Journey>().Any(item => item.Component.Stage == Stage.Go), Day);
        town.Run(300);
        var carrier = town.World.All<Journey>().First(item => item.Component.Stage == Stage.Go).Entity;
        Deaths.Die(town.World, carrier, DeathCause.OldAge);
        var pile = Assert.Single(town.World.All<Pile>());
        Assert.Equal((Good.Bread, 12, city), (pile.Component.Good, pile.Component.Amount, Ownership.Of(town.World, pile.Entity)));
        Assert.Equal(40, town.Total(Good.Stone));
    }

    [Fact]
    public void A_city_ends_only_its_own_agreements_and_never_a_payment()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var third = town.City(50, 90, "Gabii");
        var deal = town.World.Create();
        town.World.Set(deal, new Agreement(city, third, new(Good.Bread, 6), new(Good.Wood, 2), 1, true, 90 * Day, 0, 0));
        var debt = town.World.Create();
        town.World.Set(debt, new Agreement(city, 0, Load.None, new(Good.Wood, 2), 1, true, 90 * Day, 0, 0, 3));
        town.Order(new EndAgreement(deal.Id));
        town.Order(new EndAgreement(debt.Id));
        town.Run(1);
        Assert.Equal([Refusal.Gone, Refusal.WrongPlace], town.World.All<RefusedOrder>().Select(item => item.Component.Reason).Order());
        Assert.Equal(2, town.World.All<Agreement>().Count);
    }
}
