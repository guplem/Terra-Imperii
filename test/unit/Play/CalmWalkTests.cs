using Terra.Play.Time;
using Terra.Sim.Core;
using Xunit;

namespace Terra.Play.Tests;

public sealed class CalmWalkTests
{
    private sealed class East(Func<Entity, long, int> millimetres) : ISystem
    {
        public void Tick(World world)
        {
            foreach (var (entity, at) in world.All<Position>())
            {
                world.Set(entity, at with { X = at.X + millimetres(entity, world.Now) });
            }
        }
    }

    private static (CalmWalk Walk, World World, Entity Walker, Entity Worker) Two(Func<long, int>? speed = null)
    {
        var world = new World(1, []);
        var (walker, worker) = (world.Create(), world.Create());
        world.Set(walker, new Position(0, 0));
        world.Set(worker, new Position(5_000, 0));
        var walk = new CalmWalk(world, [new East((entity, now) => entity == walker ? speed?.Invoke(now) ?? 100 : 0)]);
        return (walk, world, walker, worker);
    }

    [Fact]
    public void Nothing_changes_in_the_city()
    {
        var (_, world, walker, _) = Two();

        Assert.Equal(0, world.Now);
        Assert.Equal(new Position(0, 0), world.Get<Position>(walker));
    }

    [Fact]
    public void A_walker_begins_at_the_own_place_and_goes_there_and_back()
    {
        var (walk, _, walker, worker) = Two();
        Assert.Null(walk.Of(worker.Id, 0));
        Assert.Equal(0, walk.Of(walker.Id, 0)!.Value.X, 0.001f);

        List<float> places = [];
        for (var i = 0; i < 60 * 60; i++)
        {
            walk.Pass(1 / 60.0);
            places.Add(walk.Of(walker.Id, 0)!.Value.X);
        }

        // It is calm: no picture has a step that is longer than the one of a real walk.
        Assert.All(places.Zip(places.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 1f / 60));
        Assert.InRange(places.Max(), 2, 5);
        Assert.InRange(places.Skip(600).Min(), 0, 0.1f);
    }

    [Fact]
    public void A_walk_ends_where_the_person_stops()
    {
        var (walk, _, walker, _) = Two(now => now < 10 ? 100 : 0);
        var far = 0f;
        for (var i = 0; i < 3_000; i++)
        {
            walk.Pass(1 / 60.0);
            far = Math.Max(far, walk.Of(walker.Id, 0)!.Value.X);
        }
        Assert.InRange(far, 0.8f, 1.1f);
    }

    [Fact]
    public void When_the_play_begins_nobody_jumps()
    {
        var (walk, _, walker, _) = Two();
        for (var i = 0; i < 60 * 4; i++)
        {
            walk.Pass(1 / 60.0);
        }
        var ahead = walk.Of(walker.Id, 0)!.Value.X;
        walk.End();
        walk.Pass(1);

        // The person waits until the rules come to this place, and then follows them.
        Assert.Equal(ahead, walk.Of(walker.Id, 0)!.Value.X, 0.001f);
        Assert.Equal(ahead, walk.Of(walker.Id, (ahead * 10) - 1)!.Value.X, 0.001f);
        Assert.Null(walk.Of(walker.Id, (ahead * 10) + 0.1));
    }

    [Fact]
    public void After_an_order_the_person_leaves_the_calm_walk()
    {
        var (walk, _, walker, _) = Two();
        for (var i = 0; i < 60 * 4; i++)
        {
            walk.Pass(1 / 60.0);
        }
        walk.End();

        Assert.NotNull(walk.Of(walker.Id, 5, new(0.5f, 0)));
        Assert.Null(walk.Of(walker.Id, 6, new(0.5f, 0.4f)));
        Assert.Null(walk.Of(walker.Id, 7, new(0.7f, 0)));
    }

    [Fact]
    public void A_way_with_no_end_is_not_a_walk()
    {
        // A jump, such as into a building, is no way for feet.
        var (walk, _, walker, _) = Two(_ => 3_000);
        Assert.Null(walk.Of(walker.Id, 0));
    }
}
