using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Play.Selections;

/// <summary>What lies flat in a cell, so that the player can click it.</summary>
/// <param name="Top">The thing that the player sees.</param>
/// <param name="Below">The canal under a bridge, or 0.</param>
public readonly record struct FlatPlace(int Top, int Below)
{
    /// <summary>The roads, the canals, the bridges and the fields of a world, for each cell.</summary>
    public static Dictionary<Cell, FlatPlace> All(World world)
    {
        var places = new Dictionary<Cell, FlatPlace>();
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Open)
            {
                foreach (var cell in building.Cells())
                {
                    var other = places.GetValueOrDefault(cell).Top;

                    // A road over a canal is a bridge. It does not matter which of them came first.
                    places[cell] = building.Role == Role.Canal && other != 0 ? new(other, entity.Id) : new(entity.Id, other);
                }
            }
            if (world.TryGet<Field>(entity, out var field))
            {
                foreach (var cell in field.Cells)
                {
                    places[cell] = new(entity.Id, 0);
                }
            }
        }
        return places;
    }
}
