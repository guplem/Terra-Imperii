using System.Globalization;
using Calendar = Terra.Sim.Core.Calendar;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Terrain;

namespace Terra.Measure;

/// <summary>
/// Plays cities and compares the work that the game promised for each site with the work that people really did. Do it after
/// a change of the walks, of the carriers or of the builders, and then correct the numbers of <see cref="CostEstimates"/>.
/// </summary>
internal static class Costs
{
    public static void Print(int seeds, int first, int years, bool hasAll)
    {
        Console.WriteLine($"{seeds} cities, {years} years. The work is in ticks of one person.");
        Console.WriteLine();
        Console.WriteLine("| Player | City | Sites | Planned, mean | True, mean | Sum of true, % of planned | Within a third, % | Over 1.5 times, % | Carry, % of the true work |");
        Console.WriteLine("| --- | --- | --: | --: | --: | --: | --: | --: | --: |");
        List<Item> all = [];
        foreach (var isGood in (bool[])[true, false])
        {
            var games = Enumerable.Range(first, seeds).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, years, isGood)).ToArray();
            foreach (var isOwn in (bool[])[true, false])
            {
                Item[] items = [.. games.SelectMany(game => game).Where(item => item.IsOwn == isOwn)];
                all.AddRange(items);
                Row(isGood ? "good" : "careless", isOwn ? "own" : "neighbor", items);
            }
        }
        Row("all", "all", all);
        Console.WriteLine();
        Console.WriteLine("| Type | Sites | Goods, planned | Goods, true | Work, planned | Work, true | Trees, planned | Trees, true | Within a third, % |");
        Console.WriteLine("| --- | --: | --: | --: | --: | --: | --: | --: | --: |");
        foreach (var type in all.GroupBy(item => item.Type).OrderByDescending(group => group.Count()))
        {
            Console.WriteLine($"| {type.Key} | {type.Count()} | {Mean(type, item => item.Work.Planned.Carry.Total)} | {Mean(type, item => item.Work.Done.Carry.Total)} | {Mean(type, item => item.Work.Planned.Build)} | {Mean(type, item => item.Work.Done.Build)} | "
                + $"{Mean(type, item => item.Work.Planned.Clear)} | {Mean(type, item => item.Work.Done.Clear)} | {Share(type, item => IsNear(item.Work))} |");
        }
        for (var i = 0; hasAll && i < all.Count; i++)
        {
            var (type, isOwn, work) = all[i];
            Console.WriteLine($"{type},{(isOwn ? "own" : "neighbor")},{work.Planned.Carry.Total},{work.Done.Carry.Total},{work.Planned.Build},{work.Done.Build},{work.Planned.Clear},{work.Done.Clear}");
        }
    }

    /// <summary>The truth is at most a third more or less than the plan.</summary>
    private static bool IsNear(SiteWork work) => Math.Abs(work.Done.Total - work.Planned.Total) * 3 <= work.Planned.Total;

    private static List<Item> Play(ulong seed, int years, bool isGood)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        var player = new Player(isGood);
        List<Item> items = [];
        HashSet<int> known = [];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            foreach (var (building, work) in world.All<SiteWork>())
            {
                if (Storage.IsReady(world, building) && known.Add(building.Id))
                {
                    items.Add(new(world.Get<Building>(building).Type, Ownership.Of(world, building) == Ownership.FirstCity, work));
                }
            }
        }
        return items;
    }

    private static void Row(string player, string city, IReadOnlyCollection<Item> items)
    {
        if (items.Count == 0)
        {
            return;
        }
        var (planned, done) = (items.Sum(item => (long)item.Work.Planned.Total), items.Sum(item => (long)item.Work.Done.Total));
        Console.WriteLine($"| {player} | {city} | {items.Count} | {planned / items.Count} | {done / items.Count} | {done * 100 / Math.Max(1, planned)} | {Share(items, item => IsNear(item.Work))} | "
            + $"{Share(items, item => item.Work.Done.Total * 2 > item.Work.Planned.Total * 3)} | {items.Sum(item => (long)item.Work.Done.Carry.Total) * 100 / Math.Max(1, done)} |");
    }

    private static string Mean(IEnumerable<Item> items, Func<Item, int> of) => items.Average(of).ToString("0", CultureInfo.InvariantCulture);

    private static string Share(IEnumerable<Item> items, Func<Item, bool> isOne) => (items.Count(isOne) * 100.0 / items.Count()).ToString("0.0", CultureInfo.InvariantCulture);

    private sealed record Item(BuildingType Type, bool IsOwn, SiteWork Work);
}
