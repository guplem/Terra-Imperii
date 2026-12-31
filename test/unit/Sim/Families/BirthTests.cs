using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Families;

// In its own class: these tests last for days of the game, and classes run at the same time.
public sealed class BirthTests
{
    [Theory, Trait("Time", "Long")]
    [InlineData(2, 80, 5, 1)]
    [InlineData(3, 80, 5, 0)] // The home is full
    [InlineData(2, 12, 5, 0)] // There is little food
    [InlineData(2, 80, -5, 0)] // The parents are sad
    public void A_couple_has_a_child_when_the_home_has_a_bed_and_the_city_has_food(int children, int bread, int mood, int births)
    {
        var (town, store) = Hamlet(1, 1);
        var (mother, father) = (town.World.All<Needs>()[0].Entity, town.World.All<Needs>()[1].Entity);
        for (var i = 0; i < children; i++)
        {
            town.Child(20 + i, 35, 5 + i, (mother, father));
        }
        for (var day = 0; day < 12; day++)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, 40))));
            for (var i = 0; i < Day; i++)
            {
                town.World.Set(mother, new Mood(mood, MoodReasons.None));
                town.World.Set(father, new Mood(mood, MoodReasons.None));
                town.World.Tick();
            }
        }
        Assert.Equal((births, births), (CityLog.Of(town.World).Born, Statistics.Of(town.World).Total[Statistic.ChildrenBorn]));
        Assert.Equal(2 + children + births, town.People());
        if (births > 0)
        {
            var child = town.World.All<Needs>()[^1].Entity;
            Assert.Equal((mother.Id, father.Id), (Family.Of(town.World, child).Mother, Family.Of(town.World, child).Father));
            Assert.Equal(town.HomeOf(mother), town.HomeOf(child));
            // The day of the birth is luck. A child of the first tick would be 13 after 12 days, and it is as old as the memory of its mother.
            Assert.InRange(Body.Age(town.World.Get<Citizen>(child), town.World.Now), 0, 13);
            Assert.Equal(Family.Of(town.World, mother).LastBirth, town.World.Get<Citizen>(child).Born);
        }
    }
}
