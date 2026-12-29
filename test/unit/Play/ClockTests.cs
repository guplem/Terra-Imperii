using Terra.Play.Time;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ClockTests
{
    private sealed class East(int millimetres = 100, Action? work = null) : ISystem
    {
        public void Tick(World world)
        {
            work?.Invoke();
            foreach (var (entity, at) in world.All<Position>())
            {
                world.Set(entity, at with { X = at.X + millimetres });
            }
        }
    }

    private static (World World, Entity Walker) Walk()
    {
        var world = new World(1, []);
        var walker = world.Create();
        world.Set(walker, new Position(0, 0));
        return (world, walker);
    }

    private static float Seen(GameClock clock, Entity walker) =>
        float.Lerp(clock.Before.Get<Position>(walker).X, clock.Shown.Get<Position>(walker).X, clock.Blend);

    [Theory]
    [InlineData(1, 10)]
    [InlineData(4, 40)]
    public void A_second_has_ten_ticks_at_each_picture_rate(int speed, int ticks)
    {
        foreach (var frames in (int[])[7, 60])
        {
            var (world, _) = Walk();
            using var clock = new GameClock(world, [new East()], false) { Speed = speed };
            for (var i = 0; i < frames * 3; i++)
            {
                clock.Update(1.0 / frames);
            }
            Assert.InRange(clock.Shown.Now, (ticks * 3) - 3, ticks * 3);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 10)]
    [InlineData(4, 40)]
    public void A_loaded_game_starts_with_its_speed_or_paused(int speed, int ticks)
    {
        using var clock = new GameClock(new World(1, []), [], false, speed);
        clock.Update(1.01);
        clock.Update(9);
        Assert.Equal(speed == 0, clock.IsPaused);
        Assert.Equal(speed == 0, clock.Shown.Now == 0);
        Assert.True(clock.Shown.Now >= ticks);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void No_tick_runs_before_the_player_sees_the_city(bool hasThread)
    {
        using var clock = new GameClock(new World(1, []), [], hasThread, isHeld: true);
        clock.Update(5);
        Thread.Sleep(hasThread ? 250 : 0);
        clock.Update(5);
        Assert.Equal(0, clock.Shown.Now);
        Assert.False(clock.IsPaused);

        clock.Release();
        Assert.True(SpinWait.SpinUntil(
            () =>
            {
                clock.Update(0.1);
                return clock.Shown.Now > 0;
            },
            10_000));

        // The time under the curtain does not come back in one jump.
        Assert.InRange(clock.Shown.Now, 1, 5);
    }

    [Fact]
    public void A_walker_moves_a_little_in_each_picture()
    {
        var (world, walker) = Walk();
        using var clock = new GameClock(world, [new East()], false);
        for (var i = 0; i < 60; i++)
        {
            clock.Update(1 / 60.0);
        }
        var last = Seen(clock, walker);
        for (var i = 0; i < 60; i++)
        {
            clock.Update(1 / 60.0);
            var now = Seen(clock, walker);
            Assert.InRange(now - last, 8, 25);
            last = now;
        }
    }

    // The test holds each tick by hand, so the speed of the computer does not matter.
    [Fact]
    public void Pictures_go_on_and_never_go_back_while_a_slow_tick_runs()
    {
        var (world, walker) = Walk();
        using var turn = new SemaphoreSlim(0);
        using var clock = new GameClock(world, [new East(work: () => turn.Wait(10_000))]);
        var last = 0f;
        void Picture()
        {
            clock.Give(new FixJob(walker.Id, false));
            clock.Update(0.016);
            var place = Seen(clock, walker);
            Assert.True(place >= last);
            last = place;
        }
        for (var tick = 1; tick <= 3; tick++)
        {
            for (var i = 0; i < 20; i++)
            {
                Picture();
            }
            Assert.Equal(tick - 1, clock.Shown.Now);
            turn.Release();
            Assert.True(SpinWait.SpinUntil(
                () =>
                {
                    Picture();
                    return clock.Shown.Now == tick;
                },
                10_000));
        }
        turn.Release(1_000);
    }

    [Fact]
    public void An_order_during_a_pause_reaches_the_screen_and_no_time_passes()
    {
        var town = new SmallTown();
        using var clock = new GameClock(town.World, GameRules.Systems(), false) { IsPaused = true };
        clock.Give(new PlaceBuilding(BuildingType.Hut, 20, 20, 0));
        clock.Update(1);
        Assert.Equal(0, clock.Shown.Now);
        Assert.Single(clock.Shown.All<PendingOrder>());
        clock.IsPaused = false;
        clock.Update(1);
        Assert.Single(clock.Shown.All<Site>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_error_in_the_rules_stops_the_time_and_not_the_program(bool hasThread)
    {
        var (world, _) = Walk();
        using var clock = new GameClock(world, [new East(work: () => throw new NotSupportedException())], hasThread);
        for (var i = 0; i < 6_000 && clock.Failure is null; i++)
        {
            clock.Update(0.01);
            Thread.Sleep(hasThread ? 5 : 0);
        }
        Assert.IsType<NotSupportedException>(clock.Failure);
        Assert.False(clock.Update(1));
        Assert.Equal(0, clock.Shown.Now);
    }

    // Another computer that sends its turns when the test says so.
    private sealed class Others : ITurns
    {
        public Queue<Order[]> Turns { get; } = [];

        public List<Order> Given { get; } = [];

        public long Ticks { get; private set; }

        public void Begin(World rules)
        {
        }

        public void Give(Order order) => Given.Add(order);

        public IReadOnlyList<Order> OnTheWay(long shown) => Given;

        public IReadOnlyList<Order>? Take(World rules) => Turns.TryDequeue(out var orders) ? orders : null;

        public void Ran(World rules) => Ticks = rules.Now;

        public bool IsBehind(World rules) => Turns.Count > 4;
    }

    [Fact]
    public void A_shared_city_runs_only_the_turns_that_are_here()
    {
        var others = new Others();
        var town = new SmallTown();
        using var clock = new GameClock(town.World, GameRules.Systems(), false, 0, others);
        clock.Give(new PlaceBuilding(BuildingType.Hut, 20, 20, 0));
        clock.Update(3);
        Assert.Equal(others.Given, clock.Waiting);
        Assert.Equal(0, others.Ticks);

        // The wait does not count, so three seconds do not come back at once.
        others.Turns.Enqueue([new PlaceBuilding(BuildingType.Hut, 20, 20, 0)]);
        others.Turns.Enqueue([]);
        others.Turns.Enqueue([]);
        clock.Update(0.05);
        Assert.Equal(1, others.Ticks);
        clock.Update(0.3);
        Assert.Single(clock.Shown.All<Site>());

        // A computer that is behind does not wait for its time.
        for (var i = 0; i < 100; i++)
        {
            others.Turns.Enqueue([]);
        }
        clock.Update(0.001);
        Assert.InRange(others.Ticks, 95, 101);
    }

    [Fact]
    public void A_shared_city_waits_and_hurries_also_on_its_own_thread()
    {
        var others = new Others();
        for (var i = 0; i < 200; i++)
        {
            others.Turns.Enqueue([]);
        }
        using var clock = new GameClock(new World(1, []), [], true, 4, others) { IsPaused = true };
        Assert.False(clock.IsPaused);
        Assert.True(SpinWait.SpinUntil(() => others.Ticks == 200, 5_000));
    }
}
