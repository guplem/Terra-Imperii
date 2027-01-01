using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class CharacterTests
{
    private const int Day = Calendar.TicksPerDay;
    private static readonly (Good, int)[] Full = [(Good.Wood, 60), (Good.Bread, 60), (Good.Grain, 30)];
    private static readonly (Good, int)[] Fed = [(Good.Bread, 60)];

    // The screen has words only for the tones of the list.
    [Fact]
    public void Each_character_speaks_in_a_tone_that_has_words()
    {
        foreach (var purpose in Enum.GetValues<Purpose>())
        {
            var tones = ((int[])[0, 100]).SelectMany(value => (Character[])[new(value, value, value)]).Select(character => character.Tone(purpose)).ToArray();
            Assert.Empty(tones.Except(Journey.TonesOf(purpose)));
        }
        Assert.Equal((Trait.Greedy, Trait.Hot), (new Character(100, 100, 50).Tone(Purpose.AskToDig), new Character(100, 100, 50).Tone(Purpose.AskToShare)));
    }

    [Fact]
    public void Each_seed_has_a_neighbor_with_its_own_character()
    {
        var characters = Enumerable.Range(1, 30).Select(seed => Character.Create((ulong)seed)).ToArray();
        Assert.True(characters.Distinct().Count() > 25);
        Assert.Equal(6, characters.SelectMany(item => (Trait[])[item.Temper, item.Desire, item.Manner]).Distinct().Count());
    }

    [Fact]
    public void The_player_learns_the_clearest_trait_first_and_the_others_after_more_talks()
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.World.Set(new Entity(city), new Character(60, 5, 30));
        Assert.Empty(Character.Known(town.World, city));
        town.Meet(city);
        Talk(town, city, 1);
        Assert.Equal([Trait.Proud], Character.Known(town.World, city));
        Talk(town, city, 6);
        Assert.Equal([Trait.Proud, Trait.Open, Trait.Hot], Character.Known(town.World, city));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(100, true)]
    public void A_hot_neighbor_warns_the_day_after_a_refusal_and_a_patient_one_waits(int heat, bool isBack)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        town.World.Set(new Entity(city), new Character(heat, 50, 50));
        town.Meet(city);
        var mill = town.Building(BuildingType.Mill, 78, 60);
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.Center, mill.Id, SmallTown.At(78, 60), 30, Talks.Refused, 0, 1, true));
        town.Run(Day + DiplomacySystem.LastStart - 100);
        Assert.Equal(isBack, town.World.All<Journey>().Any(item => item.Component is { Purpose: Purpose.Warn, Tone: Trait.Hot }));
    }

    [Fact]
    public void An_open_neighbor_comes_first_with_an_offer_and_not_with_empty_words()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Stone, 60), (Good.Bread, 60)], [(Good.Bread, 60), (Good.Wood, 80)]);
        town.World.Set(new Entity(city), new Character(50, 50, 0));
        // It brings its own part together first.
        town.Until(() => town.World.All<Journey>().Count > 0, 2 * Day);
        Assert.Equal((Purpose.Propose, Topic.Material), (town.World.All<Journey>()[0].Component.Purpose, town.World.All<Journey>()[0].Component.Topic));
    }

    // One minute is 600 ticks.
    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void The_first_greeting_arrives_between_minute_twelve_and_minute_twenty(int care)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Bread, 90)]);
        town.World.Set(new Entity(city), new Character(50, 50, care));
        town.Run(Day);
        Assert.Equal(-1, town.Feels(city).LastMessage);
        town.Refresh(city);
        town.Until(() => town.Visitor() != null, Day);
        Assert.InRange(town.World.Now, 12 * 600, 20 * 600);
    }

    [Theory]
    [InlineData(10, 30)]
    [InlineData(90, 100)]
    public void A_greedy_neighbor_and_a_heavy_wrong_have_a_higher_price(int greed, int points)
    {
        var (town, city, _, _) = Neighbors.Two(Full, Fed);
        var quarry = town.Building(BuildingType.Quarry, 78, 60);
        var hut = town.Building(BuildingType.Well, 70, 60);
        int Loads(int most, int size, Entity place)
        {
            town.World.Set(new Entity(city), new Character(50, most, 50));
            return Market.Price(town.World, city, StoreNews.Look(town.World, city, 0), new(city, 0, GrievanceCause.Building, Zone.West, place.Id, default!, size, Talks.None, 0)).Loads;
        }

        Assert.True(Loads(90, 30, quarry) > Loads(10, 30, quarry));
        Assert.True(Loads(greed, 60, quarry) > Loads(greed, 20, quarry));
        Assert.True(Loads(greed, 30, quarry) > Loads(greed, 30, hut));
        Assert.True(Loads(greed, points, quarry) * Market.Most(Good.Wood) >= 6);
    }

    private static void Talk(SmallTown town, int city, int talks) =>
        Relations.Change(town.World, city, Ownership.FirstCity, relation => relation with { Talks = talks });
}
