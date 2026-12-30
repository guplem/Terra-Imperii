using System.Globalization;
using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// A player who knows only the list of the notices: one click on a row, and then the button of the panel. It proves that the
/// notices alone lead a village through its first winter. The deaf one reads all rows but those about wood and food. The hasty one
/// also builds what the careless player builds, so the sites take the wood.
/// </summary>
internal sealed class Reader(World world, bool isDeaf)
{
    /// <summary>Somebody who plays calmly does something each half minute.</summary>
    private const int Pause = 30 * World.TicksPerSecond;
    private const int Look = 50;
    private const int Gatherers = 2;
    private static readonly string[] OfLacks = ["notice.LittleFuel", "notice.LittleFood", "notice.Freezing"];

    private readonly Texts _texts = Texts.Load("en");
    private readonly NoticeList _list = new();
    private readonly SmartClick _click = new(world);
    private readonly HashSet<string> _done = [];

    /// <summary>What the player did, in words.</summary>
    public List<string> Diary { get; } = [];

    /// <summary>Plays the first years of some lands and prints how the people lived.</summary>
    public static void Print(int lands, int first, int years, bool all)
    {
        Console.WriteLine($"A village on {lands} lands (from {first}) for {years} years. The player follows only the notices.");
        Console.WriteLine();
        Console.WriteLine("| Player | People at the start | At the end | Cold | Hunger | Thirst | Went away | Hours of cold, all people | Missing logs at the first snow, mean | Buttons |");
        Console.WriteLine("| --- | --: | --: | --: | --: | --: | --: | --: | --: | --: |");
        List<string> diary = [];
        foreach (var (isDeaf, isHasty) in ((bool, bool)[])[(false, false), (true, false), (false, true), (true, true)])
        {
            var lives = Enumerable.Range(first, lands).AsParallel().AsOrdered().Select(land => Live((ulong)land, years, isDeaf, isHasty)).ToArray();
            int Sum(Func<CityLog, int> of) => lives.Sum(life => of(life.Log));
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"| {(isDeaf ? "Leaves out wood and food" : "Reads all")}{(isHasty ? ", builds many huts" : "")} | {lives.Sum(life => life.First)} | {lives.Sum(life => life.Last)} | {Sum(log => log.DiedOfCold)} | {Sum(log => log.DiedOfHunger)} | {Sum(log => log.DiedOfThirst)} | {Sum(log => log.Left)} | {lives.Sum(life => life.Cold) * 24.0 / Calendar.TicksPerDay:0.0} | {lives.Average(life => life.Missing):0.0} | {lives.Sum(life => life.Diary.Count)} |"));
            if (!isDeaf)
            {
                diary = [.. diary, $"{(isHasty ? "Builds many huts" : "Only the notices")}.", .. (all ? lives : lives.Take(1)).SelectMany(life => life.Diary.Prepend($"Land {life.Land}:"))];
            }
        }
        Console.WriteLine();
        diary.ForEach(Console.WriteLine);
    }

    private sealed record Life(ulong Land, int First, int Last, CityLog Log, long Cold, int Missing, IReadOnlyList<string> Diary);

    private static Life Live(ulong land, int years, bool isDeaf, bool isHasty)
    {
        var builder = isHasty ? new Player(false) : null;
        var world = NewGame.Create(GameChoices.Land(land), GameRules.Systems());
        var reader = new Reader(world, isDeaf);
        var (first, cold, missing) = (People(world), 0L, 0);
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            if (world.Now % Pause == 0)
            {
                reader.Read();
            }
            builder?.Tick(world);
            world.Tick();
            cold += world.Now % Look == 0 ? Look * Ownership.All<Needs>(world, Ownership.FirstCity).Count(item => item.Component.Warmth == 0) : 0;
            missing = world.Now == 3 * Calendar.TicksPerDay ? Math.Max(0, Pantry.MissingFuel(world)) : missing;
        }
        return new(land, first, People(world), CityLog.Of(world), cold, missing, reader.Diary);
    }

    private static int People(World world) => Ownership.All<Needs>(world, Ownership.FirstCity).Count;

    // The first row whose button does something. Who pressed a button once waits until that row is gone or says another thing.
    private void Read()
    {
        // The search for food in the land runs beside the game. Here the same land must give the same table each time.
        _list.Update(world, _texts, Pause / (double)World.TicksPerSecond);
        WayOut.Wait(world);
        var shown = _list.Update(world, _texts);
        foreach (var row in NoticeList.Shown(shown).Where(row => !isDeaf || !OfLacks.Contains(row.Key)))
        {
            if (NextSteps.Of(world, _texts, _list.All, row.Target, row.Id) is { } step && Take(row, step))
            {
                Diary.Add($"  {CityWords.Date(_texts, world.Now)}, minute {world.Now / (60 * World.TicksPerSecond)}: \"{row.Line}\" -> [{step.Text}] {row.Text}");
                return;
            }
        }
    }

    private bool Take(Notice row, NextStep step)
    {
        switch (step.Kind)
        {
            case StepKind.Build when step.Build is { } type:
                return Player.Build(world, type);
            case StepKind.Importance when step.Build is { } work:
                OrderSystem.Give(world, new ChooseImportance(work, Importance.High));
                return true;
            case StepKind.Look when world.Has<Wild>(new(step.Thing)):
                // As the words say: some people, and a right click on the plants.
                int[] free = [.. world.Ours<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now) && !world.Has<Job>(item.Entity) && !Sent.Is(world, item.Entity)).Take(Gatherers).Select(item => item.Entity.Id)];
                return free.Length > 0 && Give(_click.At(free, step.Thing, world.Get<Position>(new(step.Thing))));
            case StepKind.Look:
                // The panel shows the free places, and a click on one calls somebody. One person for each place is enough for a calm player.
                return _done.Add($"{step.Thing}") && Give(_click.Call(new(step.Thing), []));
            default:
                return _done.Add($"{row.Id} {step.Text}");
        }
    }

    private bool Give(Response? answer)
    {
        foreach (var order in answer?.Orders ?? [])
        {
            OrderSystem.Give(world, order);
        }
        return answer?.Orders.Count > 0;
    }
}
