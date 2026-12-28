using Terra.Play.Work;
using Terra.Sim;
using Terra.Sim.Actions;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class NapTests
{
    private static readonly Doing Sleep = new(new(Deed.Sleep, 7), 0, 200);

    [Fact]
    public void A_sleep_goes_on_through_the_empty_moment_between_two_sleeps_but_not_for_longer()
    {
        var nap = new Nap();
        Assert.Same(Sleep, nap.Follow(Sleep, 200, false));
        Assert.Same(Sleep, nap.Follow(null, 201, false));
        Assert.Null(nap.Follow(null, 204, false));
        Assert.Null(nap.Follow(null, 205, false));
    }

    [Fact]
    public void A_person_who_walks_or_does_another_thing_is_awake()
    {
        var nap = new Nap();
        nap.Follow(Sleep, 200, false);
        Assert.Null(nap.Follow(null, 201, true));
        Assert.Null(nap.Follow(null, 201, false));

        var fire = new Doing(new(Deed.Kindle, 7), 201, 231);
        nap.Follow(Sleep, 200, false);
        Assert.Same(fire, nap.Follow(fire, 201, false));
        Assert.Null(nap.Follow(null, 202, false));
    }

    [Fact, Trait("Time", "Long")]
    public void In_a_real_village_nobody_gets_up_between_two_sleeps()
    {
        var world = NewGame.Create(GameChoices.Land(12), GameRules.Systems());
        var naps = new Dictionary<int, (Nap Nap, bool Slept)>();
        var (ups, empty) = (0, 0);
        for (var i = 0; i < Clock.NightStart + 2_000; i++)
        {
            world.Tick();
            foreach (var item in world.All<Resident>())
            {
                var (nap, slept) = naps.GetValueOrDefault(item.Entity.Id, (new Nap(), false));
                world.TryGet<Doing>(item.Entity, out var doing);
                var isAsleep = nap.Follow(doing, world.Now, false) is { Act.Deed: Deed.Sleep };
                ups += slept && !isAsleep && doing is null ? 1 : 0;
                empty += isAsleep && doing is null ? 1 : 0;
                naps[item.Entity.Id] = (nap, isAsleep);
            }
        }
        Assert.True(empty > 10, $"Only {empty} empty moments, so the test looks at nothing.");
        Assert.Equal(0, ups);
    }
}
