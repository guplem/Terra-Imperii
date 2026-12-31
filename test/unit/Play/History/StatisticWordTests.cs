using Terra.Play.History;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Xunit;

namespace Terra.Play.Tests.History;

// The page of the statistics: what the imperium did, this year and in total.
public sealed class StatisticWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");

    private static StatisticSheet Look(SmallTown town, Texts? texts = null) => StatisticWords.Of(town.World, texts ?? English);

    [Fact]
    public void The_first_minute_says_what_will_come_and_a_row_comes_with_its_first_number()
    {
        var town = new SmallTown();
        var city = town.City(20, 60);
        Statistics.Add(town.World, city, Statistic.TreesCut, 5);
        Assert.Empty(Look(town).Rows);
        Assert.StartsWith("There is nothing to count yet", Look(town).Empty);

        Statistics.Add(town.World, 0, Statistic.LoavesEaten, 2);
        Statistics.Add(town.World, 0, Statistic.TreesCut);
        Assert.Equal([("Trees cut", "1", "1"), ("Loaves eaten", "2", "2")], Look(town).Rows.Select(row => (row.Name, row.InYear, row.Total)));
        Assert.Equal("", Look(town).Empty);
    }

    [Fact]
    public void The_number_of_this_year_comes_in_the_second_year_and_large_numbers_are_easy_to_read()
    {
        var town = new SmallTown();
        Statistics.Add(town.World, 0, Statistic.LoavesEaten, 1_130);
        Assert.False(Look(town).HasYears);
        while (town.World.Now < Calendar.TicksPerYear)
        {
            town.World.Tick();
        }
        Assert.True(Look(town).HasYears);
        Assert.Equal(("0", "1,130"), Look(town).Rows.Select(row => (row.InYear, row.Total)).Single());
        Statistics.Add(town.World, 0, Statistic.LoavesEaten, 1_234_567);
        Assert.Equal(("1.234.567", "1.235.697"), Look(town, Spanish).Rows.Select(row => (row.InYear, row.Total)).Single());
        Assert.Equal("", Look(town).Beginning);
    }

    [Fact]
    public void A_game_that_is_older_than_the_counts_says_since_when_they_count()
    {
        var town = new SmallTown();
        var land = town.World.All<Sim.Terrain.Land>()[0].Entity;
        const int start = Calendar.TicksPerYear + 5;
        town.World.Set(land, new Statistics(start, 1, Counts.None, Counts.None));
        Assert.StartsWith("Counted since: Spring, year 2.", Look(town).Beginning);
        Assert.StartsWith("Se cuenta desde: Primavera, año 2.", Look(town, Spanish).Beginning);
    }

    [Fact]
    public void Each_number_says_how_far_the_next_piece_is()
    {
        var town = new SmallTown();
        town.Run(1);
        string Next(Statistic statistic) => Look(town).Rows.Single(row => row.Statistic == statistic).Next;
        Statistics.Add(town.World, 0, Statistic.TreesCut, 5);
        Statistics.Add(town.World, 0, Statistic.LoavesEaten, 5);
        Assert.Equal(("5 of 40 for carpentry", ""), (Next(Statistic.TreesCut), Next(Statistic.LoavesEaten)));
        Statistics.Add(town.World, 0, Statistic.TreesCut, 35);
        Assert.Equal("40 of 64 for better axe heads", Next(Statistic.TreesCut));
    }

    [Fact]
    public void Each_number_has_a_name_and_says_what_it_counts()
    {
        var town = new SmallTown();
        foreach (var statistic in StatisticKinds.All)
        {
            Statistics.Add(town.World, 0, statistic);
        }
        foreach (var texts in (Texts[])[English, Spanish])
        {
            var rows = Look(town, texts).Rows;
            Assert.Equal(StatisticKinds.All, rows.Select(row => row.Statistic));
            Assert.All(rows, row => Assert.True(row.Name.Length is > 0 and <= 32 && row.Help.EndsWith('.') && !row.Name.Contains("statistic", StringComparison.Ordinal) && !row.Help.Contains("statistic.", StringComparison.Ordinal), row.Name));
        }
        // The page of the charts has them too, and no chart, no problem and no praise.
        var sheet = LifeWords.Of(town.World, English, LifePage.Statistics, LifeTime.Day);
        Assert.Equal((StatisticKinds.All.Count, 0, 0, false, ""), (sheet.Statistics!.Rows.Count, sheet.Charts.Count, sheet.Problems.Count, sheet.IsWell, sheet.Now.Words));
    }
}
