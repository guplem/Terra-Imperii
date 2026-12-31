using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Terra.Sim.Work;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// Finds the place of a building. It compares some places that are allowed, and takes the one with the shortest walks.
/// Lengths are cells, and 10 is one cell of flat grass where the real way counts.
/// </summary>
internal sealed class Places(World world, int city, Mayor mayor, Plans plans, Prospect prospect, Woods woods, Territory territory, Surveyor surveyor)
{
    private const int Farthest = 44;
    private const int NearStone = 80;

    // Most starts have no stone near. A village has no hands for such long walks, but a town with no stone builds no school.
    private const int FarStone = 160;
    private const int TownPeople = 30;
    private const int FarForest = 75;
    private const int FieldCells = 80;
    private const int LeastField = 40;

    /// <summary>A home in this distance from its well has near water. A little less than 60 metres, because no way is straight.</summary>
    private const int NearWell = 22;

    /// <summary>A well over deep water is worth a walk of 10 cells less.</summary>
    private const int DeepWater = 4;

    /// <summary>So many allowed places compete. More take more time and are hardly better.</summary>
    private const int Compared = 24;
    private const int ComparedFields = 3;

    // So many trees stand for the whole forest.
    private const int Samples = 40;
    private const int Grove = 10;
    private const int DenseGrove = 25;

    /// <summary>So many forests get a real search for the place of a camp. All at once would stop the picture.</summary>
    private const int BestForests = 3;

    /// <summary>A house in a row with its neighbor looks planned. It is worth a walk of so many cells.</summary>
    private const int InARow = 8;

    /// <summary>The wear of a path that a new building should not close.</summary>
    private const int Worn = 250;
    private const int OnAPath = 12;
    private readonly StrawGround? _straw = plans.Climbs ? new(world, city, territory) : null;

    private readonly Cell _middle = Cell.Of(Ownership.Middle(world, city));
    // The goods go to the store, and the middle of a city can lie under a house.
    private readonly Cell _door = prospect.Buildings.OrderBy(item => Storage.IsStore(world, item.Entity) ? 0 : 1)
        .Select(item => (Cell?)item.Building.Entrance).FirstOrDefault() ?? Cell.Of(Ownership.Middle(world, city));
    private readonly Cell[] _stores = [.. prospect.Buildings.Where(item => Storage.IsStore(world, item.Entity)).Select(item => item.Building.Entrance)];
    private readonly WornGround _worn = WornGround.Of(world);

    /// <summary>The best place that the city knows and the order that builds there, or null when it fits nowhere.</summary>
    public (Building Place, Order Order)? Find(Want want, BuildingType type) => want switch
    {
        Want.Field => Field(type),
        Want.Wood => Order(Camp(type)),
        Want.Beds => Order(Best(type, _middle, 5, HomeWalk)),
        Want.Water => Order(Best(type, _middle, 4, place => WaterWalk(place) + (Apart(place.Entrance, _middle) / 2) + ((100 - LandGifts.Percent(world, place)) / DeepWater))),
        _ when BuildingKinds.RoleOf(type) == Role.Hunt => Order(NearGame(type)),
        _ when Culture.PeopleOf(world, city).Of(type).Digs is not Good.None and var good => Order(Pit(type, good)),
        _ => Order(Best(type, _middle, 5, place => Apart(place.Entrance, _middle) + Row(place))),
    };

    private (Building, Order)? Order(Building? straight) =>
        straight is null ? null : (mayor.Leans ? Leaning.Of(world, straight, city) : straight) is var place
            ? (place, new PlaceBuilding(place.Type, place.Column, place.Row, place.Turn, Slant: place.Slant)) : null;

    // People drink and eat each day, so the way to the well counts most. Near water is near enough.
    private int HomeWalk(Building place) =>
        (2 * Math.Max(NearWell, Wells().Select(well => Apart(place.Entrance, well)).DefaultIfEmpty(0).Min()))
        + Apart(place.Entrance, _middle) + Row(place);

    // The mean walk of all homes when the new well is here too.
    private int WaterWalk(Building place)
    {
        var homes = prospect.Buildings.Where(item => item.Building.Kind.Home != null).Select(item => item.Building.Entrance).ToArray();
        Cell[] wells = [.. Wells(), place.Entrance];
        return homes.Length == 0 ? 0 : homes.Sum(home => Math.Max(NearWell, wells.Min(well => Apart(home, well)))) / homes.Length;
    }

    private IEnumerable<Cell> Wells() => prospect.Buildings.Where(item => item.Building.Role == Role.Water).Select(item => item.Building.Entrance);

    // Less than zero in a street, and more on a path that people use.
    private int Row(Building place) =>
        (prospect.Buildings.Any(item => item.Building is { Kind.Open: false } other && other.Turn == place.Turn && (place.Turn % 2 == 0
            ? other.Entrance.R == place.Entrance.R && Gap(place.Column, place.Columns, other.Column, other.Columns) <= 2
            : other.Entrance.C == place.Entrance.C && Gap(place.Row, place.Rows, other.Row, other.Rows) <= 2)) ? -InARow : 0)
        + (place.Cells().Any(cell => _worn.At(cell) >= Worn) ? OnAPath : 0);

    private static int Gap(int a, int lengthOfA, int b, int lengthOfB) => Math.Max(b - (a + lengthOfA), a - (b + lengthOfB));

    // A place over the river looks near, so it is only for a city that has no other.
    private Building? Best(BuildingType type, Cell around, int from, Func<Building, int> walk) =>
        Best(Near(type, around, from, Farthest, MiddleWalk), walk) ?? Best(Near(type, around, from, Farthest), walk);

    private Building? Best(IEnumerable<Building> places, Func<Building, int> walk) =>
        places.Take(Compared).Select(place => (Place: place, Walk: walk(place) + (_straw?.Worth(place.Cells()) ?? 0)))
            .OrderBy(item => item.Walk).ThenBy(item => item.Place.Row).ThenBy(item => item.Place.Column).FirstOrDefault().Place;

    // The longest walk to a store from a place that still counts as near.
    private int MiddleWalk => (CostMap.Flat * Farthest) + mayor.MostDetour;

    // The walk of a carrier to the nearest store. The straight line crosses a river, and people do not.
    private int WayHome(Cell from) => _stores.Length == 0 ? woods.Way(world, from, _door) : _stores.Min(store => woods.Way(world, from, store));

    // On the side of the town where the animals live. With none near, the hunters would only wait.
    private Building? NearGame(BuildingType type)
    {
        Cell[] game = [.. world.All<WildHerd>().Select(item => item.Component)
            .Where(herd => Herds.Knows(world, city, herd) && Cell.Of(herd.Home) is var home && Apart(home, _middle) <= HuntRules.FarthestWay / CostMap.Flat && IsFree(home))
            .Select(herd => Cell.Of(herd.Home))];
        return game.Length == 0 ? null : Best(type, _middle, 5, place => Apart(place.Entrance, _middle) + (2 * game.Min(home => Apart(place.Entrance, home))) + Row(place));
    }

    // A good soil grows faster, so it is worth some steps.
    private (Building, Order)? Field(BuildingType type) => Field(type, MiddleWalk) ?? Field(type, FlowField.NoWay);

    private (Building, Order)? Field(BuildingType type, int farthest)
    {
        var land = Placement.TheLand(world);
        List<(Building Place, PlaceFarm Order, int Value)> fields = [];
        for (var from = 12; from < Farthest && fields.Count < ComparedFields; from += 8)
        {
            if (Near(type, _middle, from, Farthest, farthest).FirstOrDefault() is { } place
                && Farms.Suggest(world, place, FieldCells, city: city, asKnown: true) is { } field && field.Count >= Math.Min(LeastField, place.Kind.MostPlots * 3 / 4) && field.All(IsFree) && KeepsStraw(field.Concat(place.Cells()))
                && Farms.Check(world, place, field, city, true) == Refusal.None)
            {
                fields.Add((place, new(place.Column, place.Row, place.Turn, field, type),
                    (field.Sum(cell => land.FertilityAt(cell.Center.X, cell.Center.Z)) / FieldCells) - Apart(place.Entrance, _middle) - (_straw?.Worth(field) ?? 0)));
            }
        }
        return fields.Count == 0 ? null : fields.OrderByDescending(item => item.Value).Select(item => (item.Place, item.Order)).First();
    }

    // The best stone or clay by the way and by the speed of the work. A zone of somebody else is only for a city that asked. Without
    // a place, the city must trade.
    private Building? Pit(BuildingType type, Good good)
    {
        var land = Placement.TheLand(world);
        var ground = MaterialKinds.Of(good).Ground;
        var open = DigRights.Around(world, city, good, territory).Where(zone => zone.IsOpen).ToDictionary(zone => zone.Deposit.Zone, zone => zone.IsOwn);
        var pit = Culture.Plan(world, type, 0, 0, 0, city);
        Building? best = null;
        var least = int.MaxValue;
        var far = prospect.People < TownPeople ? NearStone : FarStone;
        for (var r = Math.Max(0, _middle.R - far); r < Math.Min(land.Rows, _middle.R + far); r += 3)
        {
            for (var c = Math.Max(0, _middle.C - far); c < Math.Min(land.Columns, _middle.C + far); c += 3)
            {
                var place = pit with { Column = c, Row = r };
                var isAllowed = false;
                if (land.GroundAt(c * Land.CellSize, r * Land.CellSize) != ground
                    || (land.HasZones && !open.TryGetValue(land.ZoneAt(place.Middle.X, place.Middle.Z), out isAllowed)))
                {
                    continue;
                }
                // One cell more to walk counts as much as two percent of the speed. No way is shorter than the best road.
                var pace = LandGifts.Percent(world, place);
                int Score(int way) => (way / 5) - pace;
                if (Score(CostMap.Road * _stores.DefaultIfEmpty(_door).Min(store => Apart(place.Entrance, store))) < least
                    && (isAllowed || IsFree(new(c, r))) && CanStand(place) && WayHome(place.Entrance) is var way && way != FlowField.NoWay && Score(way) < least)
                {
                    (best, least) = (place, Score(way));
                }
            }
        }
        return best;
    }

    // A dense forest with a short way home, and not the forest of the last camp. The camp stands where its people can walk to
    // a tree. When the best trees have no place, each decision looks at some others too.
    private Building? Camp(BuildingType type)
    {
        var found = world.All<Tree>().Select(item => (item.Entity, Cell: Cell.Of(world.Get<Position>(item.Entity))))
            .Where(item => Apart(item.Cell, _middle) < FarForest && IsFree(item.Cell) && !Sights.IsUnknown(world, city, item.Cell)).ToArray();
        // A tree can stand on ground that is too steep to walk on, so the way begins beside it.
        var ranked = found.Where((_, i) => i % Math.Max(1, found.Length / Samples) == 0)
            .Select(item => (item.Cell, Walk: WayHome(Actions.Reach.Goal(world, item.Entity))))
            .Where(item => item.Walk != FlowField.NoWay)
            .OrderBy(item => (item.Walk / CostMap.Flat)
                - (2 * Math.Min(DenseGrove, found.Count(other => Apart(other.Cell, item.Cell) < Grove)))
                + (100 * prospect.Camps.Count(camp => Apart(camp.Building.Entrance, item.Cell) < Grove)))
            .ThenBy(item => item.Cell.R).ThenBy(item => item.Cell.C).ToArray();
        if (ranked.Length == 0)
        {
            return null;
        }
        var isInReach = woods.InReach(world, found.Select(item => item.Entity).Where(tree => IsFree(Actions.Reach.Goal(world, tree))));
        var turns = Math.Max(1, (ranked.Length - 1) / BestForests);
        var others = ranked.Skip(BestForests * (1 + (int)(world.Now / mayor.Interval % turns))).Take(BestForests);
        return new[] { ranked.Take(BestForests), others }.Select(some =>
            First(some, item => item.Walk + mayor.MostDetour) ?? First(some, _ => FlowField.NoWay)).FirstOrDefault(place => place != null);

        Building? First(IEnumerable<(Cell Cell, int Walk)> some, Func<(Cell Cell, int Walk), int> farthest) => some
            .Select(item => Near(type, item.Cell, 0, 12, farthest(item)).FirstOrDefault(place => isInReach(place.Entrance)))
            .FirstOrDefault(place => place != null);
    }

    // The allowed places in growing squares. The front looks at the middle of them.
    private IEnumerable<Building> Near(BuildingType type, Cell around, int from, int to, int farthest = FlowField.NoWay)
    {
        var plan = Culture.Plan(world, type, 0, 0, 0, city);
        for (var ring = from; ring < to; ring += 2)
        {
            for (var r = -ring; r <= ring; r += 2)
            {
                var isSide = Math.Abs(r) == ring;
                for (var c = -ring; c <= ring; c += isSide ? 2 : Math.Max(1, 2 * ring))
                {
                    var place = plan with { Column = around.C + c, Row = around.R + r, Turn = isSide ? (r < 0 ? 0 : 2) : c < 0 ? 3 : 1 };
                    if (HasLane(place) && IsFree(Cell.Of(place.Middle)) && CanStand(place) && (farthest == FlowField.NoWay || WayHome(place.Entrance) <= farthest))
                    {
                        yield return place;
                    }
                }
            }
        }
    }

    private bool CanStand(Building place) => !surveyor.IsRefused(place) && KeepsStraw(place.Cells()) && Placement.Check(world, place, city, asKnown: true) == Refusal.None
        && woods.CanWalk(world, _door, place.Entrance);

    // One free cell on each side, so that nobody walks around a long wall of houses.
    private bool HasLane(Building place) => prospect.Buildings.All(item => item.Building is { Kind.Open: true } || place.Bounds.HasLane(item.Building.Bounds));

    /// <summary>The city still has enough high grass when this ground is gone.</summary>
    public bool KeepsStraw(IEnumerable<Cell> cells) => _straw?.Keeps(cells) != false;

    /// <summary>No high grass that the city counts on grows here.</summary>
    public bool IsBare(Cell cell) => _straw?.Worth([cell]) is null or 0;

    /// <summary>Somebody of the city can still gather this good from the land. Only a city that climbs looks: the older ones believe it always. The other wild
    /// goods are food, and no building costs them.</summary>
    public bool HasWild(Good good) => good != Good.Straw || _straw?.IsLeft != false;

    /// <summary>The land of nobody else.</summary>
    public bool IsFree(Cell cell) => territory.At(world, cell) is not { } holder || holder == city;

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
