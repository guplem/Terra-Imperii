using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Cities;

/// <summary>
/// Plays a city with the orders of a player. A mayor with <see cref="Mayor.Plans"/> plans; the first version builds one site
/// at a time, the most urgent need first. It wants to live well and not to win, so it stops to grow at the size of a small
/// town.
/// </summary>
/// <param name="ways">The ways of this world.</param>
/// <param name="leaders">
/// The mayor of each city, or null for a city that a player leads. Without it, a mayor leads each neighbor.
/// </param>
public sealed class MayorSystem(Ways ways, Func<int, Mayor?>? leaders = null) : ISystem
{
    private const int Farthest = 44;
    private const int FarQuarry = 120;
    private const int FieldCells = 80;
    private const int LeastField = 40;

    // Looks for a forest: this many trees stand for all of them.
    private const int Samples = 40;
    private const int BestTrees = 3;
    private const int FarForest = 75;
    private const int Grove = 10;

    private readonly KnownBorders _borders = new();
    private readonly Woods _woods = new(ways);

    public void Tick(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            if ((leaders is null ? Mayors.Of(world, city) : leaders(city)) is { } mayor && (world.Now + (city * 7L)) % mayor.Interval == 0 && Ownership.HasPeople(world, city))
            {
                // Each other city has a mind of its own for this: see Replies. Only one of the two may answer.
                if (city == Ownership.FirstCity)
                {
                    MayorAnswers.Give(world, city);
                }
                if (mayor.Plans is { } plans)
                {
                    new CityPlanner(world, city, mayor, plans, ways, _woods, _borders.For(world, city)).Decide();
                }
                else
                {
                    new Town(world, city, mayor, Cell.Of(Ownership.Middle(world, city)), _borders.For(world, city), _woods).Decide();
                }
            }
        }
    }

    // The first three versions. New ones are measured against them, so what they do never changes.
    private sealed class Town(World world, int city, Mayor mayor, Cell middle, Territory territory, Woods woods)
    {
        private readonly IReadOnlyList<(Entity Entity, Building Building)> _buildings = Ownership.All<Building>(world, city);
        private readonly PeopleKind _people = Culture.PeopleOf(world, city);
        private readonly Surveyor _surveyor = new(world, city);

        public void Decide()
        {
            var people = Ownership.All<Needs>(world, city).Count;
            var camps = _buildings.Where(item => item.Building.Type == BuildingType.WoodCamp).ToArray();
            var empty = camps.FirstOrDefault(item => !woods.HasTree(world, item.Entity));
            var live = camps.Count(item => woods.HasTree(world, item.Entity));
            var beds = _buildings.Sum(item => HomeKinds.Of(item.Building.Type)?.Beds ?? 0);
            var isCold = Clock.SeasonOf(world.Now) != Season.Spring && Supply.Spare(world, city, Good.Wood) < Supply.Usual(world, city, Good.Wood) * mayor.LittleWood / 100;
            var isBusy = _buildings.Any(item => !Storage.IsReady(world, item.Entity));
            // The training ground is a rule of the quarrel (`Raids`) and no skill, so it has no number in `Mayor`: without it,
            // an old version could never send soldiers, and the versions would differ in danger and not in how they lead.
            // Water makes a dry field feed more people, so it comes before another field. The old rows do not know this.
            var countsSoil = mayor.SoilPerPerson > 0;
            // Each step is true when it gave an order. A city without wood dies, so a camp never waits for another site.
            _ = ((live == 0 || (isCold && live < 1 + (people / mayor.PeoplePerCamp)) || (!isBusy && live < 2 && Market.Sells(world, city, Good.Wood))) && Camp())
                || isBusy
                || (empty.Building != null && Order(new Demolish(empty.Entity.Id)))
                || (Has(BuildingType.Well) == 0 && Build(BuildingType.Well, 4))
                || (countsSoil && mayor.DigsCanals && Canal())
                || (NeedsFarm(people) && Farm())
                || (!countsSoil && mayor.DigsCanals && Canal())
                || (_buildings.FirstOrDefault(item => !Digging.HasLeft(world, item.Building)) is { Building: not null } spent && Order(new Demolish(spent.Entity.Id)))
                || (!DigRights.HasPlace(world, city, Good.Stone) && (Has(BuildingType.Quarry) == 0 || CanPay(BuildingType.Quarry)) && Quarry())
                || Kitchen(people)
                || (Has(BuildingType.TrainingGround) == 0 && Raids.WantsGround(world, city) && Build(BuildingType.TrainingGround, 10))
                || (Has(BuildingType.Store) < 1 + (people / mayor.PeoplePerStore) && Build(BuildingType.Store, 8))
                || (Has(BuildingType.Well) < 1 + (people / mayor.PeoplePerWell) && Build(BuildingType.Well, 14))
                || (people > mayor.MarketAbove && Has(BuildingType.Market) == 0 && Build(BuildingType.Market, 5))
                || (people > mayor.TempleAbove && Has(BuildingType.Temple) == 0 && Build(BuildingType.Temple, 5))
                || (beds < Math.Min(mayor.MostBeds, people + mayor.SpareBeds) && ((people > mayor.BrickHouseAbove && Build(BuildingType.BrickHouse, 5)) || Build(BuildingType.Hut, 5)));
        }

        private int Has(BuildingType type) => _buildings.Count(item => item.Building.Type == type);

        // From the grain to the meal. One of each step is enough, and the last step grows with the city.
        private bool Kitchen(int people)
        {
            var chain = _people.FoodChain;
            return chain.Where(type => type != BuildingType.Farm)
                .Any(type => Has(type) < (type == chain[^1] ? 1 + (people / mayor.PeoplePerKitchen) : 1) && Build(type, 6));
        }

        private bool Found(Building place, Order order) => _surveyor.CanBegin(place, order) && Order(order);

        private bool Order(Order order)
        {
            OrderSystem.Give(world, order, 0, city);
            return true;
        }

        // A site that waits for goods which the city does not have stops everything else. And a search for the place of a
        // building that the people never make would look at all the land for nothing.
        private bool CanPay(BuildingType type)
        {
            var cost = _people.Of(type).Cost;
            var homes = _buildings.Select(item => item.Building.Type).Append(type).Count(home => HomeKinds.Of(home) != null);
            return _people.Builds(type) && IsFree(Good.Wood) && Pantry.Wood(world, city) >= cost[Good.Wood] + mayor.WoodReserve
                && GoodKinds.All.All(good => good == Good.Wood || cost[good] == 0 || (IsFree(good) && Pantry.Count(world, city, good) >= cost[good]));

            // The goods that a deal gives to another city are not for the own houses. Each home also burns wood in winter,
            // and one that waits for its family will do it too.
            bool IsFree(Good good) => DealRules.Owed(world, city, good, DealParts.None, true) is var promised && (promised == 0
                || Supply.Spare(world, city, good) >= promised + cost[good] + (good == Good.Wood ? mayor.WoodReserve + (homes * Pantry.LogsPerWinterDay) : 0));
        }

        private bool Build(BuildingType type, int from)
        {
            for (var i = 0; i < Surveyor.MostTries && CanPay(type) && NearMiddle(type, from) is { } place; i++)
            {
                if (Found(place, new PlaceBuilding(type, place.Column, place.Row, place.Turn)))
                {
                    return true;
                }
                if (!_surveyor.IsRefused(place))
                {
                    return false; // Somebody looks at it first.
                }
            }
            return false;
        }

        private bool NeedsFarm(int people)
        {
            var more = Market.Sells(world, city, [.. GoodKinds.Foods]) ? 1 : 0;
            var usual = 1 + (people / mayor.PeoplePerFarm) + more;
            return Has(BuildingType.Farm) < usual || (mayor.SoilPerPerson > 0 && Has(BuildingType.Farm) < Soil.MostFarms * usual
                && _buildings.Sum(item => Soil.Feeds(world, mayor, item.Entity)) <= people + (more * mayor.PeoplePerFarm));
        }

        private bool Canal() => _surveyor.Canal(IsFree) is { } canal && Order(new PlaceCanal(canal));

        private bool Farm()
        {
            // The own bank can have room for the building and no soil for its field. So try some near places first, and then the
            // same without the limit of the walk. This tries one place for each distance, so it can miss good soil.
            return (mayor.MostDetour > 0 ? Farm(MiddleWalk) : null) ?? Farm(FlowField.NoWay) ?? false;
        }

        // False means that somebody looks at a good place first, and null that there is no such place.
        private bool? Farm(int farthest)
        {
            for (var from = 12; from < Farthest && CanPay(BuildingType.Farm); from += 8)
            {
                if (Near(BuildingType.Farm, middle, from, Farthest, farthest) is { } place
                    && Farms.Suggest(world, place, FieldCells, city: city, asKnown: true) is { Count: >= LeastField } field && field.All(IsFree)
                    && Farms.Check(world, place, field, city, true) == Refusal.None)
                {
                    if (Found(place, new PlaceFarm(place.Column, place.Row, place.Turn, field)))
                    {
                        return true;
                    }
                    if (!_surveyor.IsRefused(place))
                    {
                        return false;
                    }
                }
            }
            return null;
        }

        // The best stone by the way and by the speed of the work. A zone of somebody else is only for a city that asked.
        // Without a place, the city must trade.
        private bool Quarry()
        {
            for (var i = 0; i < Surveyor.MostTries && Stone() is { } place; i++)
            {
                if (Found(place, new PlaceBuilding(place.Type, place.Column, place.Row, place.Turn)))
                {
                    return true;
                }
                if (!_surveyor.IsRefused(place))
                {
                    return false;
                }
            }
            return false;
        }

        private Building? Stone()
        {
            var land = Placement.TheLand(world);
            var open = DigRights.Around(world, city, Good.Stone, territory).Where(zone => zone.IsOpen).ToDictionary(zone => zone.Deposit.Zone, zone => zone.IsOwn);
            Building? best = null;
            var least = int.MaxValue;
            var quarry = Culture.Plan(world, BuildingType.Quarry, 0, 0, 0, city);
            for (var r = middle.R - FarQuarry; r <= middle.R + FarQuarry; r += 3)
            {
                for (var c = middle.C - FarQuarry; c <= middle.C + FarQuarry; c += 3)
                {
                    var place = quarry with { Column = c, Row = r };
                    if (c < 0 || r < 0 || c >= land.Columns || r >= land.Rows || land.GroundAt(c * Land.CellSize, r * Land.CellSize) != Ground.Stone)
                    {
                        continue;
                    }
                    var isAllowed = false;
                    if (land.HasZones && !open.TryGetValue(land.ZoneAt(place.Middle.X, place.Middle.Z), out isAllowed))
                    {
                        continue;
                    }
                    // One cell more to walk counts as much as two percent of the speed.
                    var pace = Digging.Pace(world, place);
                    int Score(int way) => (way / 5) - pace;
                    var apart = Apart(new(c, r), middle);
                    if (Score(LeastWay(place.Entrance, apart)) < least && (isAllowed || IsFree(new(c, r))) && !_surveyor.IsRefused(place)
                        && Placement.Check(world, place, city, asKnown: true) == Refusal.None && CanWalkTo(place.Entrance)
                        && Score(mayor.MostDetour == 0 ? 10 * apart : WayHome(place.Entrance)) is var score && score < least)
                    {
                        (best, least) = (place, score);
                    }
                }
            }
            return best;
        }

        // A fast look before the real way, which is never shorter: no ground is better than a road. The nearest store can
        // stand far from the middle.
        private int LeastWay(Cell from, int apart) => mayor.MostDetour == 0 ? 10 * apart : CostMap.Road * Stores().Min(store => Apart(from, store));

        private bool Camp()
        {
            var found = world.All<Tree>().Select(item => (item.Entity, Cell: Cell.Of(world.Get<Position>(item.Entity))))
                .Where(item => Apart(item.Cell, middle) < FarForest && IsFree(item.Cell)
                    && !Sights.IsUnknown(world, city, item.Cell)).ToArray();
            var trees = found.Select(item => item.Cell).ToArray();
            var ranked = found.Where((_, i) => i % Math.Max(1, trees.Length / Samples) == 0)
                .Select(item => (item.Cell, item.Entity, Way: Way(item.Entity, item.Cell)))
                .Where(item => item.Way != FlowField.NoWay)
                .Select(item => (item.Cell, item.Way, Score: (item.Way / 10)
                    - (2 * Math.Min(25, trees.Count(other => Math.Abs(other.C - item.Cell.C) < Grove && Math.Abs(other.R - item.Cell.R) < Grove)))
                    + (100 * _buildings.Count(other => other.Building.Type == BuildingType.WoodCamp
                        && Math.Abs(other.Building.Column - item.Cell.C) + Math.Abs(other.Building.Row - item.Cell.R) < 2 * Grove))))
                .OrderBy(item => item.Score).ThenBy(item => item.Cell.R).ThenBy(item => item.Cell.C).ToArray();
            if (mayor.MostDetour == 0)
            {
                return ranked.Take(BestTrees).Any(item => Begin(item.Cell, FlowField.NoWay));
            }
            // A camp on the other bank is still better than none, when its people can walk to a tree. When the best trees have
            // no place, each decision looks at some others too. All of them at once would stop the game for a moment.
            var isInReach = woods.InReach(world, found.Select(item => item.Entity).Where(tree => IsFree(Actions.Reach.Goal(world, tree))));
            var turns = Math.Max(1, (ranked.Length - 1) / BestTrees);
            var others = ranked.Skip(BestTrees * (1 + (int)(world.Now / mayor.Interval % turns))).Take(BestTrees);
            return new[] { ranked.Take(BestTrees), others }.Any(some =>
                some.Any(item => Begin(item.Cell, item.Way + mayor.MostDetour, isInReach)) || some.Any(item => Begin(item.Cell, FlowField.NoWay, isInReach)));

            // As with each other building: while somebody looks at the best place, no other one begins.
            bool Begin(Cell at, int farthest, Func<Cell, bool>? isUseful = null) => !(mayor.MostDetour > 0 && _surveyor.IsLooking)
                && Near(BuildingType.WoodCamp, at, 0, 12, farthest, isUseful) is { } place
                && Found(place, new PlaceBuilding(place.Type, place.Column, place.Row, place.Turn));
        }

        // What the mayor thinks of the way home.
        // A tree can stand on ground that is too steep to walk on, so the way begins beside it.
        private int Way(Entity tree, Cell at) => mayor.MostDetour == 0 ? 10 * Apart(at, middle) : WayHome(Actions.Reach.Goal(world, tree));

        private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

        // The walk of a carrier to the nearest store. The straight line crosses a river, and people do not.
        private int WayHome(Cell from) => Stores().Min(store => woods.Way(world, from, store));

        private IEnumerable<Cell> Stores()
        {
            var stores = _buildings.Where(item => Storage.IsStore(world, item.Entity)).Select(item => item.Building.Entrance);
            return stores.DefaultIfEmpty(Home);
        }

        // The longest walk to a store from a place that the mayor calls near.
        private int MiddleWalk => (10 * Farthest) + mayor.MostDetour;

        // The first place in the squares around the middle, and not the one with the shortest walk. A place over the river
        // looks near, so it is only for a city that has no other.
        private Building? NearMiddle(BuildingType type, int from) =>
            (mayor.MostDetour == 0 ? null : Near(type, middle, from, Farthest, MiddleWalk)) ?? Near(type, middle, from, Farthest);

        // The nearest place in growing squares, with a lane of one cell to the next building.
        private Building? Near(BuildingType type, Cell around, int from, int to, int farthest = FlowField.NoWay, Func<Cell, bool>? isUseful = null)
        {
            var plan = Culture.Plan(world, type, 0, 0, 0, city);
            for (var ring = from; ring < to; ring += 2)
            {
                for (var r = -ring; r <= ring; r += 2)
                {
                    var isSide = Math.Abs(r) == ring;
                    for (var c = -ring; c <= ring; c += isSide ? 2 : Math.Max(1, 2 * ring))
                    {
                        // The front looks at the middle.
                        var turn = isSide ? (r < 0 ? 0 : 2) : c < 0 ? 3 : 1;
                        var place = plan with { Column = around.C + c, Row = around.R + r, Turn = turn };
                        if (HasLane(place) && isUseful?.Invoke(place.Entrance) != false && !_surveyor.IsRefused(place) && IsFree(Cell.Of(place.Middle)) && Placement.Check(world, place, city, asKnown: true) == Refusal.None
                            && CanWalkTo(place.Entrance) && (farthest == FlowField.NoWay || WayHome(place.Entrance) <= farthest))
                        {
                            return place;
                        }
                    }
                }
            }
            return null;
        }

        private bool HasLane(Building place) => _buildings.All(item => item.Building is var other
            && (place.Column > other.Column + other.Columns || other.Column > place.Column + place.Columns
                || place.Row > other.Row + other.Rows || other.Row > place.Row + place.Rows));

        private bool IsFree(Cell cell) => territory.At(world, cell) is not { } holder || holder == city;

        private bool CanWalkTo(Cell cell) => woods.CanWalk(world, Home, cell);

        // A city can lose all its buildings. Then its people begin again in the middle.
        private Cell Home => _buildings.Count > 0 ? _buildings[0].Building.Entrance : middle;
    }
}
