using System.Globalization;
using System.Text;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Rivals;

/// <summary>The words that the tool prints. Nothing here depends on the clock.</summary>
internal static class Table
{
    private const int Worst = 3;
    private static readonly int[] Years = [1, 3, 5, 10];

    /// <summary>The mean of all cities in each column.</summary>
    public static string Of(IReadOnlyList<(string Name, Story[] Cities)> columns)
    {
        var years = columns[0].Cities[0].Days.Count / Calendar.DaysPerYear;
        var marks = Years.Where(year => year <= years).ToArray();
        string At(Story[] cities, Func<DayNote, int> value) =>
            string.Join(" / ", marks.Select(year => Number(cities.Average(city => value(city.Days[(year * Calendar.DaysPerYear) - 1])))));
        // Only the neighbor sends messengers, so the place of the player says nothing here.
        static string Beside(Story[] cities, Func<Story, double> value) =>
            cities.Where(city => city.Place == 1).ToArray() is { Length: > 0 } beside ? Number(beside.Average(value)) : "-";
        var names = string.Join(" / ", marks);
        (string Name, Func<Story[], string> Value)[] rows =
        [
            ("**Life**", _ => ""),
            ("Cities, and those that died out", all => $"{all.Length}, {all.Count(city => city.Died != null)}"),
            ("People at the end: fewest / mean", all => $"{all.Min(city => city.People)} / {Number(all.Average(city => city.People))}"),
            ("Deaths: hunger / thirst / cold / combat", all => string.Join(" / ", new Func<Story, int>[]
                { city => city.Log.DiedOfHunger, city => city.Log.DiedOfThirst, city => city.Log.DiedOfCold, city => city.Log.DiedInCombat }
                .Select(deaths => Number(all.Average(deaths))))),
            ("Mood, from -100 to 100", all => Number(all.Average(city => city.Days.Average(day => day.Mood)))),
            ("Days of food: worst day / mean", all => $"{Number(all.Average(city => city.Days.Min(day => day.FoodDays)) / 100)} / {Number(all.Average(city => city.Days.Average(day => day.FoodDays)) / 100)}"),
            ("Goods that lay in the stores all year", all => Number(all.Average(city => city.Unused))),
            ("**Growth**", _ => ""),
            ($"People after {names} years", all => At(all, day => day.People)),
            ($"Knowledge after {names} years", all => all.Any(city => city.Days[^1].Knowledge > 0) ? At(all, day => day.Knowledge) : "off"),
            ("Cities at the end, in percent, with: quarry / large quarry / school / market / temple / brick house", all => string.Join(" / ",
                new[] { BuildingType.Quarry, BuildingType.BlockQuarry, BuildingType.School, BuildingType.Market, BuildingType.Temple, BuildingType.BrickHouse }
                .Select(type => Number(100.0 * all.Count(city => city.Built.Contains(type)) / all.Length)))),
            ("No new family, in percent: beds / food / wood / mood", all => string.Join(" / ", new[] { GrowthPart.Beds, GrowthPart.Food, GrowthPart.Wood, GrowthPart.Mood }
                .Select(part => Number(all.Average(city => city.Missing.ElementAtOrDefault((int)part)))))),
            ("Points of the league", all => Number(all.Average(city => city.Points))),
            ("**Relations**", _ => ""),
            ("Deals made / kept", all => $"{Number(all.Average(city => city.DealsMade))} / {Number(all.Average(city => city.DealsKept))}"),
            ("Complaints", all => Beside(all, city => city.Complaints)),
            ("Days with closed doors", all => Beside(all, city => city.ClosedDays)),
            ("**For the player beside it (place 2), in a year**", _ => ""),
            ("Messages", all => Beside(all, city => (double)city.Messages / years)),
            ("Half days with nothing new, of 8", all => Beside(all, city => (double)city.QuietHalfDays / years)),
            ("Plans that it gave up", all => Beside(all, city => (double)city.GivenUp / years)),
        ];
        string[][] cells =
        [
            ["", .. columns.Select(column => column.Name)],
            .. rows.Select(row => (string[])[row.Name, .. columns.Select(column => row.Value(column.Cities))]),
        ];
        int[] widths = [.. Enumerable.Range(0, cells[0].Length).Select(column => Math.Max(3, cells.Max(row => row[column].Length)))];
        string Line(string[] row) => $"| {string.Join(" | ", row.Select((cell, i) => i == 0 ? cell.PadRight(widths[i]) : cell.PadLeft(widths[i])))} |\n";
        var line = string.Join(" | ", widths.Select((width, i) => i == 0 ? new string('-', width) : new string('-', width - 1) + ":"));
        return $"{Line(cells[0])}| {line} |\n{string.Concat(cells.Skip(1).Select(Line))}";
    }

    public static string Wars(IReadOnlyList<Game> games)
    {
        var text = new StringBuilder();
        foreach (var game in games)
        {
            foreach (var war in game.Wars)
            {
                var (by, on) = (game.Cities[war.By], game.Cities[1 - war.By]);
                text.Append(CultureInfo.InvariantCulture,
                    $"- Land {game.Land}: {by.Mayor} (place {war.By + 1}) began a war with {on.Mayor} on day {war.Day}. Why: {war.Why}. After {war.Days} days: {war.End}.\n");
            }
        }
        return text.Length == 0 ? "No wars.\n" : $"Wars:\n{text}";
    }

    /// <summary>The lands with the worst cities and one land from the middle, and how to look at them.</summary>
    public static string WorstOf(IReadOnlyList<Game> games, int years, string? mayor = null)
    {
        var lands = games.SelectMany(game => game.Cities.Where(city => mayor == null || city.Mayor == mayor).Select(city => (Game: game, City: city)))
            .GroupBy(item => item.City.Land).Select(land => land.MinBy(item => item.City.Points)).OrderBy(item => item.City.Points).ToArray();
        var shown = lands.Take(Worst).Select(item => ("Bad", item)).ToList();
        if (lands.Length / 2 >= Worst)
        {
            shown.Add(("In the middle", lands[lands.Length / 2]));
        }
        return "Look at these first:\n" + string.Concat(shown.Select(line => (Name: line.Item1, line.item.Game, line.item.City)).Select(item =>
            $"- {item.Name}: `bun run rivals watch {item.City.Land} {item.Game.Cities[0].Mayor} {item.Game.Cities[1].Mayor} --years={years}`: place {item.City.Place + 1} ends with {item.City.People} people. Early deaths: "
            + $"{item.City.EarlyDeaths}{(item.City.Died is { } day ? $". It died out on day {day}" : "")}.\n"));
    }

    /// <summary>One game day by day.</summary>
    public static string Diary(Game game)
    {
        var text = new StringBuilder();
        foreach (var city in game.Cities)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nLand {game.Land}, place {city.Place + 1}, led by {city.Mayor}. It is {city.Character.Temper}, {city.Character.Desire} ({city.Character.Greed} of 100) and {city.Character.Manner}.\n\n");
            text.Append("day season people mood food fuel wood stone  what happened\n");
            foreach (var day in city.Days)
            {
                var season = Clock.SeasonOf((day.Day - 1L) * Calendar.TicksPerDay);
                text.Append(CultureInfo.InvariantCulture,
                    $"{day.Day,3} {season,-6} {day.People,6} {day.Mood,4} {Number(day.FoodDays / 100.0),4} {Number(day.FuelDays / 100.0),4} {day.Wood,4} {day.Stone,5}  {string.Join(", ", day.Events)}\n");
            }
        }
        return text.ToString();
    }

    // One death in a hundred cities must not look like none.
    private static string Number(double value) =>
        value.ToString(value == 0 || Math.Abs(value) >= 10 ? "0" : Math.Abs(value) < 0.1 ? "0.00" : "0.0", CultureInfo.InvariantCulture);
}
