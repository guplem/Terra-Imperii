using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Families;

/// <summary>New families come to a good city, and unhappy families go away. They walk over the edge of the map.</summary>
public sealed class MigrationSystem(Ways ways) : ISystem
{
    /// <summary>The ticks between two moments when a family can come.</summary>
    internal const int ArrivalInterval = 600;
    private const int DepartureInterval = 300;
    private const int DepartureOdds = 3;

    /// <summary>
    /// A family goes away when an adult is very unhappy for this time. The winter does not count: nobody walks into the snow, and a
    /// whole town with no fire would leave in the middle of it. In spring, they have time to forget the cold.
    /// </summary>
    public const int Patience = Calendar.TicksPerDay * 3 / 2;

    /// <summary>The part of <see cref="Patience"/> that is over for somebody who is unhappy since then.</summary>
    internal static long Waited(long now, long since) => Clock.WarmTicks(now) - Clock.WarmTicks(since);

    public void Tick(World world)
    {
        foreach (var (person, leaving) in world.All<Leaving>())
        {
            if (Cell.Of(world.Get<Position>(person)) == Cell.Of(leaving.Exit) || world.Now - leaving.Since > Calendar.TicksPerDay)
            {
                Deaths.DropAll(world, person, world.Get<Position>(person));
                Purses.TakeAway(world, person);
                world.Destroy(person);
            }
        }
        foreach (var city in Ownership.Cities(world))
        {
            if (world.Now % DepartureInterval == DepartureInterval / 2)
            {
                Leave(world, city);
            }
            if (world.Now > 0 && world.Now % ArrivalInterval == 0 && !Clock.IsWinter(world.Now))
            {
                Arrive(world, city);
            }
        }
    }

    // One family at a time, so that the others get more food, and the player has time.
    private void Leave(World world, int city)
    {
        foreach (var unit in FamilyUnits.All(world, city))
        {
            // Nobody leaves without the body that the player leads, and the rules do not take it away.
            var isFedUp = !unit.Any(world.Has<Controlled>) && unit.Any(person => Mood.Of(world, person) is { LowSince: >= 0 } mood
                && !Clock.IsWinter(world.Now) && Waited(world.Now, mood.LowSince) >= Patience);
            if (!isFedUp || world.Random.Next(DepartureOdds) != 0 || Gate(world, ways, city) is not { } gate)
            {
                continue;
            }
            var home = world.TryGet<Resident>(unit[0], out var resident) ? resident.Home : 0;
            foreach (var person in unit)
            {
                world.Remove<Job>(person);
                world.Remove<Resident>(person);
                world.Remove<Errand>(person);
                world.Remove<Journey>(person);
                world.Set(person, new Leaving(gate.Center, world.Now));
            }
            CityLog.Change(world, city, log => log with { Left = log.Left + unit.Count });
            News.Report(world, NoticeKind.FamilyLeft, Severity.Warning, world.Get<Position>(unit[0]), unit[0].Id, unit.Count, city, then: home);
            return;
        }
    }

    private void Arrive(World world, int city)
    {
        // Nobody moves to a city whose neighbors do not talk to it.
        if (Ownership.All<Needs>(world, city).Count == 0 || Relations.IsShunned(world, city))
        {
            return;
        }
        // The size of the family is known only when somebody comes, so a small home gets a small family.
        var beds = new HomeList(world, city).RoomWithFood(city);
        if (beds < 2 || Chance(world, city) is not (> 0 and var chance) || world.Random.Next(100) >= chance)
        {
            return;
        }
        var children = Math.Min(beds - 2, world.Random.Next(3));
        if (new HomeList(world, city).HomeWithFood(city, 2 + children) is not { } place || Gate(world, ways, city) is not { } gate)
        {
            return;
        }
        var home = (Home: place, Building: world.Get<Building>(place));
        var age = 20 + world.Random.Next(12);
        var mother = Add(world, Sex.Female, age, gate, home.Home);
        var father = Add(world, Sex.Male, age + world.Random.Next(6), gate, home.Home);
        world.Set(mother, new Family(father.Id, 0, 0));
        world.Set(father, new Family(mother.Id, 0, 0));
        for (var i = 0; i < children; i++)
        {
            var child = Add(world, world.Random.Next(2) == 0 ? Sex.Female : Sex.Male, 2 + world.Random.Next(age - 18), gate, home.Home);
            world.Set(child, new Family(0, mother.Id, father.Id));
        }
        CityLog.Change(world, city, log => log with { Arrived = log.Arrived + 2 + children });
        Statistics.Add(world, city, Statistic.PeopleArrived, 2 + children);
        News.Report(world, NoticeKind.FamilyCame, Severity.Info, home.Building.Entrance.Center, mother.Id, 2 + children, city, then: father.Id);
    }

    /// <summary>How often a family comes when a home is free, in percent of the moments when one can come. A good mood brings more.</summary>
    internal static int Chance(World world, int city) => IsGoodPlace(world, city) ? (25 + Mood.Average(world, city)) * Money.CoinMood.StillCome(world, city) / 100 : 0;

    /// <summary>A couple would come here if it had a home.</summary>
    internal static bool IsGoodPlace(World world, int city) =>
        Growth.Families(world, city).All(need => need.IsMet || need.Part == GrowthPart.Beds);

    private static Entity Add(World world, Sex sex, int age, Cell gate, Entity home)
    {
        var person = Village.AddPerson(world, world.Random, sex, age, gate.Center, Ownership.Of(world, home));
        world.Set(person, new Resident(home.Id));
        return person;
    }

    /// <summary>The nearest place at the edge of the map with a way to the city.</summary>
    internal static Cell? Gate(World world, Ways ways, int city)
    {
        var land = Placement.TheLand(world);
        var start = Cell.Of(Ownership.Middle(world, city));
        Cell? best = null;
        var nearest = int.MaxValue;
        void See(Cell cell)
        {
            var apart = Math.Abs(cell.C - start.C) + Math.Abs(cell.R - start.R);
            if (apart < nearest && land.StepCost(cell.C, cell.R) > 0 && ways.CanReach(world, start, cell))
            {
                (best, nearest) = (cell, apart);
            }
        }
        for (var c = 0; c < land.Columns; c++)
        {
            See(new(c, 0));
            See(new(c, land.Rows - 1));
        }
        for (var r = 0; r < land.Rows; r++)
        {
            See(new(0, r));
            See(new(land.Columns - 1, r));
        }
        return best;
    }
}
