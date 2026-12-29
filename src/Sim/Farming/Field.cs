using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Farming;

/// <summary>The land of a farm. It is a component of the building of the farm.</summary>
/// <param name="Cells">The cells, in any connected shape.</param>
/// <param name="FirstPlot">The number of the entity of the first cell. The other cells follow in order.</param>
public sealed record Field(CellList Cells, int FirstPlot)
{
    public Entity Plot(int index) => new(FirstPlot + index);

    /// <summary>The mean of what its plots get from the river and the canals, from 0 to 100, with no rain.</summary>
    public int Water(World world) => Cells.Count == 0 ? 0 : Enumerable.Range(0, Cells.Count).Sum(i => world.Get<Plot>(Plot(i)).Water) / Cells.Count;

    internal void Clear(World world) => Take(world);

    /// <summary>The plots go away. The answer has what grew on them, in the order of the cells.</summary>
    internal Plot[] Take(World world)
    {
        Plot[] plots = [.. Enumerable.Range(0, Cells.Count).Select(i => world.Get<Plot>(Plot(i)))];
        for (var i = 0; i < Cells.Count; i++)
        {
            world.Destroy(Plot(i));
        }
        return plots;
    }
}

public enum PlotStage : byte
{
    Bare,
    Sown,
    Sprouts,
    Tall,
    Ripe,
}

/// <summary>One cell of a field. The entity also has a <see cref="Position"/>.</summary>
/// <param name="Farm">The number of the entity of the farm.</param>
/// <param name="Fertility">From 1 to 100. Good land grows faster.</param>
/// <param name="SownAt">The tick since which it grows with this water, or -1 for bare ground.</param>
public sealed record Plot(int Farm, int Fertility, long SownAt)
{
    /// <summary>A crop on the best land is ripe after this time.</summary>
    private const int BestGrowth = Calendar.TicksPerDay * 3 / 4;
    private const int Grown = 1000;

    /// <summary>The water from the river and the canals near it, from 0 to 100. The rain comes on top.</summary>
    public int Water { get; init; } = Climate.Enough;

    /// <summary>What was already grown at <see cref="SownAt"/>, when the water changed after the seeds.</summary>
    public int Kept { get; init; }

    /// <summary>What a harvest here gives.</summary>
    public Good Crop(World world) => world.Get<Building>(new(Farm)).Kind.Gathers;

    public bool IsBare => SownAt < 0;

    public Plot Sow(long now) => this with { SownAt = now, Kept = 0 };

    public Plot Clear() => this with { SownAt = -1, Kept = 0 };

    /// <summary>New water changes only how the plants grow from now on.</summary>
    public Plot WithWater(int water, long now, Climate climate) =>
        this with { Water = water, Kept = Growth(now, climate), SownAt = IsBare ? SownAt : now };

    public int Growth(World world) => Growth(world.Now, Climate.Of(world));

    /// <summary>
    /// From 0 to 1000. Nothing grows in winter, and a season with half of the water gives half of the growth. It is a rule
    /// of the clock, so a growing field costs nothing.
    /// </summary>
    public int Growth(long now, Climate climate)
    {
        if (IsBare)
        {
            return 0;
        }
        var growth = (long)Kept;
        var wetTicks = 0L;
        for (var from = SownAt; from < now && growth < Grown;)
        {
            var to = Math.Min(now, ((from / Calendar.TicksPerDay) + 1) * Calendar.TicksPerDay);
            if (!Clock.IsWinter(from))
            {
                wetTicks += (to - from) * climate.Supply(Water, from / Calendar.TicksPerYear, Clock.SeasonOf(from));
                growth = Kept + (wetTicks * 10 * Fertility / (BestGrowth * Climate.Enough));
            }
            from = to;
        }
        return (int)Math.Min(Grown, growth);
    }

    public PlotStage Stage(World world) => Stage(world.Now, Climate.Of(world));

    public PlotStage Stage(long now, Climate climate) => IsBare ? PlotStage.Bare : Growth(now, climate) switch
    {
        < 150 => PlotStage.Sown,
        < 500 => PlotStage.Sprouts,
        < Grown => PlotStage.Tall,
        _ => PlotStage.Ripe,
    };
}
