using System.Runtime.CompilerServices;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Play.Build;

/// <summary>A cell where the building fits, with how rich it is.</summary>
public readonly record struct RichCell(Cell Cell, int Richness);

/// <summary>
/// Where the ground has something for a building that digs, such as stone for a quarry. Such ground can be far from the
/// city, so the screen shows the way. The form of the zones never changes, so one search is enough for each turn of the
/// building. It runs beside the picture.
/// </summary>
public sealed class DigGround
{
    // The full check is slow, so it looks only at this many near places of each zone.
    private const int MostChecks = 400;

    // In millimetres.
    private const long Magnet = 7_000;

    // In percent of the usual speed.
    private const int GoodPace = 90;

    private static readonly ConditionalWeakTable<World, Dictionary<BuildingType, DigGround>> All = [];

    private readonly World _world;
    private readonly BuildingType _type;
    private readonly Task<IReadOnlyList<Building>>[] _places;
    private Task<(Building Place, bool IsLow)?>? _look;
    private (Building Place, bool IsLow)? _found;
    private (long Buildings, long Time, int Zones) _seen;

    public DigGround(World world, BuildingType? type = null)
    {
        (_world, _type) = (world, type ?? Culture.PeopleOf(world).First(Role.Stone));
        var land = world.All<Land>()[0].Component;

        // The plans and the zones come first, because another thread must not read the world.
        var wishes = Enumerable.Range(0, 4).Select(turn => Culture.Plan(world, _type, 0, 0, turn)).ToArray();
        var good = wishes[0].Kind.Digs;
        var zones = world.All<Deposit>().Where(item => item.Component.Good == good).Select(item => item.Component.Zone).ToHashSet();
        var ground = Task.Run(() => GroundOf(land, good, zones));
        _places = [.. wishes.Select(wish => Task.Run<IReadOnlyList<Building>>(async () => Search(land, await ground, wish)))];
    }

    /// <summary>
    /// The one search of this world. The notices, the plate and the click all read it, so they always lead to the same place.
    /// </summary>
    public static DigGround Of(World world, BuildingType type)
    {
        var grounds = All.GetOrCreateValue(world);
        return grounds.TryGetValue(type, out var ground) ? ground : grounds[type] = new(world, type);
    }

    /// <summary>What the building of this search takes out of the ground.</summary>
    public Good Good => BuildMenu.KindOf(_world, new(_type)).Digs;

    /// <summary>The people of the player have such a building, and it stands only on ground with a material.</summary>
    public static bool Needs(World world, BuildingType type) =>
        Culture.PeopleOf(world) is var people && people.Builds(type) && people.Of(type).Digs != Good.None;

    /// <summary>Each place where the land itself allows the building. Another building can still be in the way.</summary>
    public IReadOnlyList<Building> Places(int turn) => _places[turn].Result;

    /// <summary>The cells of all places that the city knows and that are not empty, for the color of the ground.</summary>
    public IReadOnlyList<RichCell> Shining()
    {
        var land = _world.All<Land>()[0].Component;
        var empty = Empty(_world);
        var knowsAll = Vision.Of(_world).IsMapKnown;
        return [.. Enumerable.Range(0, 4).SelectMany(Places).SelectMany(place => place.Cells()).Distinct()
            .Where(cell => !empty.Contains(land.ZoneAt(cell.Center.X, cell.Center.Z))
                && (knowsAll || Sights.Of(_world, Ownership.FirstCity, cell.Center) != View.Unknown))
            .Select(cell => new RichCell(cell, land.RichnessAt(cell.Center.X, cell.Center.Z)))];
    }

    /// <summary>The place near the pointer where the building fits. The ground is small, so a hand needs some help.</summary>
    public Draft Snap(Position spot, int turn)
    {
        var draft = Draft.At(_world, _type, spot, turn);
        if (draft.Fits)
        {
            return draft;
        }
        return Places(turn).Where(place => Apart(place.Middle, spot) < Magnet * Magnet).OrderBy(place => Apart(place.Middle, spot))
            .Select(place => Draft.At(_world, _type, place.Middle, turn)).FirstOrDefault(near => near.Fits) ?? draft;
    }

    /// <summary>The place that the last <see cref="Look"/> found, or null.</summary>
    public Building? Nearest => Found?.Place;

    /// <summary>The same place, but null when its zone comes to its end too.</summary>
    public Building? Next => Found is { IsLow: false } found ? found.Place : null;

    public bool IsLooking => _look is { IsCompleted: false };

    /// <summary>At least one look is ready.</summary>
    public bool HasLooked => _look is { IsCompleted: true } || _found is not null;

    // While a new look runs, the last answer stays, or the words would blink.
    private (Building Place, bool IsLow)? Found => _look is { IsCompletedSuccessfully: true } ? _look.Result : _found;

    /// <summary>
    /// Looks for the nearest place where the building fits now and where people can walk from the first store. A zone near
    /// its end comes after all others, and the poor border of a zone after its good ground. It takes longer than one picture,
    /// so it works on a copy of the world.
    /// </summary>
    /// <param name="from">Another place to begin.</param>
    public Task Look(Position? from = null)
    {
        if (!IsLooking)
        {
            (_found, _seen) = (Found, Now());
            var (copy, home) = (_world.Copy([]), from ?? Home());
            _look = Task.Run(() => Find(copy, home));
        }
        return _look!;
    }

    /// <summary>Looks again when the answer can be another one. A notice asks this for as long as it is on the screen.</summary>
    public void Refresh()
    {
        if (_look is null || (!IsLooking && _seen != Now()))
        {
            Look();
        }
    }

    // The city also sees more land with the time.
    private (long Buildings, long Time, int Zones) Now() => (
        _world.Revision<Building>(), _world.Now / (Calendar.TicksPerDay / 8), _world.All<Deposit>().Count(item => !item.Component.IsLow));

    private Position Home() => _world.Ours<Building>().Where(item => item.Component.Role == Role.Store)
        .Select(item => (Position?)_world.Get<Position>(item.Entity)).FirstOrDefault() ?? _world.All<Land>()[0].Component.Start;

    private (Building Place, bool IsLow)? Find(World world, Position from)
    {
        var ways = new Ways();
        var land = world.All<Land>()[0].Component;
        var empty = Empty(world);
        var low = world.All<Deposit>().Where(item => item.Component.IsLow).Select(item => item.Component.Zone).ToHashSet();
        return Enumerable.Range(0, 4).SelectMany(Places).GroupBy(place => land.ZoneAt(place.Middle.X, place.Middle.Z))
            .Where(zone => !empty.Contains(zone.Key))
            .Select(zone => (IsLow: low.Contains(zone.Key), Places: zone.OrderBy(place => Apart(place.Middle, from)).ToArray()))
            .OrderBy(zone => zone.IsLow).ThenBy(zone => Apart(zone.Places[0].Middle, from))
            .SelectMany(zone => zone.Places.Where(place => Digging.Pace(world, place) >= GoodPace).Take(MostChecks)
                .Concat(zone.Places.Take(MostChecks)).Select(place => ((Building Place, bool IsLow)?)(place, zone.IsLow)))
            .FirstOrDefault(found => found is var (place, _) && Placement.Check(world, place, Ownership.FirstCity) == Refusal.None
                && ways.CanReach(world, Cell.Of(from), place.Entrance));
    }

    private static HashSet<int> Empty(World world) =>
        [.. world.All<Deposit>().Where(item => item.Component.Left == 0).Select(item => item.Component.Zone)];

    // For each cell, 0 where nobody can dig, or the number of the zone plus 1. A land with no zones is one zone.
    private static int[] GroundOf(Land land, Good good, HashSet<int> zones)
    {
        var ground = new int[land.Columns * land.Rows];
        for (var i = 0; i < ground.Length; i++)
        {
            var (column, row) = (i % land.Columns, i / land.Columns);
            var center = new Cell(column, row).Center;
            var zone = land.ZoneAt(center.X, center.Z);
            var hasIt = land.HasZones ? zones.Contains(zone) : good == Good.Stone && land.GroundAt(center.X, center.Z) == Ground.Stone;
            ground[i] = hasIt && land.StepCost(column, row) > 0 ? zone + 1 : 0;
        }
        return ground;
    }

    private static List<Building> Search(Land land, int[] ground, Building wish)
    {
        List<Building> places = [];
        for (var i = 0; i < ground.Length; i++)
        {
            var place = wish with { Column = i % land.Columns, Row = i / land.Columns };
            if (ground[i] > 0 && place.Column + place.Columns <= land.Columns && place.Row + place.Rows <= land.Rows
                && place.Cells().All(cell => ground[(cell.R * land.Columns) + cell.C] == ground[i]) && IsLevel(land, place))
            {
                places.Add(place);
            }
        }
        return places;
    }

    private static bool IsLevel(Land land, Building place)
    {
        var (low, high) = land.HeightRange(
            place.Column * Land.CellSize, place.Row * Land.CellSize, place.Columns * Land.CellSize, place.Rows * Land.CellSize);
        return high - low <= place.Kind.MostRise && land.StepCost(place.Entrance.C, place.Entrance.R) > 0;
    }

    private static long Apart(Position a, Position b) => ((long)(a.X - b.X) * (a.X - b.X)) + ((long)(a.Z - b.Z) * (a.Z - b.Z));
}
