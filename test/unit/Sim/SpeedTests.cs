using System.Diagnostics;
using System.Reflection;
using Terra.Measure;
using Terra.Sim.Core;
using Xunit;

namespace Terra.Sim.Tests;

// The clock of a test machine says nothing, because other tests run at the same time. The new memory of a tick is the
// same everywhere, and it grows with each list and each search that a rule makes again.
public sealed class SpeedTests
{
    private const int WarmUp = 60;
    private const int Ticks = 240;

    /// <summary>A tick needed 120,000 when this test was new, and 290,000 before the work on the memory. Each new good makes each stock longer. These ticks are a
    /// spring morning, when homes that want the logs of a longer winter ask for more work. A whole day needs as much as before (226 kB and 223 kB).</summary>
    private const int MostBytes = 255_000;

    [Fact, Trait("Time", "Long")]
    public void A_tick_of_a_grown_city_makes_little_new_memory()
    {
        var world = GrownCity.Create(300);
        World? screen = null;
        var before = 0L;
        for (var i = 0; i < WarmUp + Ticks; i++)
        {
            before = i == WarmUp ? GC.GetAllocatedBytesForCurrentThread() : before;
            world.Tick();
            // The game makes a copy after each tick, and the next change pays for it.
            screen = world.Copy([]);
        }
        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / Ticks;
        Assert.NotNull(screen);
        Assert.True(bytes < MostBytes, $"{bytes} bytes in a tick. `bun run measure-rules` shows which system makes them.");
    }

    // Without the optimizer, the tests of the rules need five times as long, and the checks on GitHub reach their limit.
    [Fact]
    public void The_tests_play_with_code_as_fast_as_that_of_the_game() =>
        Assert.All(
            (Assembly[])[typeof(World).Assembly, typeof(SpeedTests).Assembly],
            code => Assert.False(code.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled ?? false, $"{code.GetName().Name} is slow."));
}
