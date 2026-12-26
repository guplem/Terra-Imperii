using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Words;

/// <summary>Says where the water of a field comes from, and what to do when it is not enough.</summary>
public static class WaterWords
{
    /// <summary>One sentence for a field, also for one that the player only plans.</summary>
    public static string OfField(World world, Texts texts, IReadOnlyList<Cell> cells) => texts[$"water.{Key(world, cells)}"];

    /// <summary>The same in at most four words, and whether the plants have enough.</summary>
    public static (string Text, bool IsGood) Brief(World world, Texts texts, IReadOnlyList<Cell> cells) =>
        Key(world, cells) is var key && key is "rain" or "river" or "canal" ? (texts["water.enough.brief"], true) : (texts[$"water.{key}.brief"], false);

    private static string Key(World world, IReadOnlyList<Cell> cells)
    {
        var (climate, year) = (Climate.Of(world), world.Now / Calendar.TicksPerYear);
        if (cells.Count == 0 || climate.Supply(0, year) >= Climate.Good)
        {
            return "rain";
        }
        var (land, canals) = (world.All<Land>()[0].Component, WaterPlaces.Canals(world));
        var best = cells.Select(cell => WaterPlaces.Best(land, canals, cell)).ToArray();
        var water = best.Sum(place => place?.Water ?? 0) / cells.Count;
        return climate.UsualSupply(water) < Climate.Poor ? "little"
            : climate.IsDry(year) && climate.Supply(water, year) < Climate.Good ? "dry-year"
            : climate.UsualSupply(water) < Climate.Good ? "some"
            : 2 * best.Count(place => place?.Type == WaterPlaceType.Canal) > cells.Count ? "canal"
            : "river";
    }
}
