using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Pastimes;
using Terra.Sim.Work;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Pastimes;

/// <summary>The wood of the feast, in the moments when it stops to be wood for the fire.</summary>
public sealed class StageFeastWoodTests
{
    // The heap goes up in flames in the middle of a tick. Who looks for wood later in the same tick does not find it any more.
    [Fact]
    public void Who_looks_for_wood_when_the_fire_begins_does_not_look_in_the_flames()
    {
        var (town, people) = StageFeastTests.Eve();
        var store = town.Building(BuildingType.Store, 44, 28);
        var site = town.Site(BuildingType.Hut, 44, 40);
        Piles.Drop(town.World, SmallTown.At(26, 32), Good.Wood, StageFeast.Logs, Ownership.FirstCity);
        Entity[] tired = [people[0], people[^1]];
        town.World.Set(tired[0], new Job(store.Id, false));
        town.World.Set(tired[1], new Job(site.Id, false));
        town.Until(
            () =>
            {
                foreach (var person in tired)
                {
                    town.World.Remove<Doing>(person);
                    town.World.Set(person, town.World.Get<Needs>(person) with { Health = 600 });
                }
                return StageRules.Reached(town.World)!.LitAt >= 0;
            },
            Calendar.TicksPerDay / 9);
        Assert.Equal(0, town.Total(Good.Wood));
    }

    // The lighter came too late with the wood. After the evening the logs are for everybody, so nobody burns them.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_lights_logs_that_are_no_more_for_the_feast(bool isLate)
    {
        var (town, people) = StageFeastTests.Eve();
        if (isLate)
        {
            // Nobody can come before the evening is over.
            foreach (var person in people)
            {
                town.World.Set(person, new Controlled());
            }
            town.WaitUntil(StageFeastTests.Start + StageFeast.Evening + 5);
        }
        var heap = Piles.Drop(town.World, SmallTown.At(26, 32), Good.Wood, StageFeast.Logs, isLate ? Ownership.FirstCity : 7);
        var feast = new StageFeast(town.World, new Ways());
        var lighter = people[0];
        town.World.Set(lighter, SmallTown.At(26, 28));
        if (!isLate)
        {
            town.WaitUntil(StageFeastTests.Start + 5);
            town.World.Set(lighter, SmallTown.At(26, 28));
        }
        feast.Step(lighter, new Visit(Deed.Celebrate, 0, 0, 20, StageRules.Reached(town.World)!.Feast));
        Assert.True(town.World.Has<Pile>(heap));
        Assert.Equal(-1, StageRules.Reached(town.World)!.LitAt);
    }
}
