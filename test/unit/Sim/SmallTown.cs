using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Water;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests;

// A small flat land that a test fills by hand. It is much faster than a real map.
internal sealed class SmallTown
{
    /// <summary>A test of one building needs no fifty people first, so all stages are open. A test of the stages gives its own number.</summary>
    internal const int LastStage = 2;

    public SmallTown(int size = 64, Func<int, int, Ground>? ground = null, Func<int, int, int>? height = null,
        Func<int, int, (int Zone, int Rich)>? zones = null, Climate? climate = null, Func<int, int, int>? water = null, int stage = LastStage)
    {
        World = new World(1, GameRules.Systems());
        var count = (size + 1) * (size + 1);
        var heights = new int[count];
        var waters = new int[count];
        var grounds = new Ground[count];
        var fresh = new int[count];
        for (var i = 0; i < count; i++)
        {
            var (c, r) = (i % (size + 1), i / (size + 1));
            grounds[i] = ground?.Invoke(c, r) ?? Ground.Grass;
            var isWet = grounds[i] is Ground.River or Ground.Sea;
            heights[i] = isWet ? 3_000 : height?.Invoke(c, r) ?? 5_000;
            waters[i] = isWet ? 4_900 : water?.Invoke(c, r) ?? Land.NoWater;
        }
        if (climate != null)
        {
            // Only a town with its own rain asks how far the river is. In all others, each field has enough water.
            var wet = Enumerable.Range(0, count).Where(i => grounds[i] == Ground.River).Select(i => (C: i % (size + 1), R: i / (size + 1))).ToArray();
            for (var i = 0; i < count; i++)
            {
                fresh[i] = wet.Length == 0 ? 1_000_000 : wet.Min(at => Math.Max(Math.Abs(at.C - (i % (size + 1))), Math.Abs(at.R - (i / (size + 1))))) * Land.CellSize;
            }
        }
        var land = World.Create();
        if (climate != null)
        {
            World.Set(land, climate);
        }
        var places = zones is null ? null : Enumerable.Range(0, count).Select(i => zones(i % (size + 1), i / (size + 1))).ToArray();
        World.Set(land, new Land(
            size, size, new Position(size * 1000, size * 1000), heights, waters, grounds, fresh, places?.Select(place => place.Zone).ToArray(),
            places?.Select(place => place.Rich).ToArray()));
        StageRules.Open(World, stage);
    }

    public World World { get; }

    /// <summary>The amount of a zone. Its form comes from the constructor.</summary>
    public Entity Deposit(int zone, int units, Good good = Good.Stone, Position? heart = null)
    {
        var entity = World.Create();
        World.Set(entity, new Deposit(zone, good, units, units, heart ?? At(0, 0)));
        return entity;
    }

    public static Position At(int c, int r) => new Cell(c, r).Center;

    public Entity Building(BuildingType type, int c, int r, int turn = 0, params (Good, int)[] goods)
    {
        var entity = Construction.Found(World, new(type, c, r, turn), true);
        if (goods.Length > 0)
        {
            World.Set(entity, new Stock(Amounts.Of(goods)));
        }
        return entity;
    }

    public Entity Farm(int c, int r, int cells)
    {
        var entity = Construction.Found(World, new(BuildingType.Farm, c, r, 0), true);
        Farms.AddField(World, entity, Farms.Suggest(World, World.Get<Building>(entity), cells));
        return entity;
    }

    public Entity Site(BuildingType type, int c, int r) => Construction.Found(World, new(type, c, r, 0), false);

    public Entity Tree(int c, int r)
    {
        var tree = World.Create();
        World.Set(tree, At(c, r));
        World.Set(tree, new Tree(TreeKind.Broadleaf, 1000, 0));
        return tree;
    }

    public Entity Wild(WildType type, int c, int r)
    {
        var source = World.Create();
        World.Set(source, At(c, r));
        World.Set(source, new Wild(type, 1000, 0, WildKinds.Of(type).Most));
        return source;
    }

    public Entity Person(int c, int r, int age = 25, int strength = 50)
    {
        var person = World.Create();
        World.Set(person, At(c, r));
        World.Set(person, new Citizen(Sex.Female, Body.BornFor(age, World.Now), strength, 50, 50));
        World.Set(person, Hands.Empty);
        World.Set(person, Skills.None);
        return person;
    }

    /// <summary>Somebody whom the player sent to a store. The people of a store carry, and nobody else does it for others.</summary>
    public Entity Carrier(Entity store, int c, int r)
    {
        var person = Person(c, r);
        World.Set(person, new Job(store.Id, true, true));
        return person;
    }

    public Entity Puppet(int c, int r, int strength = 50)
    {
        var person = Person(c, r, strength: strength);
        World.Set(person, new Controlled());
        return person;
    }

    /// <summary>The city knows how to make this building.</summary>
    public void Know(BuildingType type)
    {
        // The first tick gives the city its knowledge.
        Run(1);
        KnowledgeRules.Teach(World, [KnowledgeRules.Lacks(World, type)!.Piece]);
    }

    public void Order(Order order) => OrderSystem.Give(World, order);

    public void Run(int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            World.Tick();
        }
    }

    /// <summary>Runs until the condition is true. The answer is the number of ticks.</summary>
    public int Until(Func<bool> condition, int most)
    {
        for (var i = 0; i <= most; i++)
        {
            if (condition())
            {
                return i;
            }
            World.Tick();
        }
        Assert.Fail($"It did not happen in {most} ticks.");
        return most;
    }

    /// <summary>Does one action to its end. It fails the test if the rules refuse it.</summary>
    public void Do(Entity person, Act act, int most = 2_000)
    {
        Assert.Equal(Refusal.None, ActionRules.Start(World, person, act));
        Until(() => !World.Has<Doing>(person), most);
    }

    public int Stored(Entity building, Good good) => World.Get<Stock>(building).Held[good];

    /// <summary>Every unit of the good in hands, on carts, in buildings and on the ground.</summary>
    public int Total(Good good) => TotalOf(World, good);

    public static int TotalOf(World world, Good good) =>
        world.All<Hands>().Sum(item => item.Component.Holds(good))
        + world.All<Terra.Sim.Homes.Basket>().Sum(item => item.Component.Held[good])
        + world.All<Stock>().Sum(item => item.Component.Held[good])
        + world.All<Pile>().Where(item => item.Component.Good == good).Sum(item => item.Component.Amount)
        + world.All<Carrier>().Sum(item => item.Component.Holds(good));
}
