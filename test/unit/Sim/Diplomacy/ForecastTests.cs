using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class ForecastTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    [Theory]
    [InlineData(Choice.Welcome)]
    [InlineData(Choice.GiveGift)]
    [InlineData(Choice.SendAway)]
    public void The_forecast_of_an_answer_is_what_really_happens(Choice choice)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Until(() => town.Messenger(Purpose.Greet) != 0, 2 * Day);
        var before = town.World.StateHash();
        var forecast = Forecast.Of(town.World, new(town.Messenger(Purpose.Greet)), choice);
        Assert.Equal(before, town.World.StateHash());
        town.Answer(Purpose.Greet, choice);
        Assert.Equal(town.Feels(city).Trust, forecast.Trust);
        Assert.NotEqual(0, forecast.Trust);
    }

    [Fact]
    public void The_forecast_tells_when_a_refusal_closes_the_doors()
    {
        var (town, city, _, _) = Neighbors.Two(Full, [(Good.Bread, 300)]);
        town.Warm(city);
        town.Meet(city);
        town.Building(BuildingType.Quarry, 78, 60);
        town.Until(() => town.Messenger(Purpose.Complain) != 0, 2 * Day);
        var words = new Entity(town.Messenger(Purpose.Complain));
        Assert.True(Forecast.Of(town.World, words, Choice.Apologize).Grievances < 0);
        Assert.False(Forecast.Of(town.World, words, Choice.Refuse).ClosesDoors);
        town.Answer(Purpose.Complain, Choice.Refuse);
        town.Until(() => town.Messenger(Purpose.Warn) != 0, 5 * Day);
        Assert.True(Forecast.Of(town.World, new(town.Messenger(Purpose.Warn)), Choice.Refuse).ClosesDoors);
    }

    [Fact]
    public void A_larger_gift_is_worth_more_and_one_person_can_carry_it()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var load = Forecast.GiftOf(town.World, Good.Wood)!;
        Assert.InRange(load.Amount, 1, 60);
        Assert.True(Forecast.OfGift(town.World, city, load).Trust > Forecast.OfGift(town.World, city, load with { Amount = 1 }).Trust);
        Assert.Null(Forecast.GiftOf(town.World, Good.Stone));
    }

    [Fact]
    public void The_diary_keeps_the_last_days_of_a_relation()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.Answer(Purpose.Greet, Choice.Welcome);
        town.Run(Day);
        var past = RelationDiary.Of(town.World, city, Ownership.FirstCity);
        Assert.Equal(0, past[0].Trust);
        Assert.True(past[^1].Trust > 0);
        town.Run(6 * Day);
        Assert.Equal(RelationDiary.Most, RelationDiary.Of(town.World, city, Ownership.FirstCity).Count);
    }
}
