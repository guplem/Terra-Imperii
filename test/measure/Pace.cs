using System.Globalization;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// When each piece of knowledge comes, in minutes of play: for a good player with a school, for one with none, for nobody who gives
/// an order, and for a computer city. The numbers of the books come from here. Do it after a change of them, or of the work.
/// </summary>
internal static class Pace
{
    private const int Minute = 60 * World.TicksPerSecond;
    private const int Look = 50;

    /// <summary>The tables count what came in each of these parts of the game.</summary>
    private const int Part = 15;
    private const int Half = 30;
    private static readonly string[] Players = ["good, with a school", "good, no school", "none", "computer"];

    public static void Print(int lands, int first, int years, Civilization people)
    {
        var games = new Life[Players.Length * lands];
        // The computer city lives beside the first player, so three games show four cities.
        Parallel.For(0, (Players.Length - 1) * lands, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, game =>
        {
            var (kind, land) = (game / lands, game % lands);
            var (own, theirs) = Play((ulong)(first + land), kind, years, people);
            games[game] = own;
            if (kind == 0)
            {
                games[((Players.Length - 1) * lands) + land] = theirs;
            }
        });
        var book = PeopleKinds.Of(people).Book;
        var minutes = years * Calendar.TicksPerYear / Minute;
        Console.WriteLine($"{lands} lands (from {first}) of {people}, {years} years of {Calendar.TicksPerYear / Minute} minutes. The minute when the middle city learned each piece, and in brackets how many cities never did.");
        Console.WriteLine();
        Console.WriteLine($"| Piece | {string.Join(" | ", Players)} |");
        Console.WriteLine($"| --- |{string.Concat(Players.Select(_ => " --: |"))}");
        foreach (var row in book)
        {
            Console.WriteLine($"| {row.Piece} | {string.Join(" | ", Players.Select((_, player) => When(Of(player), row.Piece, lands)))} |");
        }
        Console.WriteLine();
        Console.WriteLine($"| Pieces known after | {string.Join(" | ", Players)} |");
        Console.WriteLine($"| --- |{string.Concat(Players.Select(_ => " --: |"))}");
        for (var at = 60; at <= minutes; at += 60)
        {
            Console.WriteLine($"| {at / 60} h | {string.Join(" | ", Players.Select((_, player) => Mean(Of(player).Select(life => life.Learned.Values.Count(minute => minute <= at)))))} |");
        }
        Console.WriteLine();
        Console.WriteLine($"| The most pieces in {Part} minutes, the longest time with nothing new until the last piece | {string.Join(" | ", Players)} |");
        Console.WriteLine($"| --- |{string.Concat(Players.Select(_ => " --: |"))}");
        Console.WriteLine($"| mean | {string.Join(" | ", Players.Select((_, player) => $"{Mean(Of(player).Select(Crowd))}, {Mean(Of(player).Select(Pause))}"))} |");
        for (var player = 0; player < Players.Length; player++)
        {
            Console.WriteLine();
            Console.WriteLine($"What the middle city did until each minute: {Players[player]}.");
            Console.WriteLine();
            var shown = book.Select(row => row.Statistic).Distinct().Order().ToArray();
            Console.WriteLine($"| Minute | {string.Join(" | ", shown)} |");
            Console.WriteLine($"| --: |{string.Concat(shown.Select(_ => " --: |"))}");
            for (var half = 1; half * Half <= minutes; half++)
            {
                Console.WriteLine($"| {half * Half} | {string.Join(" | ", shown.Select(statistic => Middle(Of(player).Select(life => life.Did[half - 1][statistic]))))} |");
            }
        }

        IEnumerable<Life> Of(int player) => games.Skip(player * lands).Take(lands);
    }

    private static (Life Own, Life Theirs) Play(ulong seed, int kind, int years, Civilization people)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { People = people, Neighbors = kind == 0 ? [people] : [] }, GameRules.Systems());
        var player = kind == 2 ? null : new Player(true) { HasSchool = kind == 0 };
        int[] cities = [.. world.All<City>().Select(item => item.Entity.Id).Prepend(Ownership.FirstCity).Take(2)];
        Life[] lives = [new([], []), new([], [])];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player?.Tick(world);
            world.Tick();
            foreach (var (i, city) in cities.Index())
            {
                if (world.Now % Look == 0 && KnowledgeRules.Of(world, city) is { } known)
                {
                    foreach (var row in Culture.PeopleOf(world, city).Book.Where(row => known.Knows(row.Piece)))
                    {
                        lives[i].Learned.TryAdd(row.Piece, (int)(world.Now / Minute));
                    }
                }
                if (world.Now % (Half * Minute) == 0)
                {
                    lives[i].Did.Add(Statistics.Of(world, city).Total);
                }
            }
        }
        return (lives[0], lives[1]);
    }

    private static string When(IEnumerable<Life> lives, Piece piece, int lands)
    {
        int[] all = [.. lives.Where(life => life.Learned.ContainsKey(piece)).Select(life => life.Learned[piece]).Order()];
        return (all.Length * 2 > lands ? $"{all[lands / 2]}" : "-") + (all.Length < lands ? $" ({lands - all.Length})" : "");
    }

    private static int Crowd(Life life) => life.Learned.Values.Select(from => life.Learned.Values.Count(at => at >= from && at < from + Part)).DefaultIfEmpty().Max();

    private static int Pause(Life life) => life.Learned.Values.Order().Prepend(0).ToArray() is var all && all.Length < 2 ? 0 : all.Zip(all.Skip(1), (from, to) => to - from).Max();

    private static int Middle(IEnumerable<int> numbers) => numbers.Order().ToArray() is var all ? all[all.Length / 2] : 0;

    private static string Mean(IEnumerable<int> numbers) => numbers.DefaultIfEmpty().Average().ToString("0.0", CultureInfo.InvariantCulture);

    private sealed record Life(Dictionary<Piece, int> Learned, List<Counts> Did);
}
