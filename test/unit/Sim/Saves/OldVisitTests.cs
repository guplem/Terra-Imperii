using Terra.Sim.Core;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 41, a visit did not know what it gave, because each temple gave the same. Nobody loses a joy by opening the save.
public sealed class OldVisitTests
{
    [Theory]
    [InlineData(MoodCause.Temple, 15)]
    [InlineData(MoodCause.Market, 10)]
    [InlineData(MoodCause.Feast, 8)]
    public void An_old_visit_keeps_its_joy(MoodCause cause, int joy)
    {
        var world = World.Restore([], 100, 1, 1, []);
        SaveTests.Put(world, new Joys(new JoyList([new(cause, 50, 20, 99)])));
        var saved = SavedWorld.Of(SaveFile.Payload(world));
        saved.DropField(typeof(Joy).FullName!, nameof(Joy.Most));
        SaveSteps.All[40 - 1](saved);
        Assert.Equal(joy, Joys.Value(saved.Build([]).All<Joys>().Single().Component.Visits.Items.Single(), 100));
    }
}
