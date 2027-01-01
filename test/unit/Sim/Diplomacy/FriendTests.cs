using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Diplomacy;

public sealed class FriendTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void A_quiet_neighbor_visits_each_day_with_something_new_and_a_welcome_makes_trust()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        town.Run(Day);
        town.Refresh(city);
        town.Answer(Purpose.Visit, Choice.Welcome);
        var first = town.Feels(city);
        Assert.InRange(first.Points(RelationCause.Visits), 1, 6);
        Assert.InRange(first.LastMessage, Day / 2, (Day * 5) / 4);
        var second = Topics.Choose(town.World, city, 0, first);
        Assert.NotEqual(first.Topic, second);
        Assert.NotEqual(second, Topics.Choose(town.World, city, 0, first with { Topic = second }));
    }

    [Fact]
    public void People_who_never_answer_get_fewer_visits_and_no_blame()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 300)]);
        town.Warm(city);
        town.Meet(city);
        Relations.Change(town.World, city, 0, relation => relation with { NextAsk = 90 * Day });
        town.Until(() => town.Feels(city).Ignored == 1, 3 * Day);
        Assert.Equal(0, town.Feels(city).Trust);
        var (left, topic) = (town.Feels(city).LastMessage, town.Feels(city).Topic);
        Assert.NotEqual(Topic.None, topic);
        Relations.Change(town.World, city, 0, relation => relation with { Ignored = 3 });
        town.Until(() => town.Feels(city).LastMessage > left, 9 * Day);
        Assert.True(town.World.Now - left > 4 * Day);

        // The player saw the first visitor, also without an answer. So the second one says something else.
        Assert.NotEqual(topic, town.Feels(city).Topic);
    }

    [Fact]
    public void Nobody_chats_while_our_building_stands_on_their_land()
    {
        var (town, city, _, _) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 90)]);
        town.Meet(city);
        var mill = town.Building(BuildingType.Mill, 78, 60);
        // They wait for some days after an excuse. In this time they have nothing else to say.
        town.World.Set(town.World.Create(), new Grievance(
            city, 0, GrievanceCause.Building, Zone.West, mill.Id, SmallTown.At(78, 60), 20, Talks.Apologized, 0, 1, true));
        for (var i = 0; i < 2 * Day; i += 50)
        {
            town.Run(50);
            Assert.DoesNotContain(town.World.All<Journey>(), item => item.Component.Purpose == Purpose.Visit);
        }
    }

    [Fact]
    public void Presents_count_by_their_value_and_presents_alone_make_no_friend()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Bread, 90)]);
        Relations.Thank(town.World, city, 0, new(Good.Wood, 1));
        Assert.Equal(2, town.Feels(city).Trust);
        Relations.Thank(town.World, city, 0, new(Good.Bread, 12));
        Assert.InRange(town.Feels(city).Trust, 4, 6);
        for (var i = 0; i < 100; i++)
        {
            Relations.Thank(town.World, city, 0, new(Good.Bread, 12));
        }
        Assert.InRange(town.Feels(city).Trust, 15, Relation.Friend - 1);
    }

    [Theory]
    [InlineData(Relation.Friend, false)]
    [InlineData(Relation.Warm + 10, true)]
    public void A_warm_friend_brings_a_present_in_autumn_one_time(int trust, bool comes)
    {
        var (town, city, ours, theirs) = Neighbors.Two([(Good.Bread, 60)], [(Good.Bread, 90), (Good.Stone, 60)]);
        town.Run((2 * Calendar.TicksPerSeason) - Day);
        town.World.Set(ours, new Stock(Amounts.Of((Good.Bread, 60))));
        town.World.Set(theirs, new Stock(Amounts.Of((Good.Bread, 90), (Good.Stone, 60))));
        foreach (var (entity, _) in town.World.All<Relation>())
        {
            town.World.Destroy(entity);
        }
        town.Meet(city, new RelationReason(RelationPart.Trust, RelationCause.Paid, trust * 11));
        Relations.Change(town.World, city, 0, relation => relation with { NextAsk = 90 * Day, LastMessage = town.World.Now });
        town.Run((3 * Calendar.TicksPerSeason) - (int)town.World.Now - 100);
        // Up to three carriers come, if they are rested.
        Assert.InRange(town.Stored(ours, Good.Stone), comes ? 2 : 0, comes ? 6 : 0);
    }

    [Theory]
    [InlineData(Stance.Open, true, true)]
    [InlineData(Stance.Closed, true, false)]
    [InlineData(Stance.Closed, false, true)]
    public void No_family_moves_to_a_city_whose_neighbor_closed_its_doors_while_somebody_lives_there(Stance stance, bool isAlive, bool comes)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30);
        town.Building(BuildingType.Well, 38, 30);
        town.Building(BuildingType.Hut, 30, 40, 2);
        town.Building(BuildingType.Hut, 36, 40, 2);
        town.Couple(30, 37);
        var city = town.City(58, 58);
        town.World.Set(town.World.Create(), new Relation(city, 0, RelationReasons.None, stance));
        var guest = isAlive ? town.Settler(58, 58).For(town, city) : (Entity?)null;
        for (var i = 0; i < 20 && CityLog.Of(town.World).Arrived == 0; i++)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 40))));
            if (guest is { } person)
            {
                town.World.Set(person, Needs.Fresh);
            }
            town.Run(600);
        }
        Assert.Equal(comes, CityLog.Of(town.World).Arrived > 0);
    }
}
