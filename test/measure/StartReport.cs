using System.Globalization;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Living;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>Plays the villages of <see cref="StartCheck"/> and says pass or fail. Then it prints the numbers of a town, which decide nothing.</summary>
internal static class StartReport
{
    /// <summary>The ticks of a minute at the normal speed.</summary>
    private const double Minute = 60 * World.TicksPerSecond;

    /// <returns>True when the start feeds itself.</returns>
    public static bool Print(int lands, int first, int years, int townYears, bool hasAll)
    {
        ulong[] numbers = [.. Enumerable.Range(first, lands).Select(land => (ulong)land)];
        var villages = new StartLife[lands];
        var towns = new Town[lands];
        // The towns are the slow games, so they begin first. Then no core waits for the last one.
        Parallel.For(0, townYears > 0 ? 2 * lands : lands, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, game =>
        {
            var at = game % lands;
            if (townYears > 0 && game < lands)
            {
                towns[at] = PlayTown(numbers[at], townYears);
            }
            else
            {
                villages[at] = StartCheck.Live(StartCheck.Village(numbers[at]), numbers[at], years);
            }
        });
        Console.WriteLine($"A village where nobody gives an order, on {lands} lands (from {first}) for {years} years.");
        Console.WriteLine();
        Console.WriteLine("| Land | People at the start | At the end | Born | Went away | Hunger | Thirst | Cold | Old age | Least food after year 1, days | Mean | Most | Goods on the ground in each year |");
        Console.WriteLine("| --- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --- |");
        foreach (var life in hasAll ? villages : [])
        {
            Row($"{life.Land}", [life]);
        }
        Row("all", villages);
        if (townYears > 0)
        {
            PrintTowns(towns, townYears);
        }
        Console.WriteLine();
        var faults = StartCheck.Faults(villages);
        foreach (var fault in faults)
        {
            Console.WriteLine($"- {fault}");
        }
        Console.WriteLine(faults.Count == 0
            ? "PASS: the start feeds its first people, and nobody has to give an order."
            : "FAIL: the first people cannot live well from what the start gives. The lines above say where and why.");
        return faults.Count == 0;
    }

    private static void Row(string name, StartLife[] lives)
    {
        int Sum(Func<CityLog, int> of) => lives.Sum(life => of(life.Log));
        var ground = Enumerable.Range(0, lives[0].OnGround.Count).Select(year => Text(lives.Average(life => life.OnGround[year]), "0"));
        Console.WriteLine($"| {name} | {lives.Sum(life => life.First)} | {lives.Sum(life => life.Last)} | {Sum(log => log.Born)} | {Sum(log => log.Left)} | "
            + $"{Sum(log => log.DiedOfHunger)} | {Sum(log => log.DiedOfThirst)} | {Sum(log => log.DiedOfCold)} | {Sum(log => log.DiedOfAge)} | "
            + $"{(lives.Min(life => life.Food.Least) is var least and < int.MaxValue ? StartCheck.Days(least) : "")} | {StartCheck.Days((int)lives.Average(life => life.Food.Mean))} | {StartCheck.Days(lives.Max(life => life.Food.Most))} | {string.Join(" ", ground)} |");
    }

    private static void PrintTowns(Town[] towns, int years)
    {
        TownFlow[] flows = [.. towns.Select(town => town.Flow)];
        (BuildingType Type, long Ticks)[] sites = [.. flows.SelectMany(flow => flow.Sites)];
        double looks = Math.Max(1, flows.Sum(flow => flow.Looks));
        double loads = Math.Max(1, flows.Sum(flow => flow.Loads));
        var days = Math.Max(1, flows.Sum(flow => flow.AdultTicks) / (double)Calendar.TicksPerDay);
        Console.WriteLine();
        Console.WriteLine($"A town of a good player on the same lands for {years} years. It decides nothing. Compare it before and after a change of the work.");
        Console.WriteLine();
        Console.WriteLine("| What | Number |");
        Console.WriteLine("| --- | --: |");
        Line("People at the end, in a mean town", Text(towns.Average(town => town.People)));
        Line("Dead of hunger, thirst and cold, in all towns", string.Join(", ", new Func<CityLog, int>[] { log => log.DiedOfHunger, log => log.DiedOfThirst, log => log.DiedOfCold }.Select(of => towns.Sum(town => of(town.Log)))));
        Line("A workshop with too few goods, % of the time by day when it could work", Text(flows.Sum(flow => flow.Waiting) * 100 / looks));
        Line("The same, while the goods lay free at another place, %", Text(flows.Sum(flow => flow.WaitingForCarry) * 100 / looks));
        Line("The way of a load, metres", Text(flows.Sum(flow => flow.Metres) / loads));
        Line("Loads that an adult carries in a day", Text(flows.Sum(flow => flow.Loads) / days));
        Line($"From the order to the ready building, minutes, mean of {sites.Length}", Minutes(sites));
        (BuildingType Type, long Ticks)[] huts = [.. sites.Where(site => site.Type == BuildingType.Hut)];
        Line($"The same for a hut, mean of {huts.Length}", Minutes(huts));
        Line("Sites that were not ready at the end, in all towns", $"{flows.Sum(flow => flow.OpenSites)}");
        Line("How often an adult goes to work for another place, in a day", Text(flows.Sum(flow => flow.Changes) / days));
    }

    private static void Line(string what, string number) => Console.WriteLine($"| {what} | {number} |");

    private static string Minutes((BuildingType Type, long Ticks)[] sites) => sites.Length == 0 ? "" : Text(sites.Average(site => site.Ticks) / Minute);

    private static string Text(double number, string format = "0.0") => number.ToString(format, CultureInfo.InvariantCulture);

    private static Town PlayTown(ulong land, int years)
    {
        var world = StartCheck.Village(land);
        var player = new Player(true);
        var flow = new TownFlow();
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            flow.See(world);
        }
        return new(flow, Ownership.All<Needs>(world, Ownership.FirstCity).Count, CityLog.Of(world));
    }

    private sealed record Town(TownFlow Flow, int People, CityLog Log);
}
