using System.Globalization;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Rivals;

/// <summary>
/// One neighbor alone on each place of the lands that a player can choose for it. It says if the city lives there, and if the
/// two cities still find each other and talk. Do it after a change of the places, and for each new map.
/// </summary>
internal static class PlaceTour
{
    private const int Look = 10;

    /// <summary>False when a neighbor died out.</summary>
    /// <param name="maps">The names of real places. With none, the numbers are those of new lands.</param>
    /// <param name="numbers">The luck of each game on a real place.</param>
    /// <param name="years">The years of each game.</param>
    /// <param name="choices">What all see, and the size of a new land.</param>
    public static bool Print(IReadOnlyList<string> maps, ulong[] numbers, int years, GameChoices choices)
    {
        // A new land has another place for each number, so each of its rows is one game.
        var lands = maps.Count > 0
            ? maps.Select(map => (Name: map, Games: numbers.Select(number => choices with { Place = map, Number = number }).ToArray()))
            : numbers.Select(number => (Name: $"{choices.Scale} {number}", Games: (GameChoices[])[choices with { Number = number }]));
        var rows = lands.AsParallel().AsOrdered().SelectMany(land => Enumerable.Range(1, PlacesOf(land.Games[0]).Count).Select(place => (land.Name, land.Games, Place: place))).ToArray();
        var plan = rows.SelectMany((row, at) => row.Games.Select(game => (Row: at, Choices: game with { Neighbors = [new(choices.People, Place: row.Place)] }))).ToArray();
        var ends = plan.AsParallel().AsOrdered().WithMergeOptions(ParallelMergeOptions.NotBuffered).Select(game => (game.Row, End: Play(game.Choices, years))).ToArray();
        Console.WriteLine($"One neighbor on each place, {years} years, {numbers.Length} numbers.\n");
        Console.WriteLine("| Land | Place | Cells away | People there: fewest / mean | Early deaths | Finds us, day | First messenger, day | Messengers |\n| --- | --: | --: | --: | --: | --: | --: | --: |");
        foreach (var (at, row) in rows.Index())
        {
            var games = ends.Where(end => end.Row == at).Select(end => end.End).ToArray();
            string Mean(Func<End, double> value) => games.Average(value).ToString("0.0", CultureInfo.InvariantCulture);
            string Day(Func<End, long> value) => string.Join(' ', games.Select(game => value(game) is > 0 and var tick ? $"{1 + (tick / Calendar.TicksPerDay)}" : "never"));
            Console.WriteLine($"| {row.Name} | {row.Place} | {games[0].Away} | {games.Min(game => game.People)} / {Mean(game => game.People)} | {Mean(game => game.Deaths)} | {Day(game => game.Found)} | {Day(game => game.Came)} | {Mean(game => game.Messengers)} |");
        }
        return ends.All(end => end.End.People > 0);
    }

    private static IReadOnlyList<City> PlacesOf(GameChoices choices) =>
        [.. NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(choices.People, GameChoices.MostNeighbors)] }, []).All<City>().Select(item => item.Component)];

    private static End Play(GameChoices choices, int years)
    {
        var world = NewGame.Create(choices, GameRules.Systems(_ => Mayors.Now));
        var city = world.All<City>().Single();
        var (away, found, came) = (Cell.Of(city.Component.Middle), 0L, 0L);
        var home = Cell.Of(world.All<Land>()[0].Component.Start);
        var messengers = 0;
        HashSet<int> waiting = [];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            world.Tick();
            if (world.Now % Look != 0)
            {
                continue;
            }
            found = found == 0 && Outlook.Knows(world, city.Entity.Id, Ownership.FirstCity) ? world.Now : found;
            foreach (var (person, _) in world.All<Journey>().Where(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait }))
            {
                came = came == 0 ? world.Now : came;
                messengers += waiting.Contains(person.Id) ? 0 : 1;
            }
            waiting = [.. world.All<Journey>().Where(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait }).Select(item => item.Entity.Id)];
        }
        var log = CityLog.Of(world, city.Entity.Id);
        return new((int)Math.Round(Math.Sqrt(Math.Pow(away.C - home.C, 2) + Math.Pow(away.R - home.R, 2))), Ownership.All<Needs>(world, city.Entity.Id).Count, log.DiedOfHunger + log.DiedOfThirst + log.DiedOfCold, found, came, messengers);
    }

    private sealed record End(int Away, int People, int Deaths, long Found, long Came, int Messengers);
}
