using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Xunit;

namespace Terra.Sim.Tests.Transport;

public sealed class HitchTests
{
    private const int Pole = 1_400;

    // The steps until the leader can go straight, or -1 when that never happens.
    private static int Steps(Position wheels, Position from, Position to, int pace, Func<Position, bool> isFree)
    {
        for (var i = 0; i < 5_000; i++)
        {
            if (Hitch.Around(wheels, from, to, pace, Pole, isFree) is not { } next)
            {
                return i;
            }
            Assert.True(isFree(next), $"{next} is closed.");
            from = next;
        }
        return -1;
    }

    // A leader in a real game went to and fro here for a whole day.
    [Fact]
    public void Who_turns_back_beside_a_closed_cell_comes_around_the_cart() =>
        Assert.InRange(Steps(new(424_575, 394_615), new(425_975, 394_628), new(423_000, 395_000), 46, at => at.Z < 396_000), 40, 110);

    [Fact]
    public void Nobody_changes_the_side_for_ever_wherever_the_wall_is()
    {
        var wheels = new Position(100_000, 100_000);
        for (var wall = 0; wall <= Pole; wall += 35)
        {
            foreach (var (x, z) in ((int, int)[])[(1_400, 0), (1_390, 160), (1_390, -160), (1_212, 700), (1_212, -700), (700, 1_212), (0, 1_400)])
            {
                foreach (var pace in (int[])[17, 46, 200])
                {
                    foreach (var south in (int[])[-900, 0, 900])
                    {
                        // A straight wall in the south, and the corner of one.
                        bool IsOpen(Position at) => at.Z < wheels.Z + wall;
                        bool IsNoCorner(Position at) => at.Z < wheels.Z + wall || at.X < wheels.X;
                        var (from, to) = (new Position(wheels.X + x, wheels.Z + z), new Position(wheels.X - 4_000, wheels.Z + south));
                        Assert.True(Steps(wheels, from, to, pace, IsOpen) >= 0, $"{wall} {from} {to} {pace}");
                        Assert.True(Steps(wheels, from, to, pace, IsNoCorner) >= 0, $"Corner {wall} {from} {to} {pace}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Somebody_who_turns_back_walks_around_the_cart()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 6, 28);
        town.Run(1);
        var cart = Assert.Single(town.World.All<Carrier>()).Entity;
        var me = town.Puppet(8, 40);
        town.Do(me, Act.WalkTo(town.World.Get<Carrier>(cart).Poles));
        town.Do(me, Act.TakePoles(cart));
        town.Do(me, Act.WalkTo(SmallTown.At(30, 40)));
        var wheels = town.World.Get<Position>(cart);
        Assert.Equal(Refusal.None, ActionRules.Start(town.World, me, Act.WalkTo(SmallTown.At(20, 40))));
        for (var i = 0; i < 15; i++)
        {
            town.Run(1);
            Assert.True(Reach.Near(wheels, town.World.Get<Position>(cart), 300), $"The wheels moved after {i} steps, while the person turned.");
        }
        town.Until(() => !town.World.Has<Doing>(me), 400);
        Assert.Equal(SmallTown.At(20, 40), town.World.Get<Position>(me));
        Assert.True(town.World.Get<Position>(cart).X > 40_000);
    }
}
