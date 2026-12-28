using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Measure;

/// <summary>
/// A city that already has many people, on the map of a new game. A village needs hours to grow so large, and a measure
/// cannot wait for that. It is the same one each time.
/// </summary>
internal static class GrownCity
{
    private const ulong Seed = 7;
    private const int PeopleInAHome = 5;
    private const int FieldCells = 80;
    private const int LeastField = 40;
    private const int RoadStep = 14;

    // For so many people there is one of each. The mayor of a neighbor builds with about the same numbers.
    private static readonly (BuildingType Type, int People)[] Shares =
    [
        (BuildingType.Store, 45), (BuildingType.Well, 30), (BuildingType.Bakery, 45), (BuildingType.Mill, 90),
        (BuildingType.Market, 150), (BuildingType.Temple, 150), (BuildingType.Farm, 20), (BuildingType.WoodCamp, 30), (BuildingType.HuntersCamp, 250),
        (BuildingType.Sheepfold, 60), (BuildingType.Weaver, 60),
    ];

    /// <summary>With 3, each third building stands at its own angle. With 0, all look straight to one side.</summary>
    public static int Slanted { get; set; }

    private static int _found;

    /// <param name="people">The people of the city.</param>
    /// <param name="vision">What each city sees, or null for all.</param>
    /// <param name="neighbors">How many cities the computer leads.</param>
    /// <param name="theirPeople">Each neighbor grows to so many people. With 0 it starts as in a new game.</param>
    public static World Create(int people, Vision? vision = null, int neighbors = 1, int theirPeople = 0)
    {
        var world = NewGame.Create(GameChoices.Land(Seed) with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, GameRules.Systems());
        var random = new SimRandom(Seed);
        var middle = Cell.Of(Placement.TheLand(world).Start);
        AddRoads(world, middle, people);
        Grow(world, random, Ownership.FirstCity, middle, people);
        // Some new homes are not ready, because a city never stops to build.
        for (var i = 0; i < people / 50; i++)
        {
            if (Find(world, middle, BuildingType.Hut) is { } place)
            {
                Construction.Found(world, place, false);
            }
        }
        int[] others = theirPeople == 0 ? [] : [.. Ownership.Cities(world).Skip(1)];
        foreach (var city in others)
        {
            Grow(world, random, city, Cell.Of(Ownership.Middle(world, city)), theirPeople);
        }
        foreach (var city in (int[])[Ownership.FirstCity, .. others])
        {
            foreach (var (entity, building) in Ownership.All<Building>(world, city))
            {
                Fill(world, entity, building.Type);
            }
        }
        Sights.Begin(world, vision ?? Vision.Absolute);
        return world;
    }

    private static void Grow(World world, SimRandom random, int city, Cell middle, int people)
    {
        // So many people opened each stage long ago.
        StageRules.Open(world, Culture.PeopleOf(world, city).Stages.Count - 1, city);
        AddHomes(world, random, city, middle, people);
        foreach (var (type, share) in Shares)
        {
            for (var i = 0; i < people / share; i++)
            {
                Add(world, city, middle, type);
            }
        }
    }

    /// <summary>What a player does now and then: a new home and a piece of road beside it.</summary>
    public static void Extend(World world)
    {
        var middle = Cell.Of(Placement.TheLand(world).Start);
        if (Find(world, middle, BuildingType.Hut) is not { } home)
        {
            return;
        }
        OrderSystem.Give(world, new PlaceBuilding(home.Type, home.Column, home.Row, home.Turn, Slant: home.Slant));
        var door = home.Entrance;
        OrderSystem.Give(world, new PlaceRoad(new(Enumerable.Range(0, 8).Select(i => new Cell(door.C + i, door.R)))));
    }

    // Two long roads that cross, and others beside them. The ends are not ready: each new cell of a road changes the map.
    private static void AddRoads(World world, Cell middle, int people)
    {
        var length = 12 + (people / 25);
        for (var line = -length / RoadStep; line <= length / RoadStep; line++)
        {
            for (var along = -length; along <= length; along++)
            {
                var isReady = Math.Abs(along) < length - 1;
                AddRoad(world, new(middle.C + along, middle.R + (line * RoadStep)), isReady);
                AddRoad(world, new(middle.C + (line * RoadStep), middle.R + along), isReady);
            }
        }
    }

    private static void AddRoad(World world, Cell cell, bool isReady)
    {
        var road = new Building(BuildingType.Road, cell.C, cell.R, 0);
        if (Placement.Check(world, road, Ownership.FirstCity) == Refusal.None)
        {
            Construction.Found(world, road, isReady);
        }
    }

    private static void AddHomes(World world, SimRandom random, int city, Cell middle, int people)
    {
        while (People(world, city) < people)
        {
            var home = Add(world, city, middle, random.Next(3) == 0 ? BuildingType.BrickHouse : BuildingType.Hut);
            AddFamily(world, random, city, home, Math.Min(PeopleInAHome, people - People(world, city)));
        }
    }

    /// <summary>The people of one city.</summary>
    public static int People(World world, int city = Ownership.FirstCity) => Ownership.All<Citizen>(world, city).Count;

    private static void AddFamily(World world, SimRandom random, int city, Entity home, int size)
    {
        var door = world.Get<Building>(home).Entrance.Center;
        var age = 20 + random.Next(20);
        var mother = default(Entity);
        var father = default(Entity);
        for (var i = 0; i < size; i++)
        {
            var isWoman = i == 0 || (i > 1 && random.Next(2) == 0);
            var person = Village.AddPerson(world, random, isWoman ? Sex.Female : Sex.Male, i < 2 ? age : random.Next(age - 16), door);
            Own(world, person, city);
            world.Set(person, new Resident(home.Id));
            // Nobody has the same hunger and the same tiredness: else the whole city does the same thing in one tick.
            world.Set(person, world.Get<Needs>(person) with { Food = 300 + random.Next(700), Water = 300 + random.Next(700), Sleep = 500 + random.Next(500) });
            (mother, father) = i switch { 0 => (person, father), 1 => (mother, person), _ => (mother, father) };
            if (i > 1)
            {
                world.Set(person, new Family(0, mother.Id, father.Id));
            }
        }
        if (father != default)
        {
            world.Set(mother, new Family(father.Id, 0, 0));
            world.Set(father, new Family(mother.Id, 0, 0));
        }
    }

    /// <summary>One more building at the nearest free place.</summary>
    public static Entity Add(World world, int city, Cell middle, BuildingType type)
    {
        // Better no measure than one of a smaller city.
        var place = Find(world, middle, type, city) ?? throw new InvalidOperationException($"The map has no place for a {type}.");
        if (type != BuildingType.Farm)
        {
            return Own(world, Village.Put(world, place, city), city);
        }
        var field = Farms.Suggest(world, place, FieldCells);
        var farm = Own(world, Village.Put(world, place, city), city);
        Farms.AddField(world, farm, field);
        return farm;
    }

    // The things of the player have no owner.
    private static Entity Own(World world, Entity entity, int city)
    {
        if (city != Ownership.FirstCity)
        {
            world.Set(entity, new Owner(city));
        }
        return entity;
    }

    // The nearest free place in growing squares, with a lane around it. The front looks at the middle.
    internal static Building? Find(World world, Cell middle, BuildingType type, int city = Ownership.FirstCity)
    {
        var others = world.All<Building>().Select(item => item.Component).ToArray();
        for (var ring = type == BuildingType.Farm ? 20 : 4; ring < 150; ring++)
        {
            for (var i = 0; i < 8 * ring; i += 2)
            {
                var along = (i % (2 * ring)) - ring;
                var turn = i / (2 * ring);
                var (c, r) = turn switch { 0 => (along, -ring), 1 => (ring, along), 2 => (-along, ring), _ => (-ring, -along) };
                var place = new Building(type, middle.C + c, middle.R + r, turn);
                if (others.All(other => HasLane(place, other)) && Placement.Check(world, place, city) == Refusal.None
                    && (type != BuildingType.Farm || Farms.Suggest(world, place, FieldCells).Count >= LeastField))
                {
                    var slanted = Slanted > 0 && _found++ % Slanted == 0 ? place.StandAt(place.Middle, (turn * 90) + (((ring * 37) + (i * 13)) % 90)) : place;
                    if (slanted == place || (others.All(other => HasLane(slanted, other)) && Placement.Check(world, slanted, city) == Refusal.None))
                    {
                        return slanted;
                    }
                }
            }
        }
        return null;
    }

    private static bool HasLane(Building place, Building other) => place.Bounds.HasLane(other.Bounds);

    private static void Fill(World world, Entity entity, BuildingType type)
    {
        if (!Storage.IsReady(world, entity))
        {
            return;
        }
        (Good, int)[] goods = type switch
        {
            BuildingType.Store => [(Good.Wood, 60), (Good.Stone, 60), (Good.Grain, 40), (Good.Flour, 20), (Good.Bread, 80), (Good.StoneAxe, 10), (Good.StonePick, 10), (Good.StoneFieldTools, 10)],
            BuildingType.Hut or BuildingType.BrickHouse => [(Good.Bread, 10)],
            BuildingType.Farm => [(Good.StoneFieldTools, 3)],
            BuildingType.WoodCamp => [(Good.StoneAxe, 3)],
            BuildingType.HuntersCamp => [(Good.StoneSpear, 2)],
            BuildingType.Mill => [(Good.Grain, 4)],
            BuildingType.Bakery => [(Good.Flour, 4), (Good.Bread, 12), (Good.Wood, 3)],
            _ => [],
        };
        if (goods.Length > 0)
        {
            world.Set(entity, new Stock(Amounts.Of(goods)));
        }
    }
}
