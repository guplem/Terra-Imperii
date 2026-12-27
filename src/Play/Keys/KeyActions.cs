using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Knowledge;
using Terra.Sim.Money;

namespace Terra.Play.Keys;

/// <summary>
/// All that a key does, with its first key. These follow Age of Empires 4. A new command and a new building come in by
/// themselves, from <see cref="Commands"/> and <see cref="BuildMenu"/>.
/// </summary>
public static class KeyActions
{
    public static readonly KeyAction CameraAhead = Own("CameraAhead", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "W");
    public static readonly KeyAction CameraBack = Own("CameraBack", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "S");
    public static readonly KeyAction CameraLeft = Own("CameraLeft", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "A");
    public static readonly KeyAction CameraRight = Own("CameraRight", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "D");
    public static readonly KeyAction TurnLeft = Own("TurnLeft", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "Q");
    public static readonly KeyAction TurnRight = Own("TurnRight", KeyGroup.Camera, KeyTime.City | KeyTime.Placing, "E");
    public static readonly KeyAction Home = Own("Home", KeyGroup.Camera, KeyTime.Above, "H");

    public static readonly KeyAction NextIdle = Own("NextIdle", KeyGroup.People, KeyTime.Above, KeyNames.Dot);
    public static readonly KeyAction NextType = Own("NextType", KeyGroup.People, KeyTime.City | KeyTime.Placing, "Tab");

    public static readonly KeyAction Neighbors = Own("Neighbors", KeyGroup.People, KeyTime.Above, "N");

    public static readonly KeyAction Life = Own("Life", KeyGroup.People, KeyTime.Above, "L");

    public static readonly KeyAction Knowledge = Own("Knowledge", KeyGroup.People, KeyTime.Above, "K");

    /// <summary>The page of the chest. While the switch of the coins is off, it is no action: else a player who gave this key to another action would lose it.</summary>
    public static readonly KeyAction Chest = Own("Chest", KeyGroup.People, KeyTime.Above, "P");

    public static readonly KeyAction Build = Own("Build", KeyGroup.Building, KeyTime.Above, "B");
    public static readonly KeyAction Rotate = Own("Rotate", KeyGroup.Building, KeyTime.Placing, "R");
    public static readonly KeyAction GoToStone = Own("GoToStone", KeyGroup.Building, KeyTime.Placing, "F");

    public static readonly KeyAction NextPage = Own("NextPage", KeyGroup.Menu, KeyTime.Pages, "Tab");

    public static readonly KeyAction Pause = Own("Pause", KeyGroup.Time, KeyTime.Always, "Space");
    public static readonly KeyAction Faster = Own("Faster", KeyGroup.Time, KeyTime.Above, KeyNames.Plus);
    public static readonly KeyAction Slower = Own("Slower", KeyGroup.Time, KeyTime.Above, KeyNames.Minus);
    public static readonly KeyAction Save = Own("Save", KeyGroup.Time, KeyTime.Always, "F5");
    public static readonly KeyAction Music = Own("Music", KeyGroup.Time, KeyTime.Always, "M");

    public static readonly KeyAction WalkAhead = Own("WalkAhead", KeyGroup.Body, KeyTime.Body, "W");
    public static readonly KeyAction WalkBack = Own("WalkBack", KeyGroup.Body, KeyTime.Body, "S");
    public static readonly KeyAction WalkLeft = Own("WalkLeft", KeyGroup.Body, KeyTime.Body, "A");
    public static readonly KeyAction WalkRight = Own("WalkRight", KeyGroup.Body, KeyTime.Body, "D");
    public static readonly KeyAction Work = Own("Work", KeyGroup.Body, KeyTime.Body, "E");
    public static readonly KeyAction Dodge = Own("Dodge", KeyGroup.Body, KeyTime.Body, "Q");
    public static readonly KeyAction ChangeView = Own("ChangeView", KeyGroup.Body, KeyTime.Body, "V");

    private static readonly Dictionary<Command, KeyAction> OfCommands = Enum.GetValues<Command>().ToDictionary(command => command, Make);

    private static readonly Dictionary<Design, KeyAction> OfBuildings = BuildMenu.Pages
        .SelectMany((page, number) => page.Entries.Select(entry => (entry.Design, Action: Make(entry.Design, entry.Key, number))))
        .ToDictionary(item => item.Design, item => item.Action);

    /// <summary>In the order of the page of the keys. Nobody learns from others while the knowledge is off, so these keys wait.</summary>
    public static IReadOnlyList<KeyAction> All { get; } =
    [
        .. ((KeyAction[])
        [
            CameraAhead, CameraBack, CameraLeft, CameraRight, TurnLeft, TurnRight, Home,
            .. OfCommands.Values, NextIdle, NextType, Neighbors, Life, Knowledge, .. CoinRules.IsOn ? (KeyAction[])[Chest] : [],
            Build, Rotate, GoToStone,
            .. OfBuildings.Values, NextPage,
            Pause, Faster, Slower, Save, Music,
            WalkAhead, WalkBack, WalkLeft, WalkRight, Work, Dodge, ChangeView,
        ]).OrderBy(action => action.Group),
    ];

    private static readonly Dictionary<string, KeyAction> ByName = All.ToDictionary(action => action.Name);

    public static KeyAction Of(Command command) => OfCommands[command];

    /// <summary>The key of a building in the menu, or null when it is on no page.</summary>
    public static KeyAction? Of(Design design) => OfBuildings.GetValueOrDefault(design);

    /// <summary>Says if a city of this people can ever use the action. It never learns its own building from others.</summary>
    public static bool IsFor(KeyAction action, Civilization people) =>
        !OfBuildings.Any(item => item.Value == action && item.Key.People == people);

    public static KeyAction? Named(string name) => ByName.GetValueOrDefault(name);

    /// <summary>The moment while this page of the menu of buildings is open.</summary>
    public static KeyTime OfPage(int page) => (KeyTime)((int)KeyTime.FirstPage << page);

    private static KeyAction Own(string name, KeyGroup group, KeyTime at, string key) => new(name, $"keys.{name}", group, at, key);

    private static KeyAction Make(Design design, char key, int page) =>
        new($"{design.People}{design.Type}", BuildingWords.KeyOf(design), KeyGroup.Menu, OfPage(page), $"{key}");

    private static KeyAction Make(Command command)
    {
        var (group, at) = command switch
        {
            Command.GiveWork or Command.TakeControl or Command.LeaveJob or Command.PutDown
                or Command.Attack or Command.Hold or Command.Remember => (KeyGroup.People, KeyTime.People),
            Command.Center => (KeyGroup.People, KeyTime.City),
            Command.CancelSite or Command.First => (KeyGroup.Building, KeyTime.Site),
            Command.KeepBuilding => (KeyGroup.Building, KeyTime.Demolition),
            Command.BuildAnother => (KeyGroup.Building, KeyTime.Site | KeyTime.House),
            _ => (KeyGroup.Building, KeyTime.House),
        };
        return new($"{command}", command == Command.Center ? "keys.Center" : $"command.{command}", group, at, $"{Commands.Key(command)}");
    }
}
