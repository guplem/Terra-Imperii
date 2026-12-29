using System.Globalization;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Measure;

/// <summary>
/// The first two hours of a good player, in minutes at the normal speed: the people, their work, and when each new building
/// is ready. It also says how long the neighbors save for one building. Do it before and after a change of the start.
/// With <c>TERRA_START_SAVES=folder</c>, it writes the saved games of the land with this number instead, one for each half hour.
/// </summary>
internal static class Starts
{
    private const int Minute = 60 * World.TicksPerSecond;
    private const int Look = 50;
    private static readonly int[] Moments = [10, 30, 60, 120];

    public static void Print(int seeds, int years)
    {
        if (Environment.GetEnvironmentVariable("TERRA_START_SAVES") is { } folder)
        {
            Save(folder, (ulong)seeds);
            return;
        }
        Player.FollowsGoals = true;
        var games = Enumerable.Range(1, seeds).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, years)).ToArray();
        Console.WriteLine($"{seeds} cities of a good player. Means of all.");
        Console.WriteLine();
        Console.WriteLine("| Minute | People | With work | Free adults | Buildings |");
        Console.WriteLine("| --: | --: | --: | --: | --: |");
        for (var i = 0; i < Moments.Length; i++)
        {
            string Mean(Func<Moment, int> number) => games.Average(game => number(game.Moments[i])).ToString("0.0", CultureInfo.InvariantCulture);
            Console.WriteLine($"| {Moments[i]} | {Mean(at => at.People)} | {Mean(at => at.Jobs)} | {Mean(at => at.Free)} | {Mean(at => at.Buildings)} |");
        }
        Console.WriteLine();
        Console.WriteLine("| First ready building | Minute, middle of all | In so many cities |");
        Console.WriteLine("| --- | --: | --: |");
        foreach (var ready in games.SelectMany(game => game.Ready).GroupBy(item => item.Key, item => item.Value).Select(group => (Type: group.Key, All: group.Order().ToArray())).OrderBy(item => item.All[item.All.Length / 2]))
        {
            Console.WriteLine($"| {ready.Type} | {ready.All[ready.All.Length / 2]} | {ready.All.Length} |");
        }
        Console.WriteLine();
        var breads = games.Where(game => game.Bread > 0).Select(game => game.Bread).Order().ToArray();
        Console.WriteLine(breads.Length == 0 ? "No city baked bread." : $"The first bread: minute {breads[breads.Length / 2]} in the middle of all, {breads[0]} to {breads[^1]}, in {breads.Length} cities.");
        var pays = games.Where(game => game.Pay > 0).Select(game => game.Pay).Order().ToArray();
        Console.WriteLine(pays.Length == 0 ? "No city paid." : $"The first pay: minute {pays[pays.Length / 2]} in the middle of all, {pays[0]} to {pays[^1]}, in {pays.Length} cities.");
        Console.WriteLine();
        Console.WriteLine($"The longest time that a neighbor saved for one building, or that its site stood, in {years} years: {string.Join(", ", games.OrderByDescending(game => game.Saved).Take(5).Select(game => FormattableString.Invariant($"{game.SavedFor} {game.Saved / (double)Calendar.TicksPerYear:0.00} years")))}.");
    }

    // One saved game for each half hour, to look at the city with `bun run capture out.png --save=file`.
    private static void Save(string folder, ulong seed)
    {
        var world = NewGame.Create(GameChoices.Land(seed), GameRules.Systems());
        var player = new Player(true);
        Directory.CreateDirectory(folder);
        while (world.Now <= Moments[^1] * Minute)
        {
            if (world.Now % (30 * Minute) == 0)
            {
                File.WriteAllBytes(Path.Combine(folder, $"minute-{world.Now / Minute}.terra"), SaveFile.Write(world, new SaveHeader { Speed = 1 }, []));
            }
            player.Tick(world);
            world.Tick();
        }
    }

    private static Game Play(ulong seed, int years)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        var player = new Player(true);
        List<Moment> moments = [];
        Dictionary<BuildingType, int> ready = [];
        var (saved, savedFor) = (0L, default(BuildingType));
        var (bread, pay) = (0, 0);
        Dictionary<Entity, long> begun = [];
        while (world.Now <= Math.Max(Moments[^1] * Minute, (long)years * Calendar.TicksPerYear))
        {
            player.Tick(world);
            world.Tick();
            if (world.Now % Look != 0)
            {
                continue;
            }
            foreach (var (_, plan) in world.All<CityPlan>())
            {
                if (plan.IsSaving && world.Now - plan.Since > saved)
                {
                    (saved, savedFor) = (world.Now - plan.Since, plan.Goal);
                }
            }
            // A site that waits for a good is as bad as a city that saves for it.
            foreach (var (entity, building) in world.All<Building>().Where(item => Ownership.Of(world, item.Entity) != Ownership.FirstCity && world.Has<Site>(item.Entity)))
            {
                if (begun.TryAdd(entity, world.Now) || world.Now - begun[entity] <= saved)
                {
                    continue;
                }
                (saved, savedFor) = (world.Now - begun[entity], building.Type);
            }
            if (pay == 0 && CoinRules.Pays(world))
            {
                pay = (int)(world.Now / Minute);
            }
            if (world.Now > Moments[^1] * Minute)
            {
                continue;
            }
            if (bread == 0 && GoodsLog.Of(world).Made[Good.Bread] > 0)
            {
                bread = (int)(world.Now / Minute);
            }
            var buildings = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => Storage.IsReady(world, item.Entity)).ToArray();
            foreach (var type in buildings.Select(item => item.Component.Type).Distinct())
            {
                ready.TryAdd(type, (int)(world.Now / Minute));
            }
            if (Moments.Any(minute => world.Now == minute * Minute))
            {
                var people = Ownership.All<Needs>(world, Ownership.FirstCity);
                var jobs = Ownership.All<Job>(world, Ownership.FirstCity).Count;
                var adults = people.Count(item => Sim.Citizens.Body.IsAdult(world.Get<Sim.Citizens.Citizen>(item.Entity), world.Now));
                moments.Add(new(people.Count, jobs, adults - jobs, buildings.Length));
            }
        }
        return new(moments, ready, saved, savedFor, bread, pay);
    }

    private sealed record Moment(int People, int Jobs, int Free, int Buildings);

    private sealed record Game(IReadOnlyList<Moment> Moments, IReadOnlyDictionary<BuildingType, int> Ready, long Saved, BuildingType SavedFor, int Bread, int Pay);
}
