using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;

namespace Terra.Sim.Tests.Cities;

// Two cities on one small land. Ours is in the west and theirs in the east.
internal static class Neighbors
{
    public static int City(this SmallTown town, int c, int r, string name = "Veii")
    {
        var city = town.World.Create();
        town.World.Set(city, new City(name, SmallTown.At(c, r)));
        StageRules.Open(town.World, SmallTown.LastStage, city.Id);
        return city.Id;
    }

    public static Entity For(this Entity thing, SmallTown town, int city)
    {
        town.World.Set(thing, new Owner(city));
        return thing;
    }

    /// <summary>
    /// Our store with two people, and theirs with three people who want nothing. They have no trees, so their mayor
    /// can only build with what is in the store. Each city has a square, so messengers come and go.
    /// </summary>
    public static (SmallTown Town, int City, Entity Ours, Entity Theirs) Two((Good, int)[] ours, (Good, int)[] theirs,
        Func<int, int, Ground>? ground = null, Func<int, int, int>? height = null, bool squares = true)
    {
        var town = new SmallTown(110, ground, height);
        var city = town.City(90, 55);
        var store = town.Building(BuildingType.Store, 14, 50, 0, ours);
        var other = town.Building(BuildingType.Store, 88, 50, 0, theirs).For(town, city);
        town.Building(BuildingType.Well, 20, 50);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        if (squares)
        {
            town.Building(BuildingType.Square, 7, 50);
            town.Building(BuildingType.Square, 100, 50).For(town, city);
        }
        for (var i = 0; i < 2; i++)
        {
            town.Settler(14 + i, 58);
        }
        for (var i = 0; i < 3; i++)
        {
            town.Settler(88 + i, 58).For(town, city);
        }
        return (town, city, store, other);
    }

    /// <summary>A square for each city of an old game, near its store.</summary>
    public static void AddSquares(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            var store = Ownership.All<Building>(world, city).First(item => item.Component.Role == Role.Store).Component;
            var place = Enumerable.Range(12, 40).SelectMany(far => new Building[] { new(BuildingType.Square, store.Column, store.Row + far, 0), new(BuildingType.Square, store.Column, store.Row - far, 0) })
                .First(square => Placement.Check(world, square, city) == Refusal.None);
            Ownership.Give(world, Construction.Found(world, place, true), city);
        }
    }

    /// <summary>The player of a new game wants to talk with the neighbors. Without a square, nobody comes only to talk.</summary>
    public static void AddSquareOfTheFirst(World world)
    {
        var middle = Cell.Of(Ownership.Middle(world, Ownership.FirstCity));
        var place = Enumerable.Range(8, 30).SelectMany(far => new Building[] { new(BuildingType.Square, middle.C + far, middle.R, 0), new(BuildingType.Square, middle.C - far, middle.R, 0) })
            .First(square => Placement.Check(world, square, Ownership.FirstCity) == Refusal.None);
        Construction.Found(world, place, true);
    }

    /// <summary>A home with a fire for each city. Else nobody lives through the first winter.</summary>
    public static void Warm(this SmallTown town, int city)
    {
        town.Building(BuildingType.Hut, 14, 62, 0, (Good.Wood, 10));
        town.Building(BuildingType.Hut, 88, 62, 0, (Good.Wood, 10)).For(town, city);
    }

    public static Journey? Visitor(this SmallTown town, Stage stage = Stage.Wait) => town.World.All<Journey>()
        .Select(item => item.Component).FirstOrDefault(journey => journey.Host == Ownership.FirstCity && journey.Stage == stage);

    public static int Messenger(this SmallTown town, Purpose purpose) => town.World.All<Journey>()
        .Where(item => item.Component.Purpose == purpose && item.Component.Stage == Stage.Wait).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>Waits for the messenger, answers, and waits until the messenger is home.</summary>
    public static void Answer(this SmallTown town, Purpose purpose, Choice choice, int most = 3 * Calendar.TicksPerDay)
    {
        town.Until(() => town.Messenger(purpose) != 0, most);
        var person = town.Messenger(purpose);
        town.Order(new AnswerMessenger(person, choice));
        town.Until(() => !town.World.Has<Journey>(new(person)), Calendar.TicksPerDay);
    }

    /// <summary>The two cities already met, so no messenger comes only to greet.</summary>
    public static void Meet(this SmallTown town, int city, params RelationReason[] reasons) =>
        town.World.Set(town.World.Create(), new Relation(city, Ownership.FirstCity, new(reasons), LastMessage: 0));

    /// <summary>
    /// The cities met a year ago, so the next one can come with no cause. The town does not live through this year, because that would
    /// cost each test some seconds.
    /// </summary>
    public static void YearLater(this SmallTown town) =>
        typeof(World).GetProperty(nameof(World.Now))!.SetValue(town.World, town.World.Now + Calendar.TicksPerYear);

    /// <summary>An old city that knows its whole book. A new one knows nothing.</summary>
    public static void KnowsAll(this SmallTown town, int city)
    {
        KnowledgeSystem.Begin(town.World);
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World, city).Book.Select(row => row.Piece), city);
    }

    /// <summary>All people of a city are fresh, so that a messenger can go at the first chance. Their free time is luck.</summary>
    public static void Refresh(this SmallTown town, int city)
    {
        foreach (var (person, _) in Ownership.All<Needs>(town.World, city))
        {
            town.World.Set(person, Needs.Fresh);
        }
    }

    public static Relation Feels(this SmallTown town, int city) => Relations.Of(town.World, city, Ownership.FirstCity);

    public static int Points(this Relation relation, RelationCause cause) =>
        relation.Reasons.Items.Where(reason => reason.Cause == cause).Sum(reason => reason.Points);
}
