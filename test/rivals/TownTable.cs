using System.Globalization;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Rivals;

/// <summary>How the towns of one version look after some years: their stage, their homes, each kind of building and their coins.</summary>
internal static class TownTable
{
    private static readonly int[] Years = [1, 2, 3, 5, 10];

    public static string Of(string name, IReadOnlyList<Story> cities)
    {
        var marks = Years.Where(year => year * Calendar.DaysPerYear <= cities[0].Days.Count).ToArray();
        DayNote At(Story city, int year) => city.Days[(year * Calendar.DaysPerYear) - 1];
        List<(string Name, Func<int, string> Value)> rows =
        [
            ("People: fewest / mean", year => $"{cities.Min(city => At(city, year).People)} / {Number(cities.Average(city => At(city, year).People))}"),
            ("In percent: a town / a city", year => $"{Percent(city => At(city, year).Stage >= 1)} / {Percent(city => At(city, year).Stage >= 2)}"),
            ("In percent: has a home that is better than a hut", year => Percent(city => Homes(At(city, year)).Any(type => type != BuildingType.Hut))),
            ("In percent: most homes are better than a hut", year => Percent(city => Homes(At(city, year)) is var homes && homes.Count(type => type != BuildingType.Hut) * 2 > homes.Length)),
            ("In percent: most homes are of brick", year => Percent(city => Homes(At(city, year)) is var homes && homes.Count(type => type == BuildingType.BrickHouse) * 2 > homes.Length)),
            ("In percent: pays with coins", year => Percent(city => At(city, year).Chest is not null)),
            ("Coins in the chest", year => cities.Select(city => At(city, year).Chest).OfType<int>().DefaultIfEmpty().Average() is var coins ? Number(coins) : ""),
            ("Homes with no shop near, in percent", year => Number(cities.Average(city => At(city, year).FarHomes))),
        ];
        foreach (var type in Enum.GetValues<BuildingType>().Where(type => cities.Any(city => marks.Any(year => At(city, year).Buildings.Contains(type)))).OrderBy(BuildingKinds.RoleOf))
        {
            rows.Add(($"{BuildingKinds.RoleOf(type)}: {type}", year => $"{Number(cities.Average(city => At(city, year).Buildings.Count(built => built == type)))} ({Percent(city => At(city, year).Buildings.Contains(type))}%)"));
        }
        var text = $"The towns of {name}. A building has its mean number and the percent of the cities that have it.\n\n| After so many years | {string.Join(" | ", marks)} |\n| --- |{string.Concat(marks.Select(_ => " ---: |"))}\n";
        text += string.Concat(rows.Select(row => $"| {row.Name} | {string.Join(" | ", marks.Select(row.Value))} |\n"));
        return text + $"\nThe longest time with less than the usual pay: {Number(cities.Max(Poor) / (double)Calendar.DaysPerYear)} years. Cities with more than two years of it: {cities.Count(city => Poor(city) > 2 * Calendar.DaysPerYear)}.\n";

        string Percent(Func<Story, bool> isTrue) => Number(100.0 * cities.Count(isTrue) / cities.Count);
    }

    private static BuildingType[] Homes(DayNote day) => [.. day.Buildings.Where(type => BuildingKinds.RoleOf(type) == Role.Home)];

    // In days.
    private static int Poor(Story city)
    {
        var (longest, now) = (0, 0);
        foreach (var day in city.Days)
        {
            now = day.Pay < 100 ? now + 1 : 0;
            longest = Math.Max(longest, now);
        }
        return longest;
    }

    private static string Number(double value) => value.ToString(value == 0 || value >= 10 ? "0" : "0.0", CultureInfo.InvariantCulture);
}
