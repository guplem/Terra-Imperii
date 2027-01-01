using System.Globalization;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim;
using Terra.Sim.Achievements;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// Prepares a world for a picture or a measure, before the first frame. `--scene=village` orders some buildings,
/// `--scene=first` gives the first buildings of mud and straw, and `--also=Hut` more of them,
/// `--scene=mud`, `--scene=timber` and `--scene=brick` give the same street in the three stages of the city,
/// `--scene=hamlet` gives the same ones ready and two full stores, with only carpentry learned,
/// `--scene=carts` adds a stable and heaps far away for its animals, and `--scene=stores` a full and an empty store of each special kind,
/// `--scene=town` gives forty ready ones, `--citizens=100` adds people, and `--play-for=120` runs the rules for that
/// many seconds of the game. `--scene=crossing` gives a bridge, and `--bridge=400` stops its work there.
/// `--deaths=8` lets the oldest people die after `--play-for`. `--neighbors=60` makes each other city larger. `--almost=Crafts` gives all achievements of a branch but the first one.
/// `--raid=5` begins a raid of the first neighbor, and gives us so many trained soldiers with arms. `--messengers=2` puts a messenger of so many neighbors at our square, or at our store when the city has no square.
/// `--orders=yes` gives the square of the city orders for two neighbors, with a yes and a no. `--slant=30` (or `mixed`) turns its buildings. `--hunt=Deer` gives a hunters' camp with spears, and a herd near it.
/// A scene opens the stages of the city that its buildings and its people earned long ago. `--stage=0` leaves them closed, so the rules open them, with the feast.
/// `--bring=Quarry` puts three people there, and `--bring=Temple` fills it with visitors. `--knows=Mortar,Arch` gives a scene some knowledge.
/// </summary>
internal static partial class Demo
{
    private static readonly (BuildingType Type, int East, int South, int Turn)[] Village =
    [
        (BuildingType.WoodCamp, -20, 14, 3), (BuildingType.Hut, -14, 6, 3), (BuildingType.Hut, 9, 9, 2),
        (BuildingType.DugWell, 4, 2, 0), (BuildingType.Mill, 12, -14, 0), (BuildingType.Bakery, 3, -18, 0),
        (BuildingType.Hut, -15, -4, 3), (BuildingType.Quarry, 0, 0, 0),
    ];

    // All that mud and straw can make, around the first huts.
    private static readonly (BuildingType Type, int East, int South, int Turn)[] First =
    [
        (BuildingType.DugWell, 4, 2, 0), (BuildingType.Shrine, -4, -12, 0), (BuildingType.ToolBench, 12, 8, 0), (BuildingType.Hut, -2, 14, 2),
        (BuildingType.GatherersCamp, 14, -8, 0), (BuildingType.ChoppingPlace, -14, 8, 1), (BuildingType.Hut, 6, 16, 2),
        (BuildingType.Oven, -14, -4, 0), (BuildingType.Potter, 4, -10, 0), (BuildingType.ClayPit, 0, 0, 0),
    ];

    // The scenes show a village that worked for some time. With the goods of a new game, its sites would wait for stone.
    private static readonly Amounts Saved = Amounts.Of(
        (Good.Wood, 40), (Good.Straw, 30), (Good.Stone, 60), (Good.Grain, 24), (Good.Flour, 6), (Good.Bread, 30), (Good.StoneAxe, 5), (Good.StonePick, 3), (Good.WoodSpade, 2), (Good.WoodFieldTools, 2), (Good.StoneFieldTools, 6));

    private const int TownStage = 1;

    // Time for the robot to click a person whom it brought.
    private const int SecondsToStay = 30;

    public static void Prepare(SimWorld world)
    {
        if (Arguments.Value("almost") is { } branch)
        {
            foreach (var kind in AchievementKinds.Of(Enum.Parse<Branch>(branch)).Skip(1))
            {
                world.Set(world.Create(), new Earned(kind.Achievement, 0));
            }
        }
        static double Number(string name) => double.Parse(Arguments.Value(name) ?? "0", CultureInfo.InvariantCulture);
        GrowNeighbors(world, (int)Number("neighbors"));
        Raid(world, (int)Number("raid"));
        Prepare(world, Arguments.Value("scene"), (int)Number("citizens"), Number("play-for"), (int)Number("deaths"));
    }

    /// <summary>Gives each other city this number of people and the buildings for them.</summary>
    public static void GrowNeighbors(SimWorld world, int people)
    {
        foreach (var city in people > 0 ? Ownership.Cities(world).Skip(1) : [])
        {
            AddPeople(world, people, city);
            OpenStages(world, city, TownStage);
            AddTown(world, city);
        }
    }

    /// <param name="world">A new game.</param>
    /// <param name="scene">"first", "mud", "timber", "brick", "village", "hamlet", "carts", "stores", "far", "town", "crossing" or null.</param>
    /// <param name="people">The number of people, or 0 for the normal one.</param>
    /// <param name="seconds">How long the rules run before the first picture.</param>
    /// <param name="deaths">So many of the oldest people die after that, and the rules run until each one has a stone.</param>
    public static void Prepare(SimWorld world, string? scene, int people, double seconds, int deaths = 0)
    {
        AddPeople(world, people, Ownership.FirstCity);
        OpenStages(world, Ownership.FirstCity, scene switch { "town" or "crossing" or "brick" => Culture.PeopleOf(world).Stages.Count - 1, "mud" or "timber" or "village" or "hamlet" or "carts" or "far" or "stores" => TownStage, _ => 0 });
        var rules = world.Copy(GameRules.Systems());
        if (scene is not (null or "first"))
        {
            // A town cuts beams. The first tick gives the city its knowledge.
            rules.Tick();
            KnowledgeRules.Teach(rules, [Piece.Carpentry]);
        }
        if (scene is "mud" or "timber" or "brick")
        {
            AddStreet(rules, place => scene == "mud" ? place.Mud : scene == "timber" ? place.Timber : place.Brick);
        }
        if (scene == "first")
        {
            Order(rules, First);
            if (Arguments.Value("also") is { } later)
            {
                Order(rules, later.Split(',').Select((type, i) => (Enum.Parse<BuildingType>(type), -12 + (12 * i), 24, 0)));
            }
            Finish(rules);
            foreach (var (hearth, building) in rules.Ours<Building>().Where(item => Terra.Sim.Work.WorkFire.IsNeeded(item.Component.Kind)))
            {
                // Their fires burn in the first minute.
                rules.Set(hearth, new Stock(building.Kind.In.Times(4).With(Good.Wood, 3)));
            }
        }
        if (scene is null && Arguments.Value("also") is { } alone)
        {
            Order(rules, [(Enum.Parse<BuildingType>(alone), 0, 14, 0)]);
            Finish(rules);
        }
        if (scene is "village" or "hamlet" or "town" or "carts" or "far" or "stores")
        {
            rules.Set(Ownership.All<Building>(rules, Ownership.FirstCity).First(item => item.Component.Role == Role.Store).Entity, new Stock(Saved));
            Order(rules, Village);
            Road(rules, scene == "town" ? 24 : 9);
            rules.Tick();
        }
        if (scene is "hamlet" or "carts" or "far" or "stores")
        {
            Order(rules, [(BuildingType.Store, 14, 2, 1), (BuildingType.ToolBench, 2, 14, 0)]);
            if (Arguments.Value("also") is { } more)
            {
                var type = Enum.Parse<BuildingType>(more);
                KnowledgeRules.Teach(rules, new[] { KnowledgeRules.Lacks(rules, type) }.OfType<PieceKind>().Select(kind => kind.Piece));
                Order(rules, [(type, 28, -8, 0)]);
            }
            Finish(rules);
            foreach (var (building, _) in rules.Ours<Building>().Where(item => item.Component.Role == Role.Store))
            {
                rules.Set(building, new Stock(Amounts.Of((Good.Wood, 80), (Good.Stone, 60), (Good.Grain, 30), (Good.Bread, 30), (Good.StoneAxe, 3), (Good.StonePick, 2), (Good.WoodFieldTools, 3))));
            }
            foreach (var (building, _) in rules.Ours<Building>().Where(item => item.Component.Type == BuildingType.ToolBench))
            {
                rules.Set(building, new Stock(Amounts.Of((Good.Wood, 3), (Good.Stone, 2), (Good.StoneAxe, 1), (Good.StonePick, 1), (Good.WoodSpade, 1), (Good.WoodFieldTools, 1), (Good.StoneFieldTools, 1))));
            }
        }
        if (scene == "carts")
        {
            DemoCarts.Order(rules, LeanOf(0));
            Finish(rules);
            DemoCarts.Fill(rules);
        }
        if (scene == "stores")
        {
            DemoStores.Prepare(rules, () => Finish(rules));
        }
        if (scene == "far")
        {
            DemoFar.Prepare(rules, () => Finish(rules));
        }
        if (scene == "town")
        {
            // A town of this size learned its large buildings long ago.
            TeachFor(rules, [BuildingType.BrickHouse, BuildingType.Temple, BuildingType.Market, BuildingType.BlockQuarry]);
            Order(rules, [(BuildingType.BrickHouse, -26, -6, 0), (BuildingType.Temple, 24, 0, 0), (BuildingType.Market, 14, 22, 0), (BuildingType.Sheepfold, 20, -18, 0), (BuildingType.Weaver, 14, 8, 0)]);
            for (var i = 0; i < 26; i++)
            {
                var type = (i % 6) switch { 1 => BuildingType.Farm, 3 => BuildingType.Store, 5 => BuildingType.Bakery, _ => BuildingType.Hut };
                Order(rules, [(type, (i % 7 * 11) - 34, (i / 7 * 13) - 30, i % 4)]);
                rules.Tick();
            }
            // The last one, so all others keep their place in the pictures.
            Order(rules, [(BuildingType.School, 34, 14, 0), (BuildingType.BlockQuarry, 0, 0, 0)]);
            if (Arguments.Value("also") is { } more)
            {
                var types = more.Split(',').Select(Enum.Parse<BuildingType>).ToArray();
                TeachFor(rules, types);
                Order(rules, types.Select((type, i) => (type, -12 - (16 * i), 8 + (i == 0 ? 0 : 34), 0)));
            }
            Finish(rules);
        }
        if (scene == "crossing")
        {
            DemoBridge.Order(rules, int.Parse(Arguments.Value("bridge") ?? "1000", CultureInfo.InvariantCulture));
        }
        DemoHunt.Prepare(rules, () => Finish(rules));
        if (Arguments.Value("knows") is { } pieces)
        {
            KnowledgeRules.Teach(rules, pieces.Split(',').Select(Enum.Parse<Piece>));
        }
        AddBricks(rules);
        foreach (var (market, building) in rules.Ours<Building>().Where(item => Terra.Sim.Money.Shops.Sells(rules, item.Entity)))
        {
            // The tables of the scene are full, so the pay begins with the first seller.
            rules.Set(market, new Stock(Amounts.Of((Good.Bread, building.Kind.Counter))));
        }
        if (Arguments.Value("neighbors-know") is { } theirs)
        {
            foreach (var city in Ownership.Cities(rules).Where(city => city != Ownership.FirstCity))
            {
                KnowledgeRules.Teach(rules, theirs.Split(',').Select(Enum.Parse<Piece>), city);
            }
        }
        Greet(rules, int.Parse(Arguments.Value("messengers") ?? "0", CultureInfo.InvariantCulture));
        for (var i = 0; i < seconds * SimWorld.TicksPerSecond; i++)
        {
            rules.Tick();
        }
        Offer(rules);
        FillSquare(rules);
        Bury(rules, deaths);
        if (Arguments.Value("bring") is { } place)
        {
            Bring(rules, Enum.Parse<BuildingType>(place));
        }
        DemoLack.Finish(world, rules);
    }

    private static void TeachFor(SimWorld world, IEnumerable<BuildingType> types) =>
        KnowledgeRules.Teach(world, types.Select(type => KnowledgeRules.Lacks(world, type)).OfType<PieceKind>().Select(kind => kind.Piece).Distinct());

    // The one with the longest story dies last, so a robot finds that grave first.
    private static void Bury(SimWorld world, int deaths)
    {
        foreach (var person in world.Ours<Needs>().Select(item => item.Entity).OrderBy(person => world.Get<Citizen>(person).Born).Take(deaths)
            .OrderBy(person => Sim.Lives.Life.Of(world, person).Lines.Count).ToList())
        {
            Deaths.Die(world, person, DeathCause.Cold);
        }
        while (world.All<Sim.Lives.Grave>().Any(item => item.Component.Laid == 0))
        {
            world.Tick();
        }
    }

    // Nobody works at a place when the city has enough of its good, and a robot has no time for a long walk.
    private static void Bring(SimWorld world, BuildingType type)
    {
        var (place, building) = world.All<Building>().First(item => item.Component.Type == type);
        if (PastimeKinds.In(building.Builders, building.Kind) is { } pastime && building.Kind.Guests is { } guests)
        {
            // One on each place, so a picture shows if all of them have room. A cloud machine draws slowly, so they stay for ten minutes.
            foreach (var other in world.All<Visit>().Where(item => item.Component.At == place.Id).Select(item => item.Entity).ToArray())
            {
                world.Remove<Visit>(other);
                world.Remove<Doing>(other);
            }
            const int stay = 20 * SecondsToStay * SimWorld.TicksPerSecond;
            var number = 0;
            foreach (var person in world.All<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now)).Take(guests.Places).Select(item => item.Entity).ToArray())
            {
                world.Set(person, building.Entrance.Center);
                world.Set(person, new Visit(pastime.Deed, place.Id, number++, 1));
                world.Set(person, new Doing(Act.Visit(pastime.Deed, place, stay), world.Now, world.Now + stay));
            }
            return;
        }
        var middle = building.Middle;
        foreach (var person in world.All<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now)).Take(3).Select(item => item.Entity).ToArray())
        {
            world.Set(person, middle);
            world.Set(person, new Doing(Act.Wait(SecondsToStay * SimWorld.TicksPerSecond), world.Now, world.Now + (SecondsToStay * SimWorld.TicksPerSecond)));
        }
    }

    // `--slant=30` turns each building of the scene by so many degrees, and `--slant=mixed` gives each one its own angle.
    private static int LeanOf(int number) => Arguments.Value("slant") switch
    {
        null => 0,
        "mixed" => new[] { 10, 30, 45, 77, 62, 21 }[((number % 6) + 6) % 6],
        var degrees => int.Parse(degrees, CultureInfo.InvariantCulture),
    };

    /// <summary>The nearest place to a wish where the building fits.</summary>
    public static Draft? Near(SimWorld world, BuildingType type, int east, int south, int turn, int farthest = 60, int lean = 0)
    {
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        for (var ring = 0; ring <= farthest; ring++)
        {
            for (var i = 0; i < Math.Max(1, ring * 8); i++)
            {
                var (c, r) = OnRing(ring, i);
                var draft = Draft.At(world, type, new Cell(start.C + east + c, start.R + south + r).Center, turn, lean);
                if (draft.Fits)
                {
                    return draft;
                }
            }
        }
        return null;
    }

    private static (int C, int R) OnRing(int ring, int i)
    {
        var (side, along) = ring == 0 ? (0, 0) : (i / (ring * 2), (i % (ring * 2)) - ring);
        return side switch { 0 => (along, -ring), 1 => (ring, along), 2 => (-along, ring), _ => (-ring, -along) };
    }

    private static void Order(SimWorld world, IEnumerable<(BuildingType Type, int East, int South, int Turn)> wishes)
    {
        foreach (var (type, east, south, turn) in wishes)
        {
            var draft = DigGround.Needs(world, type) ? OnMaterial(world, type) : Near(world, type, east, south, turn, lean: LeanOf(east + (3 * south)));
            if (draft is null)
            {
                Godot.GD.PushWarning($"The scene has no place for {type} near {east}, {south}.");
                continue;
            }
            OrderSystem.Give(world, draft.Order);
            world.Tick();
        }
    }

    // The stone and the clay are far from the first village, so a wish near the village would find no place.
    private static Draft? OnMaterial(SimWorld world, BuildingType type)
    {
        var ground = new DigGround(world, type);
        ground.Look(world.All<SimLand>()[0].Component.Start).Wait();
        return ground.Nearest is { } place ? Draft.At(world, place.Type, place.Middle, place.Turn) : null;
    }

    private static void Road(SimWorld world, int length)
    {
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        OrderSystem.Give(world, Draft.Road(world, new(start.C - length, start.R + 3), new(start.C + (length / 2), start.R + 2)).Order);
        OrderSystem.Give(world, Draft.Road(world, new(start.C, start.R - 1), new(start.C, start.R + 12)).Order);
    }

    // A scene shows a city that worked for some time, so nobody celebrates its step now.
    private static void OpenStages(SimWorld world, int city, int least)
    {
        var most = Arguments.Value("stage") is { } wanted ? int.Parse(wanted, CultureInfo.InvariantCulture) : int.MaxValue;
        var earned = Culture.PeopleOf(world, city).Stages.Index().Last(stage => stage.Item.People <= StageRules.People(world, city)).Index;
        StageRules.Open(world, Math.Min(most, Math.Max(least, earned)), city);
    }

    private static void AddPeople(SimWorld world, int count, int city)
    {
        var models = Ownership.All<Citizen>(world, city);
        for (var i = models.Count; i < count; i++)
        {
            var (model, citizen) = models[i % models.Count];
            var at = world.Get<Position>(model);
            var person = world.Create();
            world.Set(person, new Position(at.X + (i % 11 * 900) - 4_500, at.Z + (i / 11 * 700)));
            world.Set(person, citizen);
            world.Set(person, Hands.Empty);
            world.Set(person, Skills.None);
            world.Set(person, Needs.Fresh);
            world.Set(person, Sim.Lives.Life.Of(world, model));
            if (city != Ownership.FirstCity)
            {
                world.Set(person, new Owner(city));
            }
        }
    }

    // The buildings that a neighbor of this size would have. With a square of ours, it has one too, so it can send an offer with goods.
    private static void AddTown(SimWorld world, int city)
    {
        var rules = world.Copy(GameRules.Systems());
        var (start, middle) = (Cell.Of(world.All<SimLand>()[0].Component.Start), Cell.Of(Ownership.Middle(world, city)));
        for (var i = 0; i < (Arguments.Value("also") == nameof(BuildingType.Square) ? 17 : 16); i++)
        {
            var type = (i % 8) switch { _ when i == 16 => BuildingType.Square, 1 => BuildingType.Farm, 3 => BuildingType.Mill, 5 => BuildingType.Bakery, 7 => Culture.PeopleOf(rules, city).First(Role.Water), _ => BuildingType.Hut };
            if (Near(rules, type, middle.C - start.C + (i % 5 * 10) - 22, middle.R - start.R + (i / 5 * 11) - 16, i % 4, lean: LeanOf(i)) is { } draft)
            {
                OrderSystem.Give(rules, draft.Order, 0, city);
                rules.Tick();
            }
        }
        Finish(rules);
        world.Become(rules.Copy([]));
    }

    // Every site is ready at once. The rules never do this.
    private static void Finish(SimWorld world)
    {
        foreach (var (site, _) in world.All<Site>())
        {
            world.Remove<Site>(site);
            world.Remove<WorkDone>(site);
            world.Remove<Stock>(site);
            if (!world.Get<Building>(site).Kind.Open)
            {
                var isStore = world.Get<Building>(site).Type == BuildingType.Store;
                world.Set(site, isStore ? new Stock(Amounts.Of((Good.Wood, 40), (Good.Stone, 30), (Good.Grain, 20), (Good.Bread, 30), (Good.Wool, 24), (Good.Clothes, 40), (Good.Pot, 12), (Good.Meat, 8))) : Stock.Empty);
            }
        }
    }
}
