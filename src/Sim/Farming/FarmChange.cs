using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Sim.Farming;

/// <summary>
/// A better farm takes over the field of the old one, with all that grows there. The field lies around the old farm and the new
/// house is larger. So the house stands at the nearest place that covers no plot, and the field grows with it.
/// </summary>
internal static class FarmChange
{
    /// <summary>In cells. A field of the largest size is not farther from its middle to its edge.</summary>
    private const int Search = 11;

    /// <summary>The new farm where it takes nothing of the field. With no such place, it is the usual one, and <see cref="Check"/> says no.</summary>
    /// <param name="world">The world.</param>
    /// <param name="old">The farm that goes away.</param>
    /// <param name="field">Its field.</param>
    /// <param name="usual">The new farm with the entrance of the old one.</param>
    /// <param name="city">The city that builds.</param>
    public static Building PlaceFor(World world, Entity old, Field field, Building usual, int city)
    {
        if (Check(world, old, usual, city) == Refusal.None)
        {
            return usual;
        }
        var before = world.Get<Building>(old);
        foreach (var (dc, dr) in Offsets)
        {
            var middle = before.Middle;
            middle = new(middle.X + (dc * Land.CellSize), middle.Z + (dr * Land.CellSize));
            // The door looks to the field: first the side that turns most to the old farm.
            foreach (var turn in Enumerable.Range(0, 4).OrderByDescending(turn => Toward(before.Degrees + (turn * 90), -dc, -dr)).ThenBy(turn => turn))
            {
                var place = usual.StandAt(middle, (before.Degrees + (turn * 90)) % 360);
                if (!CoversPlots(place, field) && Check(world, old, place, city) == Refusal.None)
                {
                    return place;
                }
            }
        }
        return usual;
    }

    // The nearest first. All cities look in the same order.
    private static readonly (int Dc, int Dr)[] Offsets =
        [.. Enumerable.Range(-Search, (2 * Search) + 1).SelectMany(dc => Enumerable.Range(-Search, (2 * Search) + 1).Select(dr => (dc, dr))).OrderBy(at => (at.dc * at.dc) + (at.dr * at.dr))];

    // The front looks to the south with 0 degrees, and to the west with 90. A small lean does not count.
    private static int Toward(int degrees, int dc, int dr) => ((degrees + 45) / 90 % 4) switch
    {
        0 => dr,
        1 => -dc,
        2 => -dr,
        _ => dc,
    };

    /// <summary>Says if this farm can take over the field.</summary>
    public static Refusal Check(World world, Entity old, Building next, int city)
    {
        if (!world.TryGet<Field>(old, out var field) || world.Get<Building>(old).Kind.Gathers != next.Kind.Gathers)
        {
            return Refusal.WrongPlace;
        }
        if (field.Cells.Count > next.Kind.MostPlots)
        {
            return Refusal.TooLarge;
        }
        var refusal = Placement.Check(world, next, city, old);
        return refusal != Refusal.None ? refusal
            // The goods of the old farm lie before its door.
            : CoversPlots(next, field) || next.Covers(world.Get<Building>(old).Entrance) ? Refusal.SomethingInTheWay
            : field.Cells.Any(cell => Farms.IsTooFar(next, cell)) ? Refusal.TooFarFromTheFarm
            : Refusal.None;
    }

    private static bool CoversPlots(Building farm, Field field) => field.Cells.Any(cell => farm.Covers(cell) || cell == farm.Entrance);

    /// <summary>The site of the new farm gets the field with all that grows there, and more plots around it.</summary>
    public static void HandOver(World world, Entity site, CellList cells, IReadOnlyList<Plot> plots, int city)
    {
        var farm = world.Get<Building>(site);
        Farms.AddField(world, site, Farms.Suggest(world, farm, farm.Kind.MostPlots, city: city, before: cells));
        var field = world.Get<Field>(site);
        for (var i = 0; i < plots.Count; i++)
        {
            world.Set(field.Plot(i), plots[i] with { Farm = site.Id });
        }
    }
}
