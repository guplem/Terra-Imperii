namespace Terra.Sim.Terrain.Generation;

/// <summary>The walk from one place to each cell, in millimetres.</summary>
internal sealed class Walks
{
    // A diagonal step is 7/5 of a straight one.
    private const int Straight = 5;
    private const int Diagonal = 7;

    private readonly Land _land;
    private readonly int[] _cost;

    public Walks(Land land, int x, int z)
    {
        _land = land;
        _cost = [.. Enumerable.Repeat(int.MaxValue, land.Columns * land.Rows)];
        var open = new PriorityQueue<int, int>();
        void Visit(int c, int r, int cost)
        {
            if (land.StepCost(c, r) > 0 && cost < _cost[(r * land.Columns) + c])
            {
                _cost[(r * land.Columns) + c] = cost;
                open.Enqueue((r * land.Columns) + c, cost);
            }
        }
        Visit(x / Land.CellSize, z / Land.CellSize, 0);
        while (open.TryDequeue(out var cell, out var cost))
        {
            if (cost > _cost[cell])
            {
                continue;
            }
            var (c, r) = (cell % land.Columns, cell / land.Columns);
            for (var i = 0; i < 9; i++)
            {
                var (dc, dr) = ((i % 3) - 1, (i / 3) - 1);
                if ((dc != 0 || dr != 0) && land.StepCost(c + dc, r) > 0 && land.StepCost(c, r + dr) > 0)
                {
                    Visit(c + dc, r + dr, cost + (dc == 0 || dr == 0 ? Straight : Diagonal));
                }
            }
        }
    }

    /// <summary>The walk to the cell of this place, or null when nobody can come there.</summary>
    public int? To(int x, int z)
    {
        var (c, r) = (x / Land.CellSize, z / Land.CellSize);
        return c < _land.Columns && r < _land.Rows && _cost[(r * _land.Columns) + c] is var cost && cost != int.MaxValue
            ? cost * (Land.CellSize / Straight)
            : null;
    }
}
