using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Measure;

/// <summary>
/// Plays the first city with the orders of a person who builds and gives no jobs. The good one builds what is missing,
/// one thing at a time, and also a school. The careless one builds homes without a look at the food or the goods.
/// </summary>
internal sealed class Player(bool isGood)
{
    private const int Pause = 200;
    private const int CarelessPause = 1_500;
    private const int MostPeople = 95;
    private const int MostHuts = 18;
    private const int FieldCells = 80;
    private const int LeastField = 30;
    private const int Grove = 10;
    private const int Reserve = 6;

    private static readonly BuildingType[] FirstWishes =
        [BuildingType.WoodCamp, BuildingType.Well, BuildingType.Mill, BuildingType.Bakery, BuildingType.Quarry];

    // The school teaches what opens these, in this order.
    private static readonly BuildingType[] Learned = [BuildingType.BrickHouse, BuildingType.Market, BuildingType.Temple];

    /// <summary>With 1, the first city knows coins. With 2, the player also opens each store for families. With -1,
    /// the player builds the same markets and the city has no coins, so only the money is another one.</summary>
    public static int Coins { get; set; }

    private readonly Woods _woods = new(new Ways());
    private readonly HashSet<BuildingType> _impossible = [];

    public void Tick(World world)
    {
        if (world.Now % (isGood ? Pause : CarelessPause) != 10)
        {
            return;
        }
        var buildings = Ownership.All<Building>(world, Ownership.FirstCity);
        if (Coins == 2 && CoinRules.Pays(world))
        {
            foreach (var (store, _) in buildings.Where(item => Shops.CanChoose(world, item.Entity) && !world.Has<Selling>(item.Entity)))
            {
                OrderSystem.Give(world, new SellHere(store.Id, true));
            }
        }
        var people = Ownership.All<Needs>(world, Ownership.FirstCity).Count;
        if (Coins != 0 && isGood && KnowledgeRules.Lacks(world, BuildingType.Market) is { } weights)
        {
            // Else most cities see their first coin only in the fourth year, and the table says nothing.
            KnowledgeRules.Teach(world, [weights.Piece]);
        }
        if (people > 0 && (isGood ? Good(world, buildings, people) : Careless(buildings, people)) is { } type && !Build(world, type))
        {
            _impossible.Add(type);
        }
        if (isGood && KnowledgeRules.Of(world) is { Study: Piece.None }
            && Learned.Select(wish => KnowledgeRules.Lacks(world, wish)).FirstOrDefault(kind => kind is not null) is { } lack)
        {
            OrderSystem.Give(world, new Study(lack.Piece));
        }
    }

    private BuildingType? Good(World world, IReadOnlyList<(Entity Entity, Building Building)> buildings, int people)
    {
        int Has(BuildingType type) => buildings.Count(item => item.Building.Type == type);
        if (buildings.Any(item => !Storage.IsReady(world, item.Entity)))
        {
            return null;
        }
        var beds = buildings.Sum(item => item.Building.Kind.Home?.Beds ?? 0);
        var camps = buildings.Count(item => item.Building.Type == BuildingType.WoodCamp && _woods.HasTree(world, item.Entity));
        (BuildingType Type, bool IsMissing)[] wishes =
        [
            (BuildingType.WoodCamp, camps < 1 + (people / 40)),
            (BuildingType.Well, Has(BuildingType.Well) < 1 + (people / 30)),
            (BuildingType.Quarry, Has(BuildingType.Quarry) == 0),
            (BuildingType.Farm, Has(BuildingType.Farm) < 1 + (people / 18)),
            (BuildingType.Mill, Has(BuildingType.Mill) < 1 + (people / 90)),
            (BuildingType.Bakery, Has(BuildingType.Bakery) < 1 + (people / 45)),
            (BuildingType.ToolBench, people > 12 && Has(BuildingType.ToolBench) == 0),
            (BuildingType.Store, Has(BuildingType.Store) < 1 + (people / 45)),
            (BuildingType.School, people > 25 && Has(BuildingType.School) == 0),
            (BuildingType.Market, Coins != 0 ? Has(BuildingType.Market) < (people + 20) / 45 : people > 40 && Has(BuildingType.Market) == 0),
            (BuildingType.Temple, people > 45 && Has(BuildingType.Temple) == 0),
            (BuildingType.Hut, beds < Math.Min(MostPeople, people + 5)),
            (BuildingType.Stable, people > 40 && Has(BuildingType.Stable) == 0),
        ];
        // While the city has no stone for one thing, the player builds the next one that needs none.
        var stone = Pantry.Count(world, Ownership.FirstCity, Sim.Goods.Good.Stone);
        Amounts Cost(BuildingType type) => Culture.PeopleOf(world).Of(type).Cost;
        var next = wishes.FirstOrDefault(item => item.IsMissing && !_impossible.Contains(item.Type) && Cost(item.Type)[Sim.Goods.Good.Stone] <= stone
            && KnowledgeRules.Lacks(world, item.Type) is null);
        return next.IsMissing && Pantry.Wood(world) >= Cost(next.Type)[Sim.Goods.Good.Wood] + Reserve ? next.Type : null;
    }

    private BuildingType? Careless(IReadOnlyList<(Entity Entity, Building Building)> buildings, int people)
    {
        int Has(BuildingType type) => buildings.Count(item => item.Building.Type == type);
        foreach (var type in FirstWishes)
        {
            if (Has(type) == 0 && !_impossible.Contains(type))
            {
                return type;
            }
        }
        return people > 30 && Has(BuildingType.Farm) < 2 ? BuildingType.Farm
            : Has(BuildingType.Hut) < MostHuts ? BuildingType.Hut
            : null;
    }

    private static bool Build(World world, BuildingType type)
    {
        var middle = Cell.Of(Placement.TheLand(world).Start);
        var place = type switch
        {
            BuildingType.Quarry => Quarry(world, middle),
            BuildingType.WoodCamp => Forest(world, middle) is { } forest ? GrownCity.Find(world, forest, type) : null,
            _ => GrownCity.Find(world, middle, type),
        };
        if (place is null)
        {
            return false;
        }
        OrderSystem.Give(world, type == BuildingType.Farm
            ? new PlaceFarm(place.Column, place.Row, place.Turn, Farms.Suggest(world, place, FieldCells), place.Type)
            : new PlaceBuilding(type, place.Column, place.Row, place.Turn));
        return type != BuildingType.Farm || Farms.Suggest(world, place, FieldCells).Count >= LeastField;
    }

    // A person looks for the nearest group of trees, and not for one tree.
    private static Cell? Forest(World world, Cell middle)
    {
        var trees = world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity))).ToArray();
        return trees.OrderBy(tree => Apart(tree, middle)).Where((_, i) => i % 5 == 0)
            .Where(tree => trees.Count(other => Apart(tree, other) < Grove) >= 20).Select(tree => (Cell?)tree).FirstOrDefault();
    }

    private static Building? Quarry(World world, Cell middle)
    {
        var land = Placement.TheLand(world);
        var ways = new Ways();
        return (from r in Enumerable.Range(0, land.Rows / 2)
                from c in Enumerable.Range(0, land.Columns / 2)
                let cell = new Cell(c * 2, r * 2)
                where land.GroundAt(cell.Center.X, cell.Center.Z) == Ground.Stone
                orderby Apart(cell, middle)
                let place = new Building(BuildingType.Quarry, cell.C, cell.R, 0)
                where Placement.Check(world, place, Ownership.FirstCity) == Refusal.None && ways.CanReach(world, middle, place.Entrance)
                select place).FirstOrDefault();
    }

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
