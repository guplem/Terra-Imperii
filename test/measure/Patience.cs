using System.Globalization;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// How long the computer cities wait for a good of a building, before they begin it and on its site. A city that waits for more than
/// a year stands still, and the player sees it. Do it after a new good that buildings need.
/// </summary>
internal static class Patience
{
    private const int Look = 100;

    public static void Print(int lands, int first, int years, bool hasAll)
    {
        var games = new Dictionary<(string Way, BuildingType Type, Good Good), long>[lands];
        var cities = new string[lands];
        Parallel.For(0, lands, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, land => (games[land], cities[land]) = Play((ulong)(first + land), years));
        Console.WriteLine($"{lands} lands (from {first}), {years} years. The longest wait of a computer city for one good of one building, in years.");
        Console.WriteLine();
        Console.WriteLine("| Where | Building | Good | Longest | Lands over a year |");
        Console.WriteLine("| --- | --- | --- | --: | --: |");
        foreach (var group in games.SelectMany(game => game).GroupBy(item => item.Key, item => item.Value).OrderByDescending(group => group.Max()).Take(hasAll ? int.MaxValue : 12))
        {
            Console.WriteLine($"| {group.Key.Way} | {group.Key.Type} | {group.Key.Good} | {InYears(group.Max())} | {group.Count(ticks => ticks > Calendar.TicksPerYear)} |");
        }
        Console.WriteLine();
        foreach (var (land, city) in cities.Index())
        {
            Console.WriteLine($"- land {first + land}: longest {InYears(games[land].Values.DefaultIfEmpty().Max())} years, at the end {city}");
        }
    }

    private static string InYears(long ticks) => ((double)ticks / Calendar.TicksPerYear).ToString("0.00", CultureInfo.InvariantCulture);

    private static (Dictionary<(string, BuildingType, Good), long> Longest, string City) Play(ulong land, int years)
    {
        var world = NewGame.Create(GameChoices.Land(land) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        var player = new Player(true);
        Dictionary<(int, string, BuildingType, Good), long> since = [];
        Dictionary<(string, BuildingType, Good), long> longest = [];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            if (world.Now % Look != 0)
            {
                continue;
            }
            var waits = Ownership.Cities(world).Where(city => city != Ownership.FirstCity).SelectMany(city => Waits(world, city)).ToHashSet();
            foreach (var gone in since.Keys.Where(wait => !waits.Contains(wait)).ToArray())
            {
                since.Remove(gone);
            }
            foreach (var wait in waits)
            {
                since.TryAdd(wait, world.Now);
                var key = (wait.Way, wait.Type, wait.Good);
                longest[key] = Math.Max(longest.GetValueOrDefault(key), world.Now - since[wait]);
            }
        }
        return (longest, string.Join(", ", Ownership.Cities(world).Where(city => city != Ownership.FirstCity).Select(city =>
            $"{GrownCity.People(world, city)} people in {Homes(world, city)}, and {string.Join(" ", Ownership.All<Building>(world, city).Where(item => item.Component.Kind.Home is null && item.Component.Kind.Cost[Good.Bricks] > 0 && Storage.IsReady(world, item.Entity)).GroupBy(item => item.Component.Type).Select(group => $"{group.Count()} {group.Key}"))}")));
    }

    // The best home that the city may build, when it has none of them yet.
    private static BuildingType? BetterHome(World world, int city)
    {
        var best = Culture.PeopleOf(world, city).All(Role.Home).Skip(1).Where(type => KnowledgeRules.Check(world, new(type, Culture.Of(world, city)), city) == Refusal.None)
            .Select(type => (BuildingType?)type).LastOrDefault();
        return Ownership.All<Building>(world, city).Any(item => item.Component.Type == best) ? null : best;
    }

    // All homes, so that two versions can be compared.
    private static string Homes(World world, int city) => string.Join(" ", Ownership.All<Building>(world, city)
        .Where(item => item.Component.Kind.Home is not null && Storage.IsReady(world, item.Entity)).GroupBy(item => item.Component.Type).OrderBy(group => group.Key).Select(group => $"{group.Count()} {group.Key}"));

    private static IEnumerable<(int Id, string Way, BuildingType Type, Good Good)> Waits(World world, int city)
    {
        // The plan of a city is a component of the city itself.
        if (world.TryGet<CityPlan>(new(city), out var plan) && plan.IsSaving)
        {
            var cost = Culture.PeopleOf(world, city).Of(plan.Goal).Cost;
            foreach (var good in GoodKinds.All.Where(good => cost[good] > 0 && Terra.Sim.Homes.Pantry.Count(world, city, good) < cost[good]))
            {
                yield return (city, "saves", plan.Goal, good);
            }
        }
        // A better home is not a wish of the plan, so nobody saves for it: the city only waits until it has enough.
        if (BetterHome(world, city) is { } better)
        {
            var cost = Culture.PeopleOf(world, city).Of(better).Cost;
            foreach (var good in GoodKinds.All.Where(good => cost[good] > 0 && Terra.Sim.Work.Supply.Spare(world, city, good) < cost[good]))
            {
                yield return (city, "better home", better, good);
            }
        }
        foreach (var (site, _) in Ownership.All<Site>(world, city))
        {
            foreach (var good in GoodKinds.All.Where(good => Storage.Room(world, site, good) > 0))
            {
                yield return (site.Id, "site", world.Get<Building>(site).Type, good);
            }
        }
    }
}
