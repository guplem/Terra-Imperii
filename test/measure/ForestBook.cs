using System.Globalization;
using Calendar = Terra.Sim.Core.Calendar;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Measure;

/// <summary>How the forest around the village of the player goes, year by year.</summary>
internal sealed class ForestBook
{
    /// <summary>A town of this size is large.</summary>
    private const int Town = 75;

    /// <summary>In cells: 150 metres to each side of the first houses.</summary>
    private const int Near = 75;

    private readonly List<(int People, int Trees)> _years = [];

    private readonly HashSet<(int Person, ErrandKind Kind, int To, OwnReason Why)> _own = [];

    public void See(World world)
    {
        if (world.Now % 20 == 0)
        {
            foreach (var (person, errand) in Ownership.All<Errand>(world, Ownership.FirstCity).Where(item => item.Component.ForHome != 0 && item.Component.Kind != ErrandKind.Haul))
            {
                _own.Add((person.Id, errand.Kind, errand.To, errand.Why));
            }
        }
        if (world.Now % Calendar.TicksPerYear > 1 || _years.Count > world.Now / Calendar.TicksPerYear)
        {
            return;
        }
        var middle = Cell.Of(Placement.TheLand(world).Start);
        _years.Add((Ownership.All<Needs>(world, Ownership.FirstCity).Count,
            world.All<Tree>().Count(tree => Cell.Of(world.Get<Position>(tree.Entity)) is var cell && Math.Max(Math.Abs(cell.C - middle.C), Math.Abs(cell.R - middle.R)) <= Near)));
    }

    public static void Print(string player, ForestBook[] cities)
    {
        Console.WriteLine();
        Console.WriteLine($"What the families of the {player} player took from the land for their own homes, in a mean city: "
            + string.Join(", ", cities.SelectMany(city => city._own).GroupBy(item => (item.Kind, item.Why)).OrderByDescending(group => group.Count())
                .Select(group => $"{group.Key.Kind} because of {group.Key.Why} {((double)group.Count() / cities.Length).ToString("0.0", CultureInfo.InvariantCulture)}")));
        Console.WriteLine();
        Console.WriteLine($"The trees within 150 m of the first houses of the {player} player, in means. A town has {Town} people at the end.");
        Console.WriteLine();
        Console.WriteLine("| Year | People | Trees | Of the first ones, % | Towns | People of a town | Trees of a town | Of the first ones, % |");
        Console.WriteLine("| --: | --: | --: | --: | --: | --: | --: | --: |");
        var towns = cities.Where(city => city._years[^1].People >= Town).ToArray();
        for (var year = 0; year < cities[0]._years.Count; year++)
        {
            Console.WriteLine($"| {year} | {Row(cities, year)} | {towns.Length} | {Row(towns, year)} |");
        }
    }

    private static string Row(ForestBook[] cities, int year)
    {
        if (cities.Length == 0)
        {
            return " | | ";
        }
        string Mean(Func<ForestBook, double> of) => cities.Average(of).ToString("0", CultureInfo.InvariantCulture);
        return $"{Mean(city => city._years[year].People)} | {Mean(city => city._years[year].Trees)} | "
            + (cities.Sum(city => city._years[year].Trees) * 100.0 / Math.Max(1, cities.Sum(city => city._years[0].Trees))).ToString("0.0", CultureInfo.InvariantCulture);
    }
}
