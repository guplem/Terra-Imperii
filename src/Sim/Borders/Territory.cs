using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Borders;

/// <summary>This building replaced another one, so its claim to the land is as old as the first one there.</summary>
public sealed record Heir(int First);

/// <summary>
/// The land of each city. Each building holds the free land around it, the oldest building first. So a new building on
/// foreign land takes nothing away: it stands there as a guest. Only a <see cref="Grant"/> moves land from its giver. It is a cache.
/// </summary>
/// <param name="viewer">The city that asks. It knows only the claims of its own buildings and of the ones that it saw. Without it, the borders are the true ones.</param>
public sealed class Territory(int? viewer = null)
{
    /// <summary>The land that a building keeps in the middle of a present of land, in cells.</summary>
    private const int Yard = 3;

    private World? _world;
    private long _seen;
    private object? _news;
    private int _columns;
    private int _rows;

    // The number of the city plus 1, or 0 for free land.
    private int[] _cells = [];

    /// <summary>The land that a building holds, in cells from its middle.</summary>
    public static int Radius(Role role) => role switch
    {
        Role.Road or Role.Canal or Role.Bridge => 0,
        Role.Store or Role.Temple => 26,
        Role.Farm => 20,
        _ => 16,
    };

    /// <summary>The city that holds the cell, or null for free land.</summary>
    public int? At(World world, Cell cell)
    {
        Refresh(world);
        return cell.C < 0 || cell.R < 0 || cell.C >= _columns || cell.R >= _rows || _cells[(cell.R * _columns) + cell.C] is not (> 0 and var city)
            ? null
            : city - 1;
    }

    /// <summary>The other city on whose land the building stands, or null. A road disturbs nobody.</summary>
    public int? Host(World world, Entity building) =>
        world.TryGet<Building>(building, out var place) && !place.Kind.Open && At(world, Cell.Of(place.Middle)) is { } city
            && city != Ownership.Of(world, building)
                ? city
                : null;

    private void Refresh(World world)
    {
        var now = world.Revision<Building>() + world.Revision<Grant>();
        var news = viewer is { } city ? Sights.News(world, city) : null;
        if (_world == world && _seen == now && ReferenceEquals(_news, news))
        {
            return;
        }
        var land = Placement.TheLand(world);
        (_world, _seen, _news, _columns, _rows) = (world, now, news, land.Columns, land.Rows);
        _cells = new int[_columns * _rows];
        // A new building has a higher number than all others. One that replaces another keeps the age of the first.
        var buildings = Buildings(world).OrderBy(item => item.Age).ToArray();
        foreach (var (_, building, owner) in buildings)
        {
            Claim(Cell.Of(building.Middle), Radius(building.Role), 0, owner + 1);
        }
        foreach (var (entity, grant) in world.All<Grant>())
        {
            // What the giver had there before stays on its own land.
            Cell[] yards = [.. buildings.Where(item => item.Age < entity.Id && item.Owner == grant.From).Select(item => Cell.Of(item.Building.Middle))];
            Claim(Cell.Of(grant.Middle), Grant.Radius, grant.From + 1, grant.To + 1, yards);
        }
    }

    private IEnumerable<(int Age, Building Building, int Owner)> Buildings(World world)
    {
        var isAll = viewer is null || Vision.Of(world).IsAbsolute;
        var own = world.All<Building>().Select(item => (Age(world, item.Entity), item.Component, Ownership.Of(world, item.Entity)));
        return isAll ? own : own.Where(item => item.Item3 == viewer)
            .Concat(Sights.Buildings(world, viewer!.Value).Select(item => (item.First, item.Building, item.City)));
    }

    /// <summary>The number of the first building on this place.</summary>
    internal static int Age(World world, Entity building) => world.TryGet<Heir>(building, out var heir) ? heir.First : building.Id;

    private static bool IsNear(Cell yard, int c, int r) => ((c - yard.C) * (c - yard.C)) + ((r - yard.R) * (r - yard.R)) < Yard * Yard;

    // It takes only cells that have the first number now.
    private void Claim(Cell middle, int radius, int before, int city, Cell[]? yards = null)
    {
        for (var r = Math.Max(0, middle.R - radius); r <= Math.Min(_rows - 1, middle.R + radius); r++)
        {
            for (var c = Math.Max(0, middle.C - radius); c <= Math.Min(_columns - 1, middle.C + radius); c++)
            {
                var (dc, dr) = (c - middle.C, r - middle.R);
                ref var cell = ref _cells[(r * _columns) + c];
                if (cell == before && (dc * dc) + (dr * dr) < radius * radius && yards?.Any(yard => IsNear(yard, c, r)) != true)
                {
                    cell = city;
                }
            }
        }
    }
}

/// <summary>The borders as each city knows them.</summary>
internal sealed class KnownBorders
{
    private readonly Territory _true = new();
    private readonly Dictionary<int, Territory> _known = [];

    public Territory For(World world, int city) => Vision.Of(world).IsAbsolute ? _true
        : _known.TryGetValue(city, out var known) ? known
        : _known[city] = new(city);
}
