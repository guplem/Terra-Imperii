using System.Numerics;
using Terra.Play.Direct;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// The body on the screen and the body of the rules. Six pictures make one tick, and each order comes two ticks late.
public sealed class PuppetTests
{
    private const float Picture = 1 / 60f;

    private readonly SmallTown _town = new();
    private int _pictures;

    private Vector2 Rules(Entity me) =>
        _town.World.Get<Position>(me) is var at ? new(at!.X / 1000f, at.Z / 1000f) : default;

    private float Walk(Puppet puppet, Entity me, Vector2 way, float seconds)
    {
        var most = 0f;
        for (var i = 0; i < seconds / Picture; i++)
        {
            foreach (var act in puppet.Update(way, Picture, Rules(me)))
            {
                OrderSystem.Give(_town.World, new Perform(me.Id, act), 2);
            }
            if (++_pictures % 6 == 0)
            {
                _town.Run(1);
            }
            most = Math.Max(most, Vector2.Distance(puppet.Place, Rules(me)));
        }
        return most;
    }

    [Fact]
    public void It_obeys_in_the_first_picture_and_the_rules_come_to_the_same_place()
    {
        var me = _town.Puppet(20, 20);
        var puppet = new Puppet(_town.World, me.Id);
        var start = puppet.Place;
        Walk(puppet, me, new(1, 0), Picture);
        Assert.True(puppet.Place.X > start.X);
        Assert.Equal(start, Rules(me));
        Assert.InRange(Walk(puppet, me, Vector2.Normalize(new(1, 1)), 3), 0.2f, 1.7f);
        Walk(puppet, me, Vector2.Zero, 1.5f);
        Assert.False(puppet.IsAhead);
        Assert.Equal(puppet.Exact, _town.World.Get<Position>(me));
        Assert.InRange(Vector2.Distance(start, puppet.Place), 6f, 7.5f);
        Assert.Empty(_town.World.All<RefusedOrder>());
    }

    [Fact]
    public void It_goes_around_the_corner_of_a_house_with_the_rules_behind_it()
    {
        _town.Building(BuildingType.Store, 30, 30, 2);
        var me = _town.Puppet(29, 37);
        var puppet = new Puppet(_town.World, me.Id);
        Walk(puppet, me, new(1, -0.2f), 7);
        Walk(puppet, me, new(0.1f, -1), 8);
        Walk(puppet, me, Vector2.Zero, 2);
        Assert.False(puppet.IsAhead);
        Assert.Equal(puppet.Exact, _town.World.Get<Position>(me));
        Assert.True(puppet.Place.Y < 60, $"{puppet.Place}");
    }

    // A player who tries each way beside the walls. The body on the screen almost never slides back, and then only a little. Without
    // the look at the corner, it did so in almost half of the walks.
    [Theory]
    [InlineData(BuildingType.BrickHouse)]
    [InlineData(BuildingType.TimberHouse)]
    [InlineData(BuildingType.Market)]
    public void It_almost_never_slides_back_at_a_corner(BuildingType type)
    {
        var building = _town.World.Get<Building>(_town.Building(type, 28, 28));
        var random = new Random(3);
        var me = _town.Puppet(20, 20);
        var back = new List<float>();
        for (var leg = 0; leg < 60; leg++)
        {
            if (leg % 6 == 0)
            {
                _town.Run(5);
                _town.World.Remove<Doing>(me);
                _town.World.Set(me, new Position(building.Middle.X + ((leg % 4) - 2) * 500, building.Middle.Z + 6_000));
            }
            var puppet = new Puppet(_town.World, me.Id);
            var angle = random.Next(16) * MathF.PI / 8;
            Vector2[] ways = [new(MathF.Cos(angle), MathF.Sin(angle)), new(0, -1), new(MathF.Sin(angle), MathF.Cos(angle))];
            foreach (var way in ways)
            {
                for (var i = 0; i < 90; i++)
                {
                    var from = puppet.Place;
                    Walk(puppet, me, way, Picture);
                    var gone = puppet.Place - from;
                    if (!puppet.IsAhead && gone.Length() > 0.03f)
                    {
                        back.Add(gone.Length());
                        break;
                    }
                }
            }
            var end = puppet.Place;
            Walk(puppet, me, Vector2.Zero, 1.5f);
            if (Vector2.Distance(end, puppet.Place) > 0.03f)
            {
                back.Add(Vector2.Distance(end, puppet.Place));
            }
        }
        Assert.InRange(back.Count, 0, 9);
        Assert.All(back, far => Assert.True(far < 0.2f, $"{far} m"));
    }

    [Fact]
    public void An_action_can_need_a_place_and_the_body_goes_there_first()
    {
        var me = _town.Puppet(20, 20);
        var puppet = new Puppet(_town.World, me.Id);
        var goal = puppet.Place + new Vector2(0.9f, -0.7f);
        puppet.Do(new Act(Deed.Wait, 0, Good.None, 5), goal);
        Walk(puppet, me, Vector2.Zero, 0.2f);
        Assert.True(puppet.IsWaiting);
        Walk(puppet, me, Vector2.Zero, 2);
        Assert.False(puppet.IsWaiting);
        Assert.InRange(Vector2.Distance(goal, Rules(me)), 0, 0.03f);
    }

    [Fact]
    public void Late_rules_do_not_make_a_step_after_the_action()
    {
        var me = _town.Puppet(20, 20);
        var puppet = new Puppet(_town.World, me.Id);
        var (start, work) = (puppet.Place, new Act(Deed.Wait, 0, Good.None, 5));
        puppet.Do(work, start + new Vector2(1.2f, 0));

        // The rules stand still for two seconds, and then the body comes back to them.
        var orders = Enumerable.Range(0, 120).SelectMany(_ => puppet.Update(Vector2.Zero, Picture, start)).ToList();
        Assert.Equal(work, orders[^1]);
        Assert.Single(orders, work);
        Assert.Equal(start, puppet.Place);
    }

    // The steps of a fast screen are only some millimetres long, and a small step must not get lost at the trunk.
    [Theory]
    [InlineData(60)]
    [InlineData(400)]
    [InlineData(1000)]
    public void A_trunk_before_it_does_not_stop_a_player_who_goes_on(int pictures)
    {
        var tree = _town.World.Get<Position>(_town.Tree(24, 20))!;
        var trunk = new Vector2(tree.X, tree.Z) / 1000;
        for (var side = 0; side < 360; side += 24)
        {
            // From straight before the trunk, and from a little beside that.
            var way = Turned(Vector2.UnitX, side);
            var start = trunk - (Turned(way, side % 5 * 4) * 0.7f);
            var me = _town.Puppet(20, 20);
            _town.World.Set(me, new Position((int)(start.X * 1000), (int)(start.Y * 1000)));
            var puppet = new Puppet(_town.World, me.Id);
            for (var i = 0; i < 3 * pictures; i++)
            {
                foreach (var act in puppet.Update(way, 1f / pictures, Rules(me)))
                {
                    OrderSystem.Give(_town.World, new Perform(me.Id, act), 2);
                }
                if (i * World.TicksPerSecond / pictures != (i + 1) * World.TicksPerSecond / pictures)
                {
                    _town.Run(1);
                }
            }
            Assert.True(Vector2.Dot(puppet.Place - trunk, way) > 1, $"To {side}, it is at {puppet.Place - trunk}.");
            Assert.True(Vector2.Dot(Rules(me) - trunk, way) > 1, $"To {side}, the rules have it at {Rules(me) - trunk}.");
        }
    }

    // A woman at a tree shook by one millimetre for ever, because the hands of the player wanted a place behind the trunk.
    [Fact]
    public void The_hands_begin_also_when_something_stands_before_their_place()
    {
        var trunk = _town.World.Get<Position>(_town.Tree(21, 20)) is var at ? new Vector2(at!.X, at.Z) / 1000 : default;
        var me = _town.Puppet(20, 20);
        var work = new Act(Deed.Wait, 0, Good.None, 5);
        for (var side = 0; side < 360; side += 5)
        {
            for (var turn = 100; turn <= 180; turn += 20)
            {
                var (from, to) = (trunk + Turned(new(1.1f, 0), side), trunk + Turned(new(0.5f, 0), side + turn));
                _town.World.Set(me, new Position((int)(from.X * 1000), (int)(from.Y * 1000)));
                var puppet = new Puppet(_town.World, me.Id);
                puppet.Do(work, to);
                var rules = puppet.Place;
                var hasBegun = false;
                for (var picture = 0; picture < 180 && !hasBegun; picture++)
                {
                    hasBegun = puppet.Update(Vector2.Zero, Picture, rules).Contains(work);
                    rules = puppet.Place;
                }
                Assert.True(hasBegun, $"From {side} to {side + turn}, it stays at {puppet.Place - trunk}.");
            }
        }
    }

    private static Vector2 Turned(Vector2 way, float degrees) => Vector2.Transform(way, Matrix3x2.CreateRotation(degrees * MathF.PI / 180));

    [Fact]
    public void An_action_waits_for_the_rules_and_a_step_cancels_it()
    {
        var tree = _town.Tree(21, 20);
        var me = _town.Puppet(20, 20);
        var puppet = new Puppet(_town.World, me.Id);
        Walk(puppet, me, new(1, 0), 0.6f);
        puppet.Do(Act.Work(Deed.Chop, tree));
        Walk(puppet, me, Vector2.Zero, 1.5f);
        Assert.Equal(Deed.Chop, _town.World.Get<Doing>(me)!.Act.Deed);
        Assert.Empty(_town.World.All<RefusedOrder>());

        puppet.Do(Act.Drop(Good.Wood, 1));
        Assert.True(puppet.IsWaiting);
        Walk(puppet, me, new(-1, 0), 0.3f);
        Assert.False(puppet.IsWaiting);
        Assert.False(_town.World.Has<WorkDone>(me));
    }

    [Fact]
    public void It_comes_back_when_the_rules_hold_the_body()
    {
        var me = _town.Puppet(20, 20);
        var puppet = new Puppet(_town.World, me.Id);
        var start = puppet.Place;
        for (var i = 0; i < 30; i++)
        {
            puppet.Update(new(1, 0), Picture, start);
        }
        Assert.True(Vector2.Distance(puppet.Place, start) > 0.5f);
        for (var i = 0; i < 90; i++)
        {
            puppet.Update(Vector2.Zero, Picture, start);
        }
        Assert.Equal(start, puppet.Place);
    }

    [Fact]
    public void It_follows_the_rules_when_they_move_the_body()
    {
        var well = _town.Building(BuildingType.Well, 20, 20);
        var building = _town.World.Get<Building>(well)!;
        var me = _town.Puppet(building.Entrance.C, building.Entrance.R);
        var puppet = new Puppet(_town.World, me.Id);
        puppet.Do(Act.Enter(well));
        Walk(puppet, me, Vector2.Zero, 3);
        Assert.True(building.Covers(Cell.Of(puppet.Exact)));
    }
}
