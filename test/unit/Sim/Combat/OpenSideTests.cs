using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Combat;

// A person whom the player leads fights at an open building. The rules are the same for both sides.
public sealed class OpenSideTests
{
    private static Building Found(Arena arena, BuildingType type, int? degrees) => arena.World.Get<Building>(
        Construction.Found(arena.World, new(type, 25, 25, 0) { Slant = degrees is { } angle ? new(angle, 0, 0) : null }, true));

    // One stands in the left side of the shelter and one before it, or a woven screen is between them.
    [Theory]
    [InlineData(null, -4_300, 0, -5_600, 0, true)]
    [InlineData(30, -4_300, 0, -5_600, 0, true)]
    [InlineData(null, 0, -2_600, 0, -3_900, false)]
    [InlineData(30, 0, -2_600, 0, -3_900, false)]
    public void A_blow_goes_through_the_open_side_in_both_directions(int? degrees, int x, int z, int farX, int farZ, bool isOpen)
    {
        var arena = new Arena();
        var walls = Found(arena, BuildingType.Shelter, degrees).Walls;
        var (inside, outside) = (walls.Out(x, z), walls.Out(farX, farZ));
        var me = arena.Puppet(inside.X, inside.Z, 0, Good.Sword);
        var foe = arena.Person(outside.X, outside.Z, arena.Them, Good.Sword);
        Assert.Equal(isOpen, arena.Hit(me, foe) > 0);
        arena.World.Set(foe, outside);
        arena.World.Set(me, inside);
        arena.World.Remove<Doing>(foe);
        Assert.Equal(isOpen, arena.Hit(foe, me) > 0);
        Assert.Equal(isOpen, CombatSystem.CanFly(arena.World, inside, outside, isLed: true));
        Assert.Equal(isOpen, CombatSystem.CanFly(arena.World, outside, inside, isLed: true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(30)]
    public void A_soldier_comes_to_a_led_person_below_an_open_roof(int? degrees)
    {
        var arena = new Arena();
        var walls = Found(arena, BuildingType.Shelter, degrees).Walls;
        foreach (var (x, z) in ((int, int)[])[(0, 0), (3_000, -1_500), (-3_500, 3_000)])
        {
            var (place, far) = (walls.Out(x, z), walls.Out(-9_000, -6_000));
            var me = arena.Puppet(place.X, place.Z, 0, Good.Sword);
            var foe = arena.Person(far.X, far.Z, arena.Them, Good.Spear, practice: 3_000);
            arena.Duty(foe, DutyKind.Attack, me.Id, new([]), arena.Them);
            for (var i = 0; i < 600 && arena.Health(me) == 1_000; i++)
            {
                arena.Town.Run(1);
            }
            Assert.True(arena.Health(me) < 1_000, $"{x},{z}: the soldier stays at {walls.Into(arena.World.Get<Position>(foe))}");
            arena.World.Destroy(foe);
            arena.World.Destroy(me);
        }
    }

    [Fact]
    public void Only_real_walls_hide_a_led_person()
    {
        var arena = new Arena();
        var house = Found(arena, BuildingType.BrickHouse, null);
        var me = arena.Puppet(0, 0);
        Assert.True(FightSystem.IsIndoors(arena.World, me, house.Middle));
        Assert.False(FightSystem.IsIndoors(arena.World, me, house.Walls.Out(0, -house.Walls.HalfDeep + 200)));
        var other = new Arena();
        var shelter = Found(other, BuildingType.Shelter, null);
        var led = other.Puppet(0, 0);
        for (var i = 0; i < 20 * 16; i++)
        {
            var place = shelter.Walls.Out(-4_750 + (i % 20 * 500), -3_750 + (i / 20 * 500));
            Assert.False(FightSystem.IsIndoors(other.World, led, place), $"{shelter.Walls.Into(place)}");
        }

        // Who only works there has the rule of before.
        Assert.True(FightSystem.IsIndoors(other.World, other.Person(0, 0), shelter.Middle));
    }

    // Many enemies press from the front along the back wall of a house.
    [Fact]
    public void An_enemy_pushes_nobody_through_a_wall()
    {
        var arena = new Arena();
        var house = Found(arena, BuildingType.BrickHouse, null);
        var (walls, boxes, ways) = (house.Walls, Solids.Of(house), new Ways());
        var me = arena.Puppet(0, 0, 0, Good.Sword);
        var foe = arena.Person(0, 0, arena.Them, Good.Sword);
        for (var i = 0; i < 300; i++)
        {
            arena.World.Set(foe, walls.Out(-3_000 + (i * 20), -3_900 + (i % 7 * 60)));
            var at = walls.Out(-4_500, -3_650);
            for (var step = 0; step < 45; step++)
            {
                at = Stride.Slide(arena.World, ways, me, at, new(at.X + 230, at.Z + 60));
                Assert.All(boxes, box => Assert.True(box.Far(walls.Into(at)) >= Solids.Air - 5, $"{i}: {at}"));
            }
        }
    }
}
