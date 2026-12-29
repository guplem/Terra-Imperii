using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;

namespace Terra.Sim.Tests.Deals;

// Two cities that know each other and have enough of everything.
internal sealed class DealTown
{
    public const int Day = Calendar.TicksPerDay;
    public static readonly (Good, int)[] Rich = [(Good.Wood, 70), (Good.Bread, 90), (Good.Stone, 40)];

    public DealTown((Good, int)[]? ours = null, (Good, int)[]? theirs = null, bool squares = true)
    {
        (Town, City, Ours, Theirs) = Neighbors.Two(ours ?? Rich, theirs ?? Rich);
        if (squares)
        {
            Square = Town.Building(BuildingType.Square, 7, 50);
            Town.Building(BuildingType.Square, 100, 50).For(Town, City);
        }
        Town.Meet(City);
        // The neighbor has things to teach.
        Town.KnowsAll(City);
        // The neighbor has something to say about all, but these tests are about deals.
        Relations.Change(World, City, 0, relation => relation with { NextOffer = 90 * Day, NextAsk = 90 * Day, NextPresent = 90 * Day });
    }

    public SmallTown Town { get; }

    public int City { get; }

    public Entity Ours { get; }

    public Entity Theirs { get; }

    public Entity Square { get; }

    public World World => Town.World;

    /// <summary>The side that gives in a test for both sides.</summary>
    public int Side(bool isOurs) => isOurs ? Ownership.FirstCity : City;

    public Entity Store(bool isOurs) => isOurs ? Ours : Theirs;

    /// <summary>Both sides said yes.</summary>
    public Entity Agree(int from, DealPart[] gives, params DealPart[] gets)
    {
        var entity = World.Create();
        World.Set(entity, new Deal(from, from == City ? 0 : City, new(gives), new(gets), DealState.Offered, World.Now));
        DealRules.Agree(World, entity, World.Get<Deal>(entity));
        return entity;
    }

    /// <summary>Goods for nothing. Our people carry them there at once.</summary>
    public static ProposeDeal Present(int city, Good good, int loads = 1) => new(city, new([DealPart.Goods(good, loads)]), DealParts.None);

    /// <summary>Everybody is healthy, so a long test is not about hunger.</summary>
    public void Run(int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            if (i % 200 == 0)
            {
                Rest();
            }
            World.Tick();
        }
    }

    public void Until(Func<bool> condition, int most)
    {
        for (var i = 0; !condition(); i++)
        {
            Xunit.Assert.True(i <= most, $"It did not happen in {most} ticks.");
            Run(1);
            if (i % 200 == 0)
            {
                Rest();
            }
        }
    }

    public void Rest()
    {
        foreach (var (person, _) in World.All<Needs>())
        {
            World.Set(person, Needs.Fresh);
        }
    }

    public Relation Feels => Town.Feels(City);

    public bool IsNews(NoticeKind kind) => World.All<Notice>().Any(item => item.Component.Kind == kind);

    /// <summary>A house of one city on the land of the other one.</summary>
    public Entity Guest(bool isOurs)
    {
        var house = isOurs ? Town.Building(BuildingType.Hut, 78, 60) : Town.Building(BuildingType.Hut, 26, 60).For(Town, City);
        Run(300);
        return house;
    }

    /// <summary>Three couples with a child each, and free homes in the other city.</summary>
    public void AddFamilies(bool isOurs)
    {
        for (var i = 0; i < 3; i++)
        {
            var c = (isOurs ? 14 : 88) + (i * 2);
            var couple = Town.Couple(c, 61);
            foreach (var person in (Entity[])[couple.Woman, couple.Man, Town.Child(c, 62, 6, couple)])
            {
                Ownership.Give(World, person, Side(isOurs));
            }
        }
        for (var i = 0; i < 4; i++)
        {
            Ownership.Give(World, Town.Building(BuildingType.Hut, (isOurs ? 80 : 6) + (i * 6), 66), Side(!isOurs));
        }
    }

    /// <summary>All of a good that a city has, also in hands and on the ground at its store.</summary>
    public int Total(Good good, int city) => Ownership.All<Stock>(World, city).Sum(item => item.Component.Held[good])
        + Ownership.All<Hands>(World, city).Sum(item => item.Component.Holds(good));

    public int InSquare(Good good) => Town.Stored(Square, good);

    public int OnTheGround(Good good) => World.All<Pile>().Where(item => item.Component.Good == good).Sum(item => item.Component.Amount);

    /// <summary>All of it in the world.</summary>
    public int Everything(Good good) => SmallTown.TotalOf(World, good);

    /// <summary>So many of our people work at the square, and all others do something else.</summary>
    public void Fix(int workers)
    {
        foreach (var (person, _) in Ownership.All<Needs>(World, 0))
        {
            if (workers-- > 0)
            {
                World.Set(person, new Terra.Sim.Work.Job(Square.Id, true));
            }
            else
            {
                World.Set(person, new Controlled());
            }
        }
    }

    /// <summary>The people of a city have nothing in their stomach.</summary>
    public void Starve(int city)
    {
        foreach (var (person, _) in Ownership.All<Needs>(World, city))
        {
            World.Set(person, Needs.Fresh with { Food = 300 });
        }
    }

    public int People(bool isOurs) => Ownership.All<Needs>(World, Side(isOurs)).Count;
}
