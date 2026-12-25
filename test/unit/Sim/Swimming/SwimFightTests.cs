using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Combat;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Swimming;

// Nobody fights in deep water, but the water protects nobody.
public sealed class SwimFightTests
{
    private const int Ford = 150;
    private const int Row = 41_000;

    private static Arena WithRiver() =>
        new(true, 180, (c, r) => c is >= 30 and <= 33 && r is < Ford or > Ford + 4 ? Ground.River : Ground.Grass);

    private static bool IsDeep(Arena arena, Entity person) => SwimRules.IsInDeepWater(arena.World, arena.World.Get<Position>(person));

    [Theory]
    [InlineData(Good.Sling, 80_000)]
    [InlineData(Good.Spear, 69_000)]
    public void A_soldier_who_swims_to_an_enemy_leaves_the_water_first(Good weapon, int at)
    {
        var arena = WithRiver();
        var me = arena.Person(40_000, Row, 0, weapon, practice: 3_000);
        var foe = arena.Puppet(at, Row, arena.Them);
        arena.Duty(me, DutyKind.Defend, 0, Arena.Point(at / Land.CellSize, Row / Land.CellSize));
        var swam = 0;
        for (var i = 0; i < 1_500 && arena.Health(foe) == Needs(arena, foe); i++)
        {
            arena.Town.Run(1);
            swam += IsDeep(arena, me) ? 1 : 0;
        }
        Assert.InRange(swam, 1, 300);
        Assert.False(IsDeep(arena, me));
        Assert.True(arena.Health(foe) < 1_000);
    }

    private static int Needs(Arena arena, Entity person) => arena.World.Has<Citizen>(person) ? 1_000 : -1;

    [Theory]
    [InlineData(Good.Sling, 31, true)]
    [InlineData(Good.Spear, 33, true)]
    [InlineData(Good.Sword, 31, false)]
    public void A_soldier_on_the_bank_attacks_a_swimmer_in_reach_and_waits_for_the_others(Good weapon, int column, bool hits)
    {
        var arena = WithRiver();
        var me = arena.Person(76_000, Row, 0, weapon, practice: 3_000);
        var foe = arena.Puppet((column * Land.CellSize) + 1_000, Row, arena.Them);
        arena.Duty(me, DutyKind.Defend, 0, Arena.Point(37, Row / Land.CellSize));
        for (var i = 0; i < 800; i++)
        {
            arena.Town.Run(1);
            Assert.False(IsDeep(arena, me));
        }
        Assert.Equal(hits, arena.Health(foe) < 1_000);

        // The soldier waits at the water, and not at the old place.
        Assert.InRange(arena.World.Get<Position>(me).X, 67_000, hits ? 77_000 : 70_000);
    }

    // A shield pulls the body down, so the soldier waits on the own side.
    [Theory]
    [InlineData(Good.None, true)]
    [InlineData(Good.Shield, false)]
    public void An_order_leads_a_soldier_over_a_river_with_no_ford(Good shield, bool swims)
    {
        var arena = new Arena(true, 180, (c, _) => c is >= 30 and <= 33 ? Ground.River : Ground.Grass);
        var me = arena.Person(50_000, Row, 0, Good.Spear, shield, practice: 3_000);
        arena.Duty(me, DutyKind.Advance, 0, Arena.Point(40, Row / Land.CellSize));
        arena.Town.Run(1_200);
        Assert.Equal(swims, arena.World.Get<Position>(me).X > 68_000);
        Assert.False(IsDeep(arena, me));
    }
}
