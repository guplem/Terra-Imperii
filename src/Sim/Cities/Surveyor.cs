using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Cities;

/// <summary>
/// A mayor plans with what the city knows. This says for one look of the mayor if the work can begin at a place, and it
/// sends somebody to look first when nobody saw the place for a long time.
/// </summary>
internal sealed class Surveyor(World world, int city)
{
    /// <summary>After so many orders that failed, the mayor waits for the next time.</summary>
    public const int MostTries = 3;

    private readonly List<Building> _refused = [];

    /// <summary>In this look, somebody goes to see the best place.</summary>
    public bool IsLooking { get; private set; }

    /// <summary>
    /// The work can begin there now. If not, either the order would fail, and then <see cref="IsRefused"/> knows the place, or
    /// somebody looks at it first, if somebody can go. The other work goes on until then.
    /// </summary>
    public bool CanBegin(Building place, Order order)
    {
        if (Scouts.IsLooking(world, city, place.Entrance.Center))
        {
            IsLooking = true;
            return false;
        }
        // Only one person looks at a time. Another place that nobody saw waits too, or the work begins there blind.
        if (IsLooking && !Scouts.IsFresh(world, city, place.Entrance.Center))
        {
            return false;
        }
        // A player also hears it when an order fails because of a thing that nobody saw, and then takes another place.
        if (!Vision.Of(world).IsAbsolute && !IsPossible(place, order))
        {
            _refused.Add(place);
            return false;
        }
        return true;
    }

    /// <summary>An order for this place, or for a part of it, failed.</summary>
    public bool IsRefused(Building place) => _refused.Any(other => Placement.Overlap(place, other));

    /// <summary>
    /// A canal to a dry field, or null. The field waits for no scout: its way to the river is near the own homes. When
    /// something hidden is in the way, the order would fail, and so the mayor hears of it and goes around.
    /// </summary>
    public CellList? Canal(Func<Cell, bool> isFree)
    {
        var way = CanalRoute.ToDryFields(world, city, isFree, asKnown: true).FirstOrDefault(way => Canals.Check(world, way, city, asKnown: true) == Refusal.None);
        return way == null || Vision.Of(world).IsAbsolute || IsPossible(way) ? way
            : CanalRoute.ToDryFields(world, city, isFree).FirstOrDefault(IsPossible);
    }

    private bool IsPossible(CellList way) => Canals.Check(world, way, city) == Refusal.None;

    private bool IsPossible(Building place, Order order) => Placement.Check(world, place, city) == Refusal.None
        && (order is not PlaceFarm farm || Farms.Check(world, place, farm.Field, city) == Refusal.None);
}
