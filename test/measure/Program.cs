// `bun run measure-rules [people ...] [--ticks=5400] [--runs=1] [--fog] [--neighbors=5] [--their-people=70]`: the time and the new memory of each system in one tick,
// and the size of a save after them.
// Compare only runs on the same machine.
// `bun run measure-rules --player=none` is the check of a change of food, wood, needs or work. It says pass or fail: see `StartCheck`.
// A year of these tools is a round of four days, one hour at normal speed. It does not follow the seasons.
// `--lands=20 --first=1 --years=5 --town-years=3` are its usual numbers, and `--all` shows each land.
// `bun run measure-rules --hours=8 [--lands=20] [--first=1] [--town] [--all]` plays villages with no order, or towns of a good player, and prints their people after each hour. It compares two calendars, because an hour is always the same.
// `bun run measure-rules --seeds=20 [--first=1] [--years=4] [--all] [--wood=0] [--neighbors=1] [--land=1]` plays 20 cities instead, and prints how their people lived. With `--wood=0` wood has a low importance from the start, and with 2 a high one. With `--materials=2` the materials are scarce, and with 1 endless.
// With `--coins=1` the good player gets the market early, and with 2 the player also opens each store for families. Then a second table shows the chest and the purses in each year.
// With coins, the player also chooses its prices in percent of the usual ones, and the step of the tax (#533): `--food=125 --fuel=125 --comfort=100 --tax=3`. The words are in `Budget`. `--comforts=0` builds no potter, weaver, sheep or hunters. `--good=1` leaves out the careless player. `--pay=80` pays 80 % of the usual number for each work, and `--day=1` pays all work for the day.
// `bun run measure-rules --reader=20 [--first=1] [--years=3] [--all]` plays villages with a player who only presses the buttons of the notices, and prints what each button was. Do it after a change of the notices about wood and food.
// `bun run measure-rules --costs=20 [--first=1] [--years=3] [--all]` compares the promised work of each site with the true work.
// `bun run measure-rules --starts=20 [--years=5]` prints the first two hours of a good player, and how long a neighbor saves for one building.
// `bun run measure-rules --patience=20 [--first=1] [--years=5] [--all]` prints how long the computer cities wait for a good of a building. Do it after a new good that buildings need.
// `bun run measure-rules --growing=60 [--first=1] [--years=6] [--all]` prints how many minutes a city needs for each number of people, with a good player, a careless one and none. The numbers of `CityStage` come from it.
// `bun run measure-rules --pace=20 [--first=1] [--years=6] [--people=egypt]` prints when each piece of knowledge comes. The numbers of the books come from it.
using System.Globalization;
using Terra.Measure;
using Terra.Play.Sight;
using Terra.Sim;
using Terra.Sim.Money;
using Terra.Sim.Core;
using Terra.Sim.Saves;

// The compiler of .NET makes the code faster while it runs, and the people need a moment to begin their work.
const int WarmUp = 600;

// The ticks between two orders of the player.
const int OrderPause = 300;

// With the warm-up, a whole day: in the evening everybody goes home at the same time.
var ticks = Option("ticks", Terra.Sim.Core.Calendar.TicksPerDay - WarmUp);
var runs = Option("runs", 1);
Player.Coins = Option("coins", 0);
Player.Budget = PriceRules.Sold.Aggregate(new Budget(Option("tax", 0)), (budget, good) =>
    budget.With(good, PriceRules.Usual(good) * Option($"{PriceRules.GroupOf(good)}".ToLowerInvariant(), 100) / 100));
Player.Pay = Option("pay", 100);
Player.HasComforts = Option("comforts", 1) == 1;
Player.IsForTheDay = Option("day", 0) == 1;
if (args.Contains("--player=none"))
{
    Environment.ExitCode = StartReport.Print(Option("lands", 20), Option("first", 1), Option("years", 5), Option("town-years", 3), args.Contains("--all")) ? 0 : 1;
    return;
}
if (Option("hours", 0) is var hours and > 0)
{
    Hours.Print(Option("lands", 20), Option("first", 1), hours, args.Contains("--all"), args.Contains("--town"));
    return;
}
if (Option("reader", 0) is var villages and > 0)
{
    Reader.Print(villages, Option("first", 1), Option("years", 3), args.Contains("--all"));
    return;
}
if (Option("seeds", 0) is var seeds and > 0)
{
    Lives.Print(seeds, Option("years", 4), args.Contains("--all"), (Terra.Sim.Work.Importance)Option("wood", (int)Terra.Sim.Work.Importance.Normal),
        (Terra.Sim.Deposits.Materials)Option("materials", 0), Option("neighbors", 1), (Terra.Sim.Terrain.LandScale)Option("land", 0), Option("first", 1), Option("good", 0) == 1);
    return;
}
if (Option("growing", 0) is var growing and > 0)
{
    Growing.Print(growing, Option("first", 1), Option("years", 6), args.Contains("--all"));
    return;
}
if (Option("patience", 0) is var patience and > 0)
{
    Patience.Print(patience, Option("first", 1), Option("years", 5), args.Contains("--all"));
    return;
}
if (Option("starts", 0) is var starts and > 0)
{
    Starts.Print(starts, Option("years", 5));
    return;
}
if (Option("pace", 0) is var towns and > 0)
{
    Pace.Print(towns, Option("first", 1), Option("years", 6), args.Contains("--people=egypt") ? Terra.Sim.Civilizations.Civilization.Egypt : Terra.Sim.Civilizations.Civilization.Rome);
    return;
}
if (Option("costs", 0) is var games and > 0)
{
    Costs.Print(games, Option("first", 1), Option("years", 3), args.Contains("--all"));
    return;
}
GrownCity.Slanted = Option("slanted", 0);
int[] sizes = [.. args.Where(word => !word.StartsWith("--", StringComparison.Ordinal)).Select(word => int.Parse(word, CultureInfo.InvariantCulture))];
foreach (var size in sizes.Length > 0 ? sizes : [100, 300, 1_000])
{
    // To build the city takes longer than to run it, so all runs start from one.
    var city = GrownCity.Create(size, args.Contains("--fog") ? new(false, true) : null, Option("neighbors", 1), Option("their-people", 0));
    var results = Enumerable.Range(0, runs).Select(_ => Run(city, ticks)).ToArray();
    Print(results);
}

int Option(string name, int usual) =>
    args.FirstOrDefault(word => word.StartsWith($"--{name}=", StringComparison.Ordinal)) is { } word
        ? int.Parse(word.AsSpan(name.Length + 3), CultureInfo.InvariantCulture)
        : usual;

static Result Run(World start, int ticks)
{
    Watch[] systems = [.. GameRules.Systems().Select(Watch.Of)];
    var world = start.Copy(systems);
    // The rules run beside the picture, so each tick ends with a copy for the screen. The next tick pays for it.
    // The screen keeps the last two, so their memory lives longer than one tick.
    var shown = new World[2];
    var veil = Veil.Of(world);
    var copy = new Watch("(copy for screen)", world => shown[world.Now % shown.Length] = world.Copy([]));
    var cover = new Watch("(what a city sees)", world => shown[world.Now % shown.Length] = veil!.Cover(world.Copy([])));
    var whole = new Watch("whole tick", world =>
    {
        world.Tick();
        (veil is null ? copy : cover).Tick(world);
    });
    var cleanings = 0;
    for (var i = 0; i < WarmUp + ticks; i++)
    {
        if (i == WarmUp)
        {
            cleanings = GC.CollectionCount(0);
            foreach (var watch in (Watch[])[whole, .. systems, veil is null ? copy : cover])
            {
                watch.IsOn = true;
            }
        }
        if (i % OrderPause == 0)
        {
            GrownCity.Extend(world);
        }
        whole.Tick(world);
    }
    GC.KeepAlive(shown);
    return new(GrownCity.People(start), GrownCity.People(world), world.StateHash(), GC.CollectionCount(0) - cleanings, SaveFile.Payload(world).Length, [whole, .. systems, veil is null ? copy : cover]);
}

// Each number is the middle one of all runs.
static void Print(Result[] results)
{
    var first = results[0];
    string Middle(int row, Func<Watch, double> value, string format) =>
        Watch.At(results.Select(result => value(result.Watches[row])), 500).ToString(format, CultureInfo.InvariantCulture);
    Console.WriteLine($"{first.Start} people at the start, {first.End} at the end, hash {string.Join(' ', results.Select(result => $"{result.Hash:x16}").Distinct())}, "
        + $"{string.Join(' ', results.Select(result => result.Cleanings))} memory cleanings, a save has {first.Save / 1_000} kB");
    Console.WriteLine();
    Console.WriteLine($"| {"System",-18} | Mean ms | Middle ms | Slowest 1% ms | Slowest ms | kB in a tick |");
    Console.WriteLine($"| {new string('-', 18)} | ------: | --------: | ------------: | ---------: | -----------: |");
    for (var i = 0; i < first.Watches.Length; i++)
    {
        Console.WriteLine($"| {first.Watches[i].Name,-18} | {Middle(i, watch => watch.MeanTime, "0.000"),7} | {Middle(i, watch => watch.Time(500), "0.000"),9} | {Middle(i, watch => watch.Time(990), "0.00"),13} | "
            + $"{Middle(i, watch => watch.Time(1_000), "0.0"),10} | {Middle(i, watch => watch.BytesPerTick / 1_000, "0.0"),12} |");
    }
    Console.WriteLine();
}

internal sealed record Result(int Start, int End, ulong Hash, int Cleanings, int Save, Watch[] Watches);
