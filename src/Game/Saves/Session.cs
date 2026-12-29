using System.Globalization;
using Godot;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Play.Benchmark;
using Terra.Play.Civilizations;
using Terra.Play.Saves;
using Terra.Play.Setup;
using Terra.Sim.Civilizations;
using Terra.Sim.Deposits;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Saves;

/// <summary>What the scene shows: one city to play, or a city behind the start menu.</summary>
/// <param name="World">The state of the rules.</param>
/// <param name="Header">What the save knew about the player, or an empty one for a new city.</param>
/// <param name="IsMenu">The player does not play this city. Nothing of it is saved.</param>
/// <param name="File">The file that has exactly this city, or null for a city that is not on the disk.</param>
/// <param name="IsTrip">The camera trip of the benchmark goes through it.</param>
/// <param name="Turns">The other players of a shared city, or null.</param>
/// <param name="SavedChoices">The choices of the player that are on the disk, when the header already has newer ones.</param>
public sealed record Start(SimWorld World, SaveHeader Header, bool IsMenu = false, FileMark? File = null, bool IsTrip = false, ITurns? Turns = null, (string Wins, string Wish, string Pins, int MenuStage, string Notices)? SavedChoices = null)
{
    /// <summary>
    /// A saved city behind the start menu. Its rules stand still, so "Continue" goes on from the moment on the screen.
    /// </summary>
    public bool Waits => IsMenu && File is not null;
}

/// <summary>
/// Makes and opens the games, and holds the one of the next scene. <see cref="Terra.Game.Curtains.Passage"/> leads there. Each game is a new scene, so nothing of the old city can stay. `--menu=1` shows
/// the start menu together with other options, and `--saves=folder` uses another folder for the saves.
/// </summary>
internal static class Session
{
    /// <summary>The map of the first start. It is a beautiful one.</summary>
    public const ulong FirstMap = 12;

    private const string LastGame = "new-game";

    private static Start? _next;

    /// <summary>The scene goes away because another city comes, and not because the game closes.</summary>
    public static bool IsChanging => _next is not null;

    public static SaveFolder Folder { get; } = new(Arguments.Value("saves") ?? (Arguments.Value("robot") is null ? Path.Combine(OS.GetUserDataDir(), "saves") : RobotFolder()));

    /// <summary>
    /// A game for a picture, a measure or a robot has options. It starts at once, and it saves nothing by itself, so it never
    /// touches the saves of a real player.
    /// </summary>
    public static bool IsForPlayer { get; } =
        Settings.IsOfPlayer || Arguments.Value("menu") is not null;

    /// <summary>
    /// The civilizations on the page of a new game. `--civilizations=all` also shows the ones that are not ready, for a
    /// picture or a robot.
    /// </summary>
    public static IReadOnlyList<Civilization> Offered { get; } =
        Arguments.Value("civilizations") == "all" ? Enum.GetValues<Civilization>() : CivilizationKinds.Offered;

    /// <summary>The city that waits while the speed test runs. Null goes back to the start menu.</summary>
    public static Start? Waiting { get; set; }

    /// <summary>The speed test is over: the city that waits comes back.</summary>
    public static Start? TakeWaiting()
    {
        var city = Waiting;
        Waiting = null;
        return city;
    }

    /// <summary>The game of the scene that begins now. Any thread can call it.</summary>
    public static Start Take()
    {
        var start = _next;
        _next = null;
        return start ?? (Arguments.Value("benchmark") is not null ? ForTrip() : IsForPlayer ? Menu() : ForOptions());
    }

    /// <summary>What the page of a new game begins with: the choices of the last game, or good ones for the first game.</summary>
    public static GameSetup Setup() => new(Offered, key => Settings.Text(LastGame, key));

    /// <summary>The next page of a new game begins with these choices.</summary>
    public static void Remember(GameSetup setup) =>
        Settings.Set(LastGame, write => setup.Memory.ToList().ForEach(each => write(each.Key, each.Option)));

    /// <summary>A new city. Nothing else begins a game: the page, the options of a picture and a shared city all make these choices.</summary>
    /// <param name="choices">What the player chose.</param>
    /// <param name="imperium">The name that the player wrote, or empty for one by chance.</param>
    public static Start New(GameChoices choices, string imperium = "") =>
        new(NewGame.Create(choices, []), new SaveHeader { City = Random.Shared.NextInt64(1, long.MaxValue), Imperium = CleanName.Of(imperium, SaveHeader.LongestName), Speed = 1 });

    // `--vision=fog` (a known map with fog of war), `explore` (a map to explore with fog) and `explore-only` (without fog). Else all
    // is visible.
    private static Vision VisionOfOptions() => Arguments.Value("vision") switch
    {
        "fog" => new(true, true),
        "explore" => new(false, true),
        "explore-only" => new(false, false),
        _ => Vision.Absolute,
    };

    // `--map=latium` is a real place, and `--seed=2` a new land. `--civilization=egypt` also opens a civilization that is not
    // ready for a player. `--neighbor=egypt,rome` chooses the people of the other cities,
    // `--neighbor=3` takes three by surprise, and `--neighbor=0` leaves them out.
    // `--land=large` or `--land=verylarge` makes a new land larger.
    // `--materials=scarce` or `--materials=endless` changes what the ground has.
    private static GameChoices OfOptions()
    {
        var people = Arguments.Value("civilization") is { } name ? Enum.Parse<Civilization>(name, true) : Civilization.Rome;
        var land = Arguments.Value("map") is { } map
            ? GameChoices.At(map)
            : GameChoices.Land(Arguments.Value("seed") is { } seed ? ulong.Parse(seed, CultureInfo.InvariantCulture) : FirstMap) with { Scale = ScaleOfOptions() };
        return land with { People = people, Vision = VisionOfOptions(), Neighbors = NeighborsOf(people, land.Number), Materials = Enum.TryParse<Materials>(Arguments.Value("materials"), true, out var materials) ? materials : Materials.Plenty };
    }

    private static LandScale ScaleOfOptions() => Enum.TryParse<LandScale>(Arguments.Value("land"), true, out var scale) ? scale : LandScale.Small;

    private static NeighborList NeighborsOf(Civilization people, ulong number)
    {
        if (Arguments.Value("neighbor") is { } wished && !int.TryParse(wished, CultureInfo.InvariantCulture, out _))
        {
            return [.. wished.Split(',').Select(name => Enum.Parse<Civilization>(name, true))];
        }
        List<Civilization> there = [people];
        for (var i = 0; i < int.Parse(Arguments.Value("neighbor") ?? "1", CultureInfo.InvariantCulture); i++)
        {
            there.Add(CivilizationKinds.NeighborOf(there, Offered, number));
        }
        return [.. there.Skip(1)];
    }

    /// <summary>
    /// The town of the benchmark, and a neighbor that grew as much as in a long game. It is the same each time.
    /// `--neighbor=0` leaves the neighbor out, to measure what it costs, and `--land=large` takes the trip on a larger land.
    /// </summary>
    public static Start ForTrip()
    {
        var land = GameChoices.Land(Trip.Map) with { Scale = ScaleOfOptions() };
        var world = NewGame.Create(land with { Neighbors = NeighborsOf(land.People, land.Number) }, []);
        Demo.GrowNeighbors(world, Trip.Neighbors);
        Demo.Prepare(world, "town", Trip.People, Trip.SecondsBefore);
        return new(world, new SaveHeader { Speed = 1 }, true, IsTrip: true);
    }

    /// <summary>The city of a file. A bad file throws a <see cref="SaveException"/>.</summary>
    public static Start Open(string file)
    {
        var (header, world, mark) = Folder.Load(file, []);
        return new(world, header, File: mark);
    }

    /// <summary>Moves a save to the bin of the computer, so a mistake is not the end. It is false when that fails.</summary>
    public static bool Delete(string file)
    {
        if (Arguments.Value("robot") is null)
        {
            return OS.MoveToTrash(file) == Error.Ok;
        }
        File.Delete(file);
        return true;
    }

    /// <summary>The next scene has this game. Only <see cref="Terra.Game.Curtains.Passage"/> changes the scene.</summary>
    public static void Prepare(Start next)
    {
        _next = next;
        Together.KeepOnly(next.Turns);
    }

    // The options of `Demo` make the city of a picture or a test. `--save=file.terra` opens a save, for a picture of a
    // city from `bun run rivals watch`.
    private static Start ForOptions()
    {
        var start = Arguments.Value("save") is { } save ? Open(save) : New(OfOptions());
        Demo.Prepare(start.World);
        DuelScene.Prepare(start.World);
        start = Arguments.Value("shared") is null ? start : Together.Host(start);

        // The check of the motion needs a city with no player and with no tick of the rules, so that only its camera moves.
        return Arguments.Value("motion") is null ? start : start with { IsMenu = true, File = null, Header = start.Header with { Speed = 0 } };
    }

    // Each robot has its own folder. So it never sees the saves of the player, and two robots at the same time never
    // delete the saves of each other.
    private static string RobotFolder()
    {
        var all = Path.Combine(Path.GetTempPath(), "terra-robot-saves");
        var own = Path.Combine(all, System.Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
        Directory.CreateDirectory(all);
        foreach (var old in Directory.GetDirectories(all))
        {
            if (old == own || Directory.GetCreationTimeUtc(old) < DateTime.UtcNow.AddDays(-1))
            {
                Directory.Delete(old, true);
            }
        }
        Directory.CreateDirectory(own);
        return Path.Combine(own, "saves");
    }

    /// <summary>The start menu. The last city of the player lives behind it.</summary>
    public static Start Menu() => Folder.OpenNewest([]) is { } save
        ? new(save.World, save.Header, true, save.Mark)
        : New(OfOptions()) with { IsMenu = true };
}
