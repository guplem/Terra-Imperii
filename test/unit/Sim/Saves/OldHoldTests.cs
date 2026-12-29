using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Saves;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 43, a job of the player had two forms: until something urgent, and always. Both have the pin now.
public sealed class OldHoldTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, true)]
    [InlineData(1, 1, true)]
    [InlineData(0, 1, true)]
    public void Whom_the_player_sent_or_locked_has_the_pin(long byOrder, long wasLocked, bool isFixed)
    {
        var town = new SmallTown();
        var (person, camp) = (town.Person(20, 20), town.Building(BuildingType.WoodCamp, 30, 30));
        town.World.Set(person, new Job(camp.Id));
        LifeBook.Married(town.World, person, town.Person(21, 20));

        var saved = SavedWorld.Of(SaveFile.Payload(town.World));
        saved.DropField(typeof(Job).FullName!, nameof(Job.IsFixed));
        saved.AddField(typeof(Job).FullName!, "ByOrder", _ => byOrder);
        saved.AddField(typeof(Job).FullName!, "IsFixed", _ => wasLocked);
        saved.AddField(typeof(LifeLine).FullName!, "Place", _ => null);

        // The wedding stands for a call here, so the step must take it out of the life.
        saved.RenameValue(typeof(LifeEvent).FullName!, nameof(LifeEvent.Married), "Called");
        SaveSteps.All[43 - 2](saved);
        var opened = saved.Build([]);
        Assert.Equal(new Job(camp.Id, isFixed), opened.Get<Job>(person));
        Assert.Empty(Life.Of(opened, person).Lines);
    }
}
