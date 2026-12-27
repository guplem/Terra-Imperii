namespace Terra.Sim.Buildings;

/// <summary>
/// How a building leaves the grid of the cells. A building without it looks straight to one of the four sides.
/// </summary>
/// <param name="Degrees">From 1 to 89, on top of the side of its front. South goes to west, and west to north.</param>
/// <param name="East">From the middle that it has on the grid to its true middle, in millimetres.</param>
/// <param name="South">The same to the south.</param>
public sealed record Slant(int Degrees, int East, int South)
{
    /// <summary>The next place on the grid is never farther than this.</summary>
    internal const int Farthest = Terrain.Land.CellSize / 2;

    /// <summary>An order from another computer can have any numbers.</summary>
    internal bool IsWell => Degrees is > 0 and < 90 && Math.Abs((long)East) <= Farthest && Math.Abs((long)South) <= Farthest;
}
