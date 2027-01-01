using System.Globalization;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// How many minutes of play a city needs until it has so many people, for a good player, a careless one and none. The numbers that
/// open the stages of a city come from here. Do it after a change of the food, the calendar, the start or the growth.
/// </summary>
internal static class Growing
{
    private const int Minute = 60 * World.TicksPerSecond;
    private const int Look = 50;

    // A city with so many people has shown all that the table asks.
    private const int Enough = 90;
    private static readonly int[] Shown = [16, 18, 20, 22, 25, 30, 35, 40, 45, 50, 55, 60];

    // Each one is better than the last one, so this is how fast a town becomes beautiful.
    private static readonly BuildingType[] Steps = [BuildingType.TimberHouse, BuildingType.School, BuildingType.Kiln, BuildingType.BrickHouse, BuildingType.Well, BuildingType.Warehouse, BuildingType.EstateFarm, BuildingType.Mine, BuildingType.Smelter, BuildingType.Smithy];
    private const string IronTool = "A tool of metal";
    private static readonly string[] Players = ["good", "careless", "none"];

    public static void Print(int lands, int first, int years, bool hasAll)
    {
        var stages = PeopleKinds.Of(Civilization.Rome).Stages;
        int[] wanted = [.. stages.Select(stage => stage.People).Where(people => people > 0)];
        var games = new Life[Players.Length * lands];
        Parallel.For(0, games.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, game =>
            games[game] = Play((ulong)(first + (game % lands)), game / lands, years));
        Console.WriteLine($"{lands} lands (from {first}), for at most {years} years of {Calendar.FourDays / Minute} minutes. Minutes of play until a city has so many people for the first time.");
        for (var player = 0; player < Players.Length; player++)
        {
            Life[] lives = [.. games.Skip(player * lands).Take(lands)];
            Console.WriteLine();
            Console.WriteLine($"Player: {Players[player]}. People at the end: {Mean(lives.Select(life => life.Last))} in the mean, {lives.Count(life => life.Last == 0)} empty cities.");
            Console.WriteLine();
            Console.WriteLine("| People | Mean | Fastest | A quarter of them | Middle | Three quarters | Slowest | Never |");
            Console.WriteLine("| --: | --: | --: | --: | --: | --: | --: | --: |");
            foreach (var people in Shown.Union(wanted).Order())
            {
                int[] all = [.. lives.Select(life => life.At[people]).Where(at => at >= 0).Order()];
                string Part(int percent) => all.Length == 0 ? "" : $"{all[(all.Length - 1) * percent / 100]}";
                var mark = wanted.Contains(people) ? $" ({stages.First(stage => stage.People == people).Name})" : "";
                Console.WriteLine($"| {people}{mark} | {Mean(all)} | {Part(0)} | {Part(25)} | {Part(50)} | {Part(75)} | {Part(100)} | {lands - all.Length} |");
            }
            Console.WriteLine();
            Console.WriteLine("| The first one that is ready, minute | Mean | Fastest | Middle | Slowest | Never |");
            Console.WriteLine("| --- | --: | --: | --: | --: | --: |");
            foreach (var type in Steps.Select(type => $"{type}").Append(IronTool))
            {
                int[] all = [.. lives.Select(life => life.First.GetValueOrDefault(type, -1)).Where(at => at >= 0).Order()];
                Console.WriteLine($"| {type} | {(all.Length == 0 ? " | | | " : $"{Mean(all)} | {all[0]} | {all[(all.Length - 1) / 2]} | {all[^1]}")} | {lands - all.Length} |");
            }
            if (hasAll)
            {
                foreach (var (at, life) in lives.Index())
                {
                    Console.WriteLine($"- land {first + at}: {string.Join(", ", wanted.Select(people => $"{people} people at minute {life.At[people]}"))}, at the end {life.Last}");
                }
            }
        }
    }

    private static string Mean(IEnumerable<int> numbers) => numbers.DefaultIfEmpty().Average().ToString("0", CultureInfo.InvariantCulture);

    private static Life Play(ulong land, int who, int years)
    {
        var world = NewGame.Create(GameChoices.Land(land), GameRules.Systems());
        var player = who == 2 ? null : new Player(who == 0);
        var at = Enumerable.Repeat(-1, 200).ToArray();
        var people = 0;
        Dictionary<string, int> first = [];
        while (world.Now < (long)years * Calendar.FourDays && (at[Enough] < 0 || (who == 0 && !first.ContainsKey(IronTool))))
        {
            player?.Tick(world);
            world.Tick();
            if (world.Now % Look != 0)
            {
                continue;
            }
            foreach (var (entity, building) in Ownership.All<Building>(world, Ownership.FirstCity).Where(item => Steps.Contains(item.Component.Type) && Storage.IsReady(world, item.Entity)))
            {
                first.TryAdd($"{building.Type}", (int)(world.Now / Minute));
            }
            if (world.All<Hands>().Any(item => GoodKinds.Of(item.Component.Tool).Tool?.From == Good.Metal))
            {
                first.TryAdd(IronTool, (int)(world.Now / Minute));
            }
            people = StageRules.People(world, Ownership.FirstCity);
            for (var number = Math.Min(people, at.Length - 1); number >= 0 && at[number] < 0; number--)
            {
                at[number] = (int)(world.Now / Minute);
            }
        }
        return new(at, people, first);
    }

    private sealed record Life(int[] At, int Last, Dictionary<string, int> First);
}
