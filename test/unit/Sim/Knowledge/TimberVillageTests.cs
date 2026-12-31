using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

// The first people of a real game go from mud to timber. The stage opens by hand, because their number grows slowly.
public sealed class TimberVillageTests
{
    private const int Year = Calendar.TicksPerYear;

    private static World Town()
    {
        var world = NewGame.Create(GameChoices.Land(1), GameRules.Systems());
        world.Tick();
        StageRules.Open(world, 1);
        return world;
    }

    private static Building Place(World world, BuildingType type)
    {
        var middle = Cell.Of(Placement.TheLand(world).Start);
        var place = (from r in Enumerable.Range(-90, 180)
                     from c in Enumerable.Range(-90, 180)
                     orderby Math.Max(Math.Abs(r), Math.Abs(c))
                     select new Building(type, middle.C + c, middle.R + r, 0)).First(item => Placement.Check(world, item, Ownership.FirstCity) == Refusal.None);
        OrderSystem.Give(world, new PlaceBuilding(type, place.Column, place.Row, place.Turn));
        return place;
    }

    private static int Ready(World world, BuildingType type) => world.All<Building>().Count(item => item.Component.Type == type && Storage.IsReady(world, item.Entity));

    // Each new thing in the world gets the next number, and the people decide in the order of the numbers. So one more
    // achievement gives the same village another life, with carpentry after 2.5 to 3.3 years. The middle of five lives says how the rules are.
    [Fact, Trait("Time", "Long")]
    public void A_village_learns_carpentry_from_its_work_and_builds_the_temple_with_no_school()
    {
        const int lives = 5;
        var all = new (long Learned, long Built)[lives];
        Parallel.For(0, lives, life => all[life] = Live(life));
        Assert.True(Middle(all.Select(life => life.Learned)) < 3 * Year, $"The carpentry came late: {string.Join(", ", all)}.");
        Assert.True(Middle(all.Select(life => life.Built)) < Year, $"The temple came late: {string.Join(", ", all)}.");

        static long Middle(IEnumerable<long> times) => times.Order().ElementAt(lives / 2);
    }

    // Gives the ticks until the carpentry, and from there until the temple.
    private static (long Learned, long Built) Live(int numbers)
    {
        var world = Town();
        for (var i = 0; i < numbers; i++)
        {
            world.Create();
        }
        Place(world, BuildingType.ChoppingPlace);
        Place(world, BuildingType.WoodCamp);
        Place(world, BuildingType.Quarry);
        Place(world, BuildingType.ClayPit);

        // The slowest village: it builds only one hut after the other, and its chopping place stands where the first trees soon end.
        // A player reads that then, and a second place beside a forest brings carpentry in about 110 minutes.
        while (!KnowledgeRules.Knows(world, Piece.Carpentry))
        {
            Assert.True(world.Now < 4 * Year, "Nobody learned carpentry.");
            if (world.Now % 100 == 0 && world.All<Site>().Count == 0)
            {
                Place(world, BuildingType.Hut);
            }
            world.Tick();
        }
        var learned = world.Now;
        Place(world, BuildingType.TimberTemple);
        while (world.Now < learned + (2 * Year) && Ready(world, BuildingType.TimberTemple) == 0)
        {
            world.Tick();
        }
        Assert.Equal((1, 0), (Ready(world, BuildingType.TimberTemple), Ready(world, BuildingType.School)));
        return (learned, world.Now - learned);
    }

    [Fact, Trait("Time", "Long")]
    public void Three_huts_become_houses_of_timber_before_the_winter_and_nobody_sleeps_outside_in_it()
    {
        var world = Town();
        KnowledgeRules.Teach(world, [Piece.Carpentry]);
        Place(world, BuildingType.ChoppingPlace);
        while (Clock.SeasonOf(world.Now) != Season.Summer)
        {
            world.Tick();
        }
        var huts = world.All<Building>().Where(item => item.Component.Type == BuildingType.Hut).Select(item => item.Entity.Id).ToArray();
        var people = world.All<Citizen>().Count;
        foreach (var hut in huts)
        {
            OrderSystem.Give(world, new Replace(hut, BuildingType.TimberHouse));
        }
        while (!Clock.IsWinter(world.Now))
        {
            world.Tick();
        }
        Assert.Equal((3, 3), (huts.Length, Ready(world, BuildingType.TimberHouse)));
        while (Clock.IsWinter(world.Now))
        {
            world.Tick();
            Assert.DoesNotContain(world.All<Doing>(), item => item.Component.Act is { Deed: Deed.Sleep, Target: 0 });
        }
        Assert.True(world.All<Citizen>().Count >= people);
    }
}
