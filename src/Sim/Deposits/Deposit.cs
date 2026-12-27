using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Deposits;

/// <summary>
/// What is left of the material in one zone of the land. The land itself knows the form of the zone and how rich each
/// place in it is.
/// </summary>
/// <param name="Zone">The number of the zone on the land, from 1 on.</param>
/// <param name="Good">What people dig there.</param>
/// <param name="Left">The units that nobody took yet.</param>
/// <param name="Whole">The units at the start of the game.</param>
/// <param name="Heart">The richest place.</param>
public sealed record Deposit(int Zone, Good Good, int Left, int Whole, Position Heart)
{
    /// <summary>The city should look for another place. The notice comes here too.</summary>
    public bool IsLow => Left * 5L <= Whole;

    /// <summary>In percent, and never 0 while something is left.</summary>
    public int Share => Left == 0 ? 0 : (int)Math.Clamp(Left * 100L / Whole, 1, 100);
}

/// <summary>How much of each material the land has. Somebody chooses it before the game.</summary>
public enum Materials : byte
{
    /// <summary>A small zone is enough for a village for many years, and a large one for most of a long game.</summary>
    Plenty,

    /// <summary>No zone gets empty.</summary>
    Endless,

    /// <summary>An eighth of the usual amount, so the cities soon want the same places.</summary>
    Scarce,
}
