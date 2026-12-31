using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim;

/// <summary>The first people of a new game, with their huts, a store and a small farm.</summary>
public static class Village
{
    private const int Adults = 10;
    private const int Children = 4;
    private const int Couples = 2;
    private const int FieldCells = 40;
    private const int Farthest = 20;

    internal static void Settle(World world, ulong seed, int city = Ownership.FirstCity)
    {
        // Its own numbers: the random numbers of the world start with the first tick.
        var random = new SimRandom(seed ^ 0x5E77_1E25 ^ ((ulong)city << 32));
        var middle = Cell.Of(Ownership.Middle(world, city));

        // The store is in the middle, and each front looks at it.
        var folk = Culture.PeopleOf(world, city);
        var store = Put(world, Role.Store, new(middle.C - 2, middle.R - 2 - folk.Of(folk.First(Role.Store)).Depth), 0, city);
        world.Set(store, new Stock(Useful(folk, folk.Start.InTheStore)));
        foreach (var (at, turn) in (ReadOnlySpan<(Cell, int)>)[(new(middle.C - 9, middle.R - 3), 3), (new(middle.C - 7, middle.R + 5), 2), (new(middle.C + 1, middle.R + 6), 2)])
        {
            var home = Put(world, Role.Home, at, turn, city);
            if (Useful(folk, folk.Start.InEachHome) is { Total: > 0 } food)
            {
                world.Set(home, new Stock(food));
            }
        }
        AddFarm(world, city, new(middle.C + 7, middle.R - 3));

        DigCanal(world, city);

        List<Entity> people = [];
        for (var i = 0; i < Adults + Children; i++)
        {
            var place = new Cell(middle.C - 3 + (i % 5), middle.R + (i / 5)).Center;
            // The two mothers come first. They are old enough for their children.
            var age = i < 2 * Couples ? 28 + random.Next(10) : i < Adults ? 17 + random.Next(26) : 3 + random.Next(9);
            people.Add(AddPerson(world, random, i % 2 == 0 ? Sex.Female : Sex.Male, age, place, city));
        }
        for (var i = 0; i < Couples; i++)
        {
            var (mother, father) = (people[2 * i], people[(2 * i) + 1]);
            world.Set(mother, new Family(father.Id, 0, 0));
            world.Set(father, new Family(mother.Id, 0, 0));
            for (var child = Adults + i; child < people.Count; child += Couples)
            {
                world.Set(people[child], new Family(0, mother.Id, father.Id));
            }
        }
    }

    /// <summary>Makes a person of this age. The other values come from the random numbers.</summary>
    internal static Entity AddPerson(World world, SimRandom random, Sex sex, int age, Position place, int city = Ownership.FirstCity)
    {
        var born = Body.BornFor(age, world.Now) - random.Next(Body.YearAt(age));
        // Two throws make a normal body common and an extreme one rare.
        int Value(int middle) => middle - 20 + random.Next(21) + random.Next(21);
        var person = world.Create();
        world.Set(person, place);
        Ownership.Give(world, person, city);
        world.Set(person, new Citizen(sex, born, Value(sex == Sex.Male ? 56 : 46), Value(50), Value(sex == Sex.Male ? 48 : 53)));
        world.Set(person, Hands.Empty);
        world.Set(person, Skills.None);
        LifeBook.Came(world, person);
        world.Set(person, Needs.Fresh with { Food = 600 + random.Next(400), Water = 600 + random.Next(400) });
        return person;
    }

    private static Amounts Useful(PeopleKind people, Amounts goods) =>
        GoodKinds.All.Where(people.Uses).Aggregate(Amounts.Empty, (all, good) => all.With(good, goods[good]));

    private static void AddFarm(World world, int city, Cell at)
    {
        // A farm with no soil beside it would stay without a field for the whole game.
        var wish = Culture.First(world, Role.Farm, at.C, at.R, 3, city);
        var farm = Near(world, wish, city, place => Farms.Suggest(world, place, FieldCells).Count == FieldCells)
            ?? Near(world, wish, city, place => Farms.Suggest(world, place, FieldCells).Count > 0) ?? Near(world, wish, city);
        Clear(world, farm);
        var entity = Construction.Found(world, farm, true, city);
        Farms.AddField(world, entity, Farms.Suggest(world, farm, FieldCells));
    }

    // In a dry land, the first people came where a canal already brings the river to the field. It also shows the player how.
    private static void DigCanal(World world, int city)
    {
        if (CanalRoute.ToDryFields(world, city).FirstOrDefault() is { } cells)
        {
            foreach (var cell in cells)
            {
                Clear(world, Culture.First(world, Role.Canal, cell.C, cell.R, 0, city));
            }
            Canals.Found(world, cells, true, city);
            WaterSystem.Settle(world);
        }
    }

    private static Entity Put(World world, Role role, Cell at, int turn, int city) =>
        Put(world, Culture.PeopleOf(world, city).First(role), at, turn, city);

    /// <summary>A ready building at the nearest place to the wish where it fits.</summary>
    internal static Entity Put(World world, BuildingType type, Cell at, int turn, int city = Ownership.FirstCity)
    {
        return Put(world, Leaning.Of(world, Near(world, Culture.Plan(world, type, at.C, at.R, turn, city), city), city), city);
    }

    /// <summary>A ready building exactly here.</summary>
    internal static Entity Put(World world, Building place, int city)
    {
        Clear(world, place);
        return Construction.Found(world, place, true, city);
    }

    // The nearest place where it fits, in growing squares around the wish.
    private static Building Near(World world, Building wish, int city) =>
        // Better an odd hut than no game.
        Near(world, wish, city, _ => true) ?? wish;

    private static Building? Near(World world, Building wish, int city, Func<Building, bool> isGood)
    {
        for (var ring = 0; ring <= Farthest; ring++)
        {
            for (var r = -ring; r <= ring; r++)
            {
                for (var c = -ring; c <= ring; c++)
                {
                    var place = wish with { Column = wish.Column + c, Row = wish.Row + r };
                    if (Math.Max(Math.Abs(c), Math.Abs(r)) == ring && Placement.Check(world, place, city) == Refusal.None && isGood(place))
                    {
                        return place;
                    }
                }
            }
        }
        return null;
    }

    // The first people cut these trees before the game starts.
    private static void Clear(World world, Building place)
    {
        foreach (var (tree, _) in world.All<Tree>())
        {
            if (place.Covers(Cell.Of(world.Get<Position>(tree))))
            {
                world.Destroy(tree);
            }
        }
    }
}
