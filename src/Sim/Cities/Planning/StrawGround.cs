using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// The high grass and the reeds that the city knows near its middle. Nobody makes straw, and a building destroys the grass below it for
/// ever. So a city builds beside the grass, and it never takes the last of it.
/// </summary>
internal sealed class StrawGround(World world, int city, Territory territory)
{
    /// <summary>The gatherers of a camp go so far. In cells.</summary>
    private const int Near = Foraging.Farthest / CostMap.Flat;

    /// <summary>The people of a site that waits for straw go so far for it.</summary>
    private const int Far = 120;

    /// <summary>So many tufts stay. In a day they give the straw for four huts.</summary>
    private const int Least = 6;

    /// <summary>A tuft is worth a walk of so many cells.</summary>
    private const int Tuft = 6;

    private readonly Lazy<Dictionary<Cell, bool>> _grass = new(() => Known(world, city, territory, Near).Distinct().ToDictionary(cell => cell, _ => true));

    /// <summary>The land still gives straw.</summary>
    public bool IsLeft => _grass.Value.Count > 0 || Known(world, city, territory, Far).Any();

    /// <summary>The walk that the lost grass counts for.</summary>
    public int Worth(IEnumerable<Cell> cells) => Tuft * Lost(cells);

    /// <summary>Enough grass stays when this ground is gone.</summary>
    public bool Keeps(IEnumerable<Cell> cells) => Lost(cells) is var lost && (lost == 0 || _grass.Value.Count - lost >= Least);

    private int Lost(IEnumerable<Cell> cells) => cells.Count(_grass.Value.ContainsKey);

    private static IEnumerable<Cell> Known(World world, int city, Territory territory, int range)
    {
        var middle = Cell.Of(Ownership.Middle(world, city));
        return world.All<Wild>().Where(item => item.Component.Kind.Good == Good.Straw).Select(item => Cell.Of(world.Get<Position>(item.Entity)))
            .Where(cell => Math.Max(Math.Abs(cell.C - middle.C), Math.Abs(cell.R - middle.R)) <= range
                && !Sights.IsUnknown(world, city, cell) && (territory.At(world, cell) is not { } holder || holder == city));
    }
}
