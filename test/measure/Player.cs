using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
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
        [BuildingType.ChoppingPlace, BuildingType.GatherersCamp, BuildingType.DugWell, BuildingType.ClayPit, BuildingType.Mill, BuildingType.Oven, BuildingType.Quarry];

    // A village is small, and then its places get larger.
    private const int TownPeople = 22;

    // The school teaches what opens these, in this order.
    private static readonly BuildingType[] Learned = [BuildingType.BrickHouse, BuildingType.Market, BuildingType.BlockQuarry, BuildingType.Temple, BuildingType.Well];

    /// <summary>The good player does the goals of the game in their order: after the first store comes the market.</summary>
    public static bool FollowsGoals { get; set; }

    /// <summary>With 1, the player learns and builds the market early, and then the workplaces of the comforts. With 2, the player also opens
    /// each store for families.</summary>
    public static int Coins { get; set; }

    /// <summary>What the player chooses at the first pay. See `--tax=3` and the others.</summary>
    public static Budget Budget { get; set; } = Budget.Normal;

    /// <summary>The part of the usual numbers that the city pays for each work, in percent.</summary>
    public static int Pay { get; set; } = 100;

    /// <summary>The city pays all work for the day. Else each work begins with its usual way.</summary>
    public static bool IsForTheDay { get; set; }

    /// <summary>The good player builds the workplaces of the comforts. Without them, families can only save.</summary>
    public static bool HasComforts { get; set; } = true;

    /// <summary>Without one, the city learns only from its work.</summary>
    public bool HasSchool { get; init; } = true;

    private bool _hasPay;
    private readonly Woods _woods = new(new Ways());
    private readonly HashSet<BuildingType> _impossible = [];

    private static void ChoosePay(World world)
    {
        foreach (var (work, type) in Enum.GetValues<BuildingType>().Select(type => (PaidWork.Place, type)).Append((PaidWork.Site, default)).Append((PaidWork.Service, default)))
        {
            var kind = PayRules.KindOf(work, type);
            var usual = kind.UsualFor(IsForTheDay ? PayWay.Day : kind.First);
            OrderSystem.Give(world, new ChoosePay(work, type, usual with { Coins = usual.Coins * Pay / 100, Bring = usual.Bring * Pay / 100 }));
        }
    }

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
        if (Coins > 0 && CoinRules.Pays(world))
        {
            if (!_hasPay && (Pay != 100 || IsForTheDay))
            {
                ChoosePay(world);
                _hasPay = true;
            }
            var now = CoinRules.BudgetOf(world);
            if (now.Tax != Budget.Tax)
            {
                OrderSystem.Give(world, new ChooseTax(Budget.Tax));
            }
            foreach (var good in PriceRules.Sold.Where(good => now.Coins(good) != Budget.Coins(good)))
            {
                OrderSystem.Give(world, new ChoosePrice(good, Budget.Coins(good)));
            }
        }
        var people = Ownership.All<Needs>(world, Ownership.FirstCity).Count;
        if (Coins > 0 && isGood && KnowledgeRules.Lacks(world, BuildingType.Market) is { } weights)
        {
            // Else most cities see their first coin only in the fourth year, and the table says nothing.
            KnowledgeRules.Teach(world, [weights.Piece]);
        }
        if (people > 0 && (isGood ? Good(world, buildings, people) : Careless(buildings, people)) is { } type && KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.None && !Build(world, type))
        {
            _impossible.Add(type);
        }
        if (isGood && people > TownPeople && buildings.All(item => Storage.IsReady(world, item.Entity) && !world.Has<Demolition>(item.Entity)))
        {
            Renew(world, buildings, people);
        }
        if (isGood && KnowledgeRules.Of(world) is { } known
            && (FollowsGoals ? [.. Learned.OrderBy(wish => wish != BuildingType.Market)] : Learned)
                .Select(wish => KnowledgeRules.Lacks(world, wish) is { } lack ? Practice.For(world, known, lack.Piece) : null).FirstOrDefault(study => study is not null) is { } next
            && next != known.Study)
        {
            OrderSystem.Give(world, new Study(next));
        }
    }

    private static bool Knows(World world, BuildingType type) => KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.None;

    // While the city has no stone or straw for one thing, the player builds the next one that needs none.
    // The large quarry makes its blocks for a site.
    private static bool HasAllBut(World world, Amounts cost) =>
        GoodKinds.All.All(good => good is Sim.Goods.Good.Wood or Sim.Goods.Good.Block || cost[good] == 0 || Pantry.Count(world, Ownership.FirstCity, good) >= cost[good]);

    /// <summary>The bricks are here, and the city knows the building.</summary>
    private static bool CanBrick(World world, BuildingType type) => Knows(world, type) && HasAllBut(world, Culture.PeopleOf(world).Of(type).Cost);

    // One hut or house of timber after the other becomes a house of brick. Its people need another bed until then.
    private static void Renew(World world, IReadOnlyList<(Entity Entity, Building Building)> buildings, int people)
    {
        var beds = buildings.Sum(item => item.Building.Kind.Home?.Beds ?? 0);
        if (!CanBrick(world, BuildingType.BrickHouse) || Pantry.Wood(world) < Culture.PeopleOf(world).Of(BuildingType.BrickHouse).Cost[Sim.Goods.Good.Wood] + Reserve)
        {
            return;
        }
        var old = buildings.Where(item => item.Building.Role == Role.Home && item.Building.Type != BuildingType.BrickHouse && beds - item.Building.Kind.Home!.Beds >= people
            && Demolishing.CheckReplace(world, item.Entity, new(BuildingType.BrickHouse)) == Refusal.None).OrderBy(item => item.Building.Kind.Stage).ThenBy(item => item.Entity.Id).FirstOrDefault().Entity;
        if (old != default)
        {
            OrderSystem.Give(world, new Replace(old.Id, BuildingType.BrickHouse));
        }
    }

    private BuildingType? Good(World world, IReadOnlyList<(Entity Entity, Building Building)> buildings, int people)
    {
        int Has(BuildingType type) => buildings.Count(item => item.Building.Type == type);
        int All(Role role) => buildings.Count(item => item.Building.Role == role);
        var isTown = people >= TownPeople;

        // A special store comes when the general ones have too little room, as the game advises.
        int Room(Sim.Goods.Good good) => buildings.Where(item => Storage.IsStore(world, item.Entity)).Sum(item => Storage.Limit(world, item.Entity, good));
        bool IsNearlyFull(params Sim.Goods.Good[] goods) => goods.Any(good => buildings.Where(item => Storage.IsStore(world, item.Entity)).Sum(item => Storage.Held(world, item.Entity, good)) * 4 >= Room(good) * 3 && Room(good) > 0);

        // Carpentry comes some time after the town.
        var hasBeams = Knows(world, BuildingType.Farm);
        BuildingType Best(BuildingType better, BuildingType usual) => CanBrick(world, better) ? better : usual;
        bool IsForIron(BuildingType type) => Culture.PeopleOf(world).Of(type).LandNeeds != Sim.Goods.Good.None;
        var waiting = buildings.Where(item => !Storage.IsReady(world, item.Entity)).ToArray();

        // A far mine takes long, and the homes go on meanwhile.
        if (waiting.Any(item => !IsForIron(item.Building.Type)))
        {
            return null;
        }
        var beds = buildings.Sum(item => item.Building.Kind.Home?.Beds ?? 0);
        var camps = buildings.Count(item => item.Building.Role == Role.Wood && _woods.HasTree(world, item.Entity));
        (BuildingType Type, bool IsMissing)[] wishes =
        [
            (isTown ? BuildingType.WoodCamp : BuildingType.ChoppingPlace, camps < (isTown ? 2 : 1) + (people / 40)),
            (BuildingType.GatherersCamp, All(Role.Gather) == 0),
            (Best(BuildingType.Well, BuildingType.DugWell), All(Role.Water) < 1 + (people / 30)),
            (BuildingType.ClayPit, Has(BuildingType.ClayPit) == 0),
            (BuildingType.Quarry, Has(BuildingType.Quarry) == 0),
            (Best(BuildingType.EstateFarm, isTown && hasBeams ? BuildingType.Farm : BuildingType.FieldChest), (isTown ? Soil.Farms(Culture.PeopleOf(world), buildings.Select(item => item.Building)) : All(Role.Farm)) < 1 + (people / 18)),
            (BuildingType.Mill, Has(BuildingType.Mill) < 1 + (people / 90)),
            (BuildingType.Oven, All(Role.Kitchen) < 1 + (people / 45)),
            (BuildingType.ToolBench, people > 12 && Has(BuildingType.ToolBench) == 0),
            (BuildingType.Shrine, people > 14 && All(Role.Temple) == 0),
            (BuildingType.Yard, Has(BuildingType.Yard) == 0 && Supply.Goal(world, Ownership.FirstCity, Sim.Goods.Good.Wood) > Room(Sim.Goods.Good.Wood)),
            (BuildingType.Granary, Has(BuildingType.Granary) == 0 && IsNearlyFull(Sim.Goods.Good.Bread, Sim.Goods.Good.Grain)),
            (Best(BuildingType.Warehouse, BuildingType.Store), isTown && Has(BuildingType.Store) + Has(BuildingType.Warehouse) + Has(BuildingType.Granary) + Has(BuildingType.Yard) < 1 + (people / 45)),
            (BuildingType.Kiln, isTown && Has(BuildingType.Kiln) == 0),
            (BuildingType.BrickHouse, isTown && Has(BuildingType.BrickHouse) == 0),
            (BuildingType.Potter, people > 25 && HasComforts && Has(BuildingType.Potter) == 0),
            (BuildingType.Sheepfold, Coins > 0 && HasComforts && CoinRules.Pays(world) && Has(BuildingType.Sheepfold) == 0),
            (BuildingType.Weaver, Coins > 0 && HasComforts && CoinRules.Pays(world) && Has(BuildingType.Weaver) == 0),
            (BuildingType.HuntersCamp, Coins > 0 && HasComforts && CoinRules.Pays(world) && Has(BuildingType.HuntersCamp) == 0),
            (BuildingType.Market, FollowsGoals ? Has(BuildingType.Store) > 0 && Has(BuildingType.Market) == 0 : Coins > 0 ? Has(BuildingType.Market) < (people + 20) / 45 : people > 40 && Has(BuildingType.Market) == 0),
            (BuildingType.School, HasSchool && people > 25 && Has(BuildingType.School) == 0),
            (BuildingType.BlockQuarry, people > 45 && Has(BuildingType.BlockQuarry) == 0),
            (BuildingType.Temple, people > 45 && Has(BuildingType.Temple) == 0),
            (Best(BuildingType.BrickHouse, hasBeams ? BuildingType.TimberHouse : BuildingType.Hut), beds < Math.Min(MostPeople, people + 5)),

            // Nobody waits for a bed because of iron.
            (BuildingType.Mine, Has(BuildingType.Mine) == 0),
            (BuildingType.CharcoalMound, Has(BuildingType.Mine) > 0 && Has(BuildingType.CharcoalMound) == 0),
            (BuildingType.Smelter, Has(BuildingType.Mine) > 0 && Has(BuildingType.Smelter) == 0),
            (BuildingType.Smithy, Has(BuildingType.Smelter) > 0 && Has(BuildingType.Smithy) == 0),
            (BuildingType.TimberTemple, people > 40 && Has(BuildingType.TimberTemple) + Has(BuildingType.Temple) == 0),
            (BuildingType.Stable, people > 40 && Has(BuildingType.Stable) == 0),
        ];
        Amounts Cost(BuildingType type) => Culture.PeopleOf(world).Of(type).Cost;
        var next = wishes.FirstOrDefault(item => item.IsMissing && !(waiting.Length > 0 && IsForIron(item.Type)) && !_impossible.Contains(item.Type) && HasAllBut(world, Cost(item.Type)) && Knows(world, item.Type));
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
        // Even this player sees that two people at a chopping place are few for a town.
        return people >= TownPeople && Has(BuildingType.WoodCamp) < 1 && !_impossible.Contains(BuildingType.WoodCamp) ? BuildingType.WoodCamp
            : people > 30 && Has(BuildingType.Farm) < 1 ? BuildingType.Farm
            : Has(BuildingType.Hut) < MostHuts ? BuildingType.Hut
            : null;
    }

    internal static bool Build(World world, BuildingType type)
    {
        var middle = Cell.Of(Placement.TheLand(world).Start);
        var place = type switch
        {
            BuildingType.Quarry or BuildingType.BlockQuarry or BuildingType.ClayPit or BuildingType.Mine => Dig(world, middle, type),
            BuildingType.WoodCamp or BuildingType.ChoppingPlace => Forest(world, middle) is { } forest ? GrownCity.Find(world, forest, type) : null,
            _ => GrownCity.Find(world, middle, type),
        };
        if (place is null)
        {
            return false;
        }
        OrderSystem.Give(world, BuildingKinds.RoleOf(type) == Role.Farm
            ? new PlaceFarm(place.Column, place.Row, place.Turn, Farms.Suggest(world, place, CellsOf(type)), place.Type)
            : new PlaceBuilding(type, place.Column, place.Row, place.Turn));
        return BuildingKinds.RoleOf(type) != Role.Farm || Farms.Suggest(world, place, CellsOf(type)).Count >= LeastField;
    }

    // Two people work a small field, and four a large one.
    private static int CellsOf(BuildingType type) => type switch { BuildingType.FieldChest => FieldCells / 2, BuildingType.EstateFarm => FieldCells * 3 / 2, _ => FieldCells };

    // A person looks for the nearest group of trees, and not for one tree.
    private static Cell? Forest(World world, Cell middle)
    {
        var trees = world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity))).ToArray();
        return trees.OrderBy(tree => Apart(tree, middle)).Where((_, i) => i % 5 == 0)
            .Where(tree => trees.Count(other => Apart(tree, other) < Grove) >= 20).Select(tree => (Cell?)tree).FirstOrDefault();
    }

    private static Building? Dig(World world, Cell middle, BuildingType type)
    {
        var land = Placement.TheLand(world);
        var ways = new Ways();
        var ground = MaterialKinds.Of(Culture.PeopleOf(world).Of(type).Digs)!.Ground;
        return (from r in Enumerable.Range(0, land.Rows / 2)
                from c in Enumerable.Range(0, land.Columns / 2)
                let cell = new Cell(c * 2, r * 2)
                where land.GroundAt(cell.Center.X, cell.Center.Z) == ground
                orderby Apart(cell, middle)
                let place = new Building(type, cell.C, cell.R, 0)
                where Placement.Check(world, place, Ownership.FirstCity) == Refusal.None && ways.CanReach(world, middle, place.Entrance)
                select place).FirstOrDefault();
    }

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
