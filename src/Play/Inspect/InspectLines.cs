using System.Globalization;
using System.Text.RegularExpressions;
using Terra.Play.Time;
using Terra.Sim.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Play.Inspect;

/// <summary>
/// The text of F3: what the game knows about the picture, so that one screenshot tells an agent what goes wrong. It is
/// short English for agents, and not one of the texts of the game. It reads only the world that the screen shows.
/// </summary>
public static partial class InspectLines
{
    /// <param name="world">What the city of the player sees.</param>
    /// <param name="facts">What only the screen knows.</param>
    /// <param name="thing">The selected thing or the one below the pointer, or 0.</param>
    public static IReadOnlyList<string> Of(World world, InspectFacts facts, int thing)
    {
        var choices = GameChoices.Of(world);
        var now = world.Now;
        var players = facts.Players == 0 ? "alone" : $"network {(facts.IsHost ? "host" : "guest")}, {facts.Players} players";
        List<string> lines =
        [
            Line($"v{Clean(facts.Version)} · {players} · {(facts.Speed == 0 ? "paused" : $"speed {facts.Speed}")}"),
            Line($"year {(now / Calendar.TicksPerYear) + 1} {Clock.SeasonOf(now)} · {DayHour.At(facts.Ticks):F1} h · tick {now}"),
            Line($"{Land(choices)} · {world.All<Citizen>().Count} people known"),
            "",
            "Same place: bun run capture",
            Line($"  {Options(choices, facts)}"),
            Line($"  --view={facts.View}{(facts.IsLed ? " (near the led body)" : "")}"),
        ];
        if (facts.Below is var (x, z))
        {
            lines.Add(Pointer(world, x, z));
        }
        lines.AddRange(
        [
            "",
            .. facts.SlowestFps > 0
                ? (string[])
                [
                    Line($"FPS {facts.Fps:F0} · slowest 1% {facts.SlowestFps:F0} · longest {facts.LongestMs:F0} ms"),
                    Line($"processor {facts.ProcessorMs:F1} ms · card {facts.CardMs:F1} ms · tick {facts.TickMs:F1} ms"),
                ]
                : [Line($"FPS {facts.Fps:F0} · tick {facts.TickMs:F1} ms · F3 was off, so nothing else is measured")],
            Line($"{facts.Triangles} triangles · {facts.DrawCalls} draw calls · {facts.MemoryMb} MB"),
            Line($"this text costs {facts.OwnMs:F1} ms, 4 times a second"),
            "",
            "in picture / known:",
            Line($"  people {facts.PeopleSeen}/{world.All<Citizen>().Count} · wild animals {facts.AnimalsSeen}/{world.All<WildHerd>().Sum(herd => herd.Component.Animals)} · trees {facts.TreesSeen}/{world.All<Tree>().Count}"),
            Line($"  piles {facts.PilesSeen}/{world.All<Pile>().Count} · buildings {facts.BuildingsSeen}/{world.All<Building>().Count} · carts {facts.CartsSeen}/{world.All<Carrier>().Count}"),
            "",
            Line($"quality {facts.Quality}{(facts.IsLowered ? " (lowered by the game)" : "")} · scale {facts.Scale:F2} · {(facts.Limit == 0 ? "no FPS limit" : $"limit {facts.Limit} FPS")}"),
            Line($"detail near to far: people {Steps(facts.PeopleDetails)}; trees {Steps(facts.TreeDetails)}"),
            Line($"far away: plants x{facts.PlantReach:F1} · shadows x{facts.ShadowReach:F1} · grass {facts.Grass * 100:F0}%"),
            Line($"{Clean(facts.Card)} · {Clean(facts.Processor)} · {facts.Window.Width}x{facts.Window.Height}"),
        ]);
        if (thing != 0 && ThingLines.Of(world, thing, facts.Floor) is { Count: > 0 } about)
        {
            lines.Add("");
            lines.AddRange(about);
        }
        return lines;
    }

    /// <summary>A text of the computer, with no path and no address of a network.</summary>
    public static string Clean(string text) => Secret().Replace(text, "?").Trim();

    // A path of Windows or of Unix, also one in quotes or with a space, and an address of four or of many parts.
    [GeneratedRegex(@"\b[A-Za-z]:[\\/](?!/)[^·]*|(?<![\w:/])(~/|/(home|Users|root|tmp|var|private|mnt|media|opt|usr|run)/)[^·'""()]*|(?<!\S)[~/\\]\S+|\b\d{1,3}(\.\d{1,3}){3}\b|\b([0-9a-fA-F]{0,4}:){3,}[0-9a-fA-F]{0,4}")]
    private static partial Regex Secret();

    internal static string Line(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static string Steps(IReadOnlyList<int> counts) => string.Join('/', counts);

    private static string Land(GameChoices? choices) =>
        choices is null ? "land unknown (old save)"
        : choices.Place.Length > 0 ? $"map {choices.Place}" : $"land {choices.Scale}, seed {choices.Number}";

    // The options that make the same land at its start, and the light of this moment.
    private static string Options(GameChoices? choices, InspectFacts facts)
    {
        var year = facts.Ticks % Calendar.TicksPerYear / Calendar.TicksPerYear;
        var light = Line($"--time={DayHour.At(facts.Ticks):F1} --season={year:F2}");
        if (choices is null)
        {
            return light;
        }
        List<string> options = choices.Place.Length > 0 ? [$"--map={choices.Place}"] : [Line($"--seed={choices.Number}"), $"--land={choices.Scale}"];
        options.Add(choices.Neighbors.Count == 0 ? "--neighbor=0" : $"--neighbor={string.Join(',', choices.Neighbors.Select(item => item.People))}".ToLowerInvariant());
        if (choices.People != Civilization.Rome)
        {
            options.Add($"--civilization={choices.People}");
        }
        if (choices.Materials != default)
        {
            options.Add($"--materials={choices.Materials}");
        }
        if (!choices.Vision.IsAbsolute)
        {
            options.Add(choices.Vision.IsMapKnown ? "--vision=fog" : choices.Vision.HasFog ? "--vision=explore" : "--vision=explore-only");
        }
        options.Add(light);
        return string.Join(' ', options);
    }

    private static string Pointer(World world, int x, int z)
    {
        var at = new Position(x, z);
        var cell = Cell.Of(at);
        if (Sights.Of(world, Ownership.FirstCity, at) == View.Unknown)
        {
            return Line($"pointer: cell {cell.C},{cell.R} · not explored");
        }
        var land = world.All<Land>()[0].Component;
        return Line($"pointer: cell {cell.C},{cell.R} · height {land.HeightAt(x, z) / 1000.0:F2} m · {land.GroundAt(x, z)}");
    }
}
