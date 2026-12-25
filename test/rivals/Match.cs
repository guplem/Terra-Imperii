using System.Collections.Concurrent;
using Terra.Measure;
using Terra.Sim;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Terrain;

namespace Terra.Rivals;

/// <summary>Plays whole games with no screen, where a mayor leads every city.</summary>
internal static class Match
{
    /// <summary>A traveller or a site lasts much longer than these ticks.</summary>
    private const int Look = 10;

    /// <summary>The name of the robot in the tables.</summary>
    public const string Robot = "robot";

    /// <summary>One game, or null when the land has no place for a second city.</summary>
    /// <param name="land">The number of the land.</param>
    /// <param name="first">The mayor in the place of the player, or null for the robot that plays like a person.</param>
    /// <param name="second">The mayor of each neighbor.</param>
    /// <param name="years">The years of the game.</param>
    /// <param name="choices">The people of the first city, which are also those of the others, how many others there are, and what all see.</param>
    /// <param name="atTheEnd">Gets the last moment of the world.</param>
    public static Game? Play(ulong land, Mayor? first, Mayor second, int years, GameChoices choices, Action<World>? atTheEnd = null)
    {
        var clock = new DecisionClock(first, second);
        var robot = first == null ? new Player(true) : null;
        ISystem[] systems = [.. GameRules.Systems(clock.Leader).Select(clock.Of)];
        var world = NewGame.Create(choices with { Number = land, Neighbors = [.. Enumerable.Repeat(choices.People, Math.Max(1, choices.Neighbors.Count))] }, systems);
        var cities = Ownership.Cities(world);
        if (cities.Count < 2)
        {
            return null;
        }
        var watches = cities.Select((city, place) => new CityWatch(world, city, place)).ToArray();
        var wars = new WarWatch(world, cities);
        for (var i = 1; i <= years * Calendar.TicksPerYear; i++)
        {
            robot?.Tick(world);
            world.Tick();
            if (i % Look == 0)
            {
                wars.Look();
                foreach (var watch in watches)
                {
                    watch.Look();
                }
            }
        }
        atTheEnd?.Invoke(world);
        return new(
            land, [.. watches.Select((watch, place) => watch.Tell((place == 0 ? first?.Name ?? Robot : second.Name), land) with
            {
                DecisionTime = clock.Tell(Math.Min(place, 1)).Mean,
                SlowestDecision = clock.Tell(Math.Min(place, 1)).Slowest,
            })], wars.Tell());
    }

    /// <summary>
    /// Each land two times beside the same neighbor: with the mayor and with the robot in the place of the player.
    /// </summary>
    public static Game[] PlayRobot(IReadOnlyList<ulong> lands, Mayor mayor, int years, GameChoices choices) =>
        PlayAll([.. lands.SelectMany(land => new[] { (land, (Mayor?)mayor, Mayors.All[0]), (land, null, Mayors.All[0]) })], years, choices);

    /// <summary>
    /// Every land with these two mayors, on all cores. Two different ones play each land two times, with the places
    /// changed. For one mayor against itself, the second game would be the same one again.
    /// </summary>
    public static Game[] PlayAll(IReadOnlyList<ulong> lands, Mayor one, Mayor other, int years, GameChoices choices) =>
        PlayAll([.. lands.SelectMany(land => one == other ? [(land, one, one)] : new[] { (land, (Mayor?)one, other), (land, other, one) })], years, choices);

    private static Game[] PlayAll((ulong Land, Mayor? First, Mayor Second)[] plan, int years, GameChoices choices)
    {
        // The order of the results is the one of the plan, whichever core is ready first.
        var games = new Game?[plan.Length];
        // Each core takes one game at a time. In groups, the last core still plays two games when the others are ready.
        var turns = Partitioner.Create(Enumerable.Range(0, plan.Length), EnumerablePartitionerOptions.NoBuffering);
        Parallel.ForEach(turns, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            games[i] = Play(plan[i].Land, plan[i].First, plan[i].Second, years, choices));
        return [.. games.OfType<Game>()];
    }
}
