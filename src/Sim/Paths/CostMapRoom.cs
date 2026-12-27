using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>What the land itself costs, and the room that wheels need beside walls and trees.</summary>
internal sealed partial class CostMap
{
    // Beside a wall or a tree, a long cart would touch it in a turn. So the wheels come there only to load, or on a road.
    private const int Tight = 28;

    /// <summary>The cost for the speed. The ground beside a wall is no slower, only a worse way.</summary>
    public int Ease(int cell) => _travel == Travel.Wheels && _cost[cell] == Tight && _land[cell] > 0 ? Math.Min(Tight, (int)_land[cell]) : this[cell];

    private void KeepAir(World world, byte[] next, Entity without)
    {
        void Around(int left, int top, int right, int bottom, int air = 1)
        {
            for (var r = Math.Max(0, top - air); r <= Math.Min(Height - (2 * Ring) - 1, bottom + air); r++)
            {
                for (var c = Math.Max(0, left - air); c <= Math.Min(Width - (2 * Ring) - 1, right + air); c++)
                {
                    ref var cost = ref next[((r + Ring) * Width) + c + Ring];
                    if (cost is > Road and < Tight)
                    {
                        cost = Tight;
                    }
                }
            }
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            // The hand carts and some goods stand beside a store, so a long cart comes straight to its door.
            if (entity != without && !building.Kind.Open && Construction.IsClear(world, entity))
            {
                var box = building.Bounds;
                Around(box.Column, box.Row, box.Column + box.Columns - 1, box.Row + box.Rows - 1, building.Role == Role.Store ? 2 : 1);
            }
        }
        foreach (var (tree, _) in world.All<Tree>())
        {
            var at = Cell.Of(world.Get<Position>(tree));
            Around(at.C, at.R, at.C, at.R);
        }
    }

    private static byte LandCost(Land land, int c, int r, Travel travel)
    {
        if (land.StepCost(c, r) == 0)
        {
            return 0;
        }
        var low = int.MaxValue;
        var high = int.MinValue;
        var wet = false;
        for (var i = 0; i < 4; i++)
        {
            var (column, row) = (c + (i % 2), r + (i / 2));
            var height = land.CornerHeight(column, row);
            var water = land.CornerWater(column, row);
            low = Math.Min(low, height);
            high = Math.Max(high, height);
            wet |= water != Land.NoWater && water > height;
        }
        if (travel == Travel.Wheels)
        {
            return wet || high - low > SteepestRoll ? (byte)0 : (byte)Math.Min(Highest, Rolling + ((high - low) * 20 / Land.CellSize));
        }
        // Each 10% of slope makes the walk one tenth slower.
        return (byte)Math.Min(Highest, (wet ? Ford : Flat) + ((high - low) * 10 / Land.CellSize));
    }
}
