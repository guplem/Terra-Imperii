using System.Globalization;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// Plays first villages with no order for some hours of play, and prints how many people live there after each hour. Hours mean
/// the same in each version, and years do not: so it compares two calendars.
/// </summary>
internal static class Hours
{
    private const int Hour = 60 * 60 * World.TicksPerSecond;
    private const int Look = 50;

    public static void Print(int lands, int first, int hours, bool hasAll, bool isTown)
    {
        var villages = new Village[lands];
        Parallel.For(0, lands, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, at => villages[at] = Live((ulong)(first + at), hours, isTown));
        if (hasAll)
        {
            Console.WriteLine("| Land | Start, and after each hour | Fewest | Hunger | Thirst | Cold | Old age | Left | Born | Least food, days | Logs for each home when each winter begins | Coldest home |");
            Console.WriteLine("| --: | --- | --: | --: | --: | --: | --: | --: | --: | --: | --- | --: |");
            foreach (var it in villages)
            {
                Console.WriteLine($"| {it.Land} | {string.Join(' ', it.People)} | {it.Fewest} | {it.Log.DiedOfHunger} | {it.Log.DiedOfThirst} | {it.Log.DiedOfCold} | {it.Log.DiedOfAge} | {it.Log.Left} | {it.Log.Born} | "
                    + $"{StartCheck.Days(it.LeastFood)} | {string.Join(' ', it.Wood)} | {it.Coldest} |");
            }
        }
        string Mean(Func<Village, double> of) => villages.Average(of).ToString("0.0", CultureInfo.InvariantCulture);
        int Sum(Func<CityLog, int> of) => villages.Sum(it => of(it.Log));
        Console.WriteLine($"{lands} lands (from {first}), {hours} hours, {Calendar.DaysPerYear} days in a year{(isTown ? ", a good player" : ", no orders")}.");
        Console.WriteLine($"People: {string.Join(' ', Enumerable.Range(0, hours + 1).Select(hour => Mean(it => it.People[hour])))}");
        Console.WriteLine($"Died of hunger {Sum(log => log.DiedOfHunger)}, thirst {Sum(log => log.DiedOfThirst)}, cold {Sum(log => log.DiedOfCold)}, age {Sum(log => log.DiedOfAge)}. Went away {Sum(log => log.Left)}. Born {Sum(log => log.Born)}.");
        Console.WriteLine($"Below half of the start: {string.Join(' ', villages.Where(it => it.Fewest * 2 < it.People[0]).Select(it => it.Land))}");
        Console.WriteLine($"Least food after the first hour: {StartCheck.Days(villages.Min(it => it.LeastFood))} days, mean of the lands {Mean(it => it.LeastFood / 100.0)}. Hash {villages.Aggregate(0UL, (all, it) => (all * 31) + it.Hash):x16}");
    }

    private static Village Live(ulong land, int hours, bool isTown)
    {
        var world = StartCheck.Village(land);
        var player = isTown ? new Player(true) : null;
        int Count() => Ownership.All<Needs>(world, Ownership.FirstCity).Count;
        List<int> people = [Count()];
        List<string> wood = [];
        var (fewest, food, coldest) = (people[0], int.MaxValue, 0);
        while (world.Now < (long)hours * Hour)
        {
            player?.Tick(world);
            var wasWinter = Clock.IsWinter(world.Now);
            world.Tick();
            if (!wasWinter && Clock.IsWinter(world.Now))
            {
                wood.Add((Pantry.Wood(world) / (double)Math.Max(1, Ownership.All<Household>(world, Ownership.FirstCity).Count)).ToString("0", CultureInfo.InvariantCulture));
            }
            if (world.Now % Look == 0)
            {
                fewest = Math.Min(fewest, Count());
                food = world.Now > Hour && Count() > 0 ? Math.Min(food, Pantry.FoodDays(world)) : food;
                coldest = Clock.IsWinter(world.Now) ? Math.Max(coldest, Ownership.All<Household>(world, Ownership.FirstCity).Count(home => !Hearth.HasFuel(world, home.Entity))) : coldest;
            }
            if (world.Now % Hour == 0)
            {
                people.Add(Count());
            }
        }
        return new(land, people, fewest, CityLog.Of(world), food, wood, coldest, world.StateHash());
    }

    private sealed record Village(ulong Land, List<int> People, int Fewest, CityLog Log, int LeastFood, List<string> Wood, int Coldest, ulong Hash);
}
