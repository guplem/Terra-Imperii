using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Trails;

/// <summary>
/// How much the feet of the people wore the grass. It is a component of the land. Only the ground where somebody walked
/// has a patch, so a wild map costs nothing. It never makes a walk faster. The computer cities read it to find the places of roads and buildings.
/// </summary>
/// <param name="Patches">In the order of their numbers.</param>
public sealed record WornGround(WornPatch[] Patches)
{
    /// <summary>The wear of bare earth. More feet change nothing.</summary>
    public const int Most = 1000;

    public static WornGround None { get; } = new([]);

    public static WornGround Of(World world) => world.All<WornGround>() is [var item, ..] ? item.Component : None;

    /// <summary>From 0 for fresh grass to <see cref="Most"/>.</summary>
    public int At(Cell cell) =>
        Patches.FirstOrDefault(patch => patch.Number == WornPatch.NumberOf(cell))?.Wear[WornPatch.PlaceOf(cell)] ?? 0;

    // The text of a list is only the name of its type, so two different lands would have the same hash.
    public override string ToString()
    {
        var hash = 0xCBF29CE484222325;
        foreach (var patch in Patches)
        {
            hash = (hash ^ (uint)patch.Number) * 0x100000001B3;
            foreach (var wear in patch.Wear)
            {
                hash = (hash ^ (uint)wear) * 0x100000001B3;
            }
        }
        return $"WornGround {hash:X16}";
    }
}

/// <summary>A square of cells. The list never changes, because the screen and a save can read it while the rules go on.</summary>
/// <param name="Number">Which square of the map it is.</param>
/// <param name="Wear">The wear of each cell, row after row.</param>
public sealed record WornPatch(int Number, int[] Wear)
{
    /// <summary>The cells on each side.</summary>
    public const int Side = 16;

    // More than the patches on one side of the largest map.
    private const int Across = 4096;

    /// <summary>The first cell, in the north-west.</summary>
    public Cell Corner => new(Number % Across * Side, Number / Across * Side);

    public static int NumberOf(Cell cell) => (cell.R / Side * Across) + (cell.C / Side);

    public static int PlaceOf(Cell cell) => (cell.R % Side * Side) + (cell.C % Side);
}
