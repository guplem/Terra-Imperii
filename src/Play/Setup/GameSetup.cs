using System.Globalization;
using Terra.Play.Civilizations;
using Terra.Play.Maps;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;
using Terra.Sim.Deposits;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>
/// What the player chooses on the page of a new game. Each choice has a good value from the start, so the player can
/// begin at once.
/// </summary>
public sealed partial class GameSetup
{
    /// <summary>The land that nobody knows yet, in the choice "place".</summary>
    public const string NewLand = "new";
    public const string Place = "place";

    /// <summary>How large a new land is. A real place has its own size.</summary>
    public const string Size = "size";
    public const string People = "people";

    /// <summary>How many cities the computer leads.</summary>
    public const string Neighbors = "neighbors";
    public const string Amount = "materials";
    public const string Map = "map";
    public const string Cheats = "cheats";
    public const string Sight = "sight";

    private const string Surprise = "surprise";
    private const string SkillTopic = "skill";
    private const string TraitTopic = "trait";
    private const string HomeTopic = "home";

    /// <summary>Chance gives the neighbor a place, and the page does not show it. The game tells it to whoever looks.</summary>
    public const string UnknownHome = "unknown";

    /// <summary>Chance gives the neighbor a place, and the map shows it.</summary>
    public const string KnownHome = "known";

    /// <summary>One neighbor gives the calm start that we know best.</summary>
    private const int UsualNeighbors = 1;
    private const string Known = "known";
    private const string Explore = "explore";
    private const string All = "all";
    private const string Fog = "fog";
    private const string Off = "off";
    private const string On = "on";

    private readonly Dictionary<string, string> _chosen;

    // Which card stands on each place of the list. It gives the luck, so a neighbor that moves up keeps its place on the land.
    private readonly List<int> _cards = [.. Enumerable.Range(0, GameChoices.MostNeighbors)];
    private HomeMove? _move;
    private int? _last;
    private (string, ulong, LandScale)? _land;

    // Where the map shows the known neighbors, by their cards, as long as the land is the same.
    private Dictionary<int, int> _shown = [];

    /// <param name="offered">The civilizations that a player can choose.</param>
    /// <param name="last">The option of the last game for the name of a choice. A strange one gives the first option.</param>
    public GameSetup(IReadOnlyList<Civilization> offered, Func<string, string> last)
    {
        string[] names = [.. offered.Select(civilization => $"{civilization}")];
        string[] surprise = offered.Count > 1 ? [Surprise] : [];
        Civilization Of(string option, Civilization other) => option == Surprise ? other : Enum.Parse<Civilization>(option);

        // The order counts: a neighbor by surprise is another civilization than the ones before it.
        Choices =
        [
            new(Place, SetupPart.Map, [NewLand, .. RealPlaces.Names], "place", (game, option, _) => game with { Place = option == NewLand ? "" : option }),
            // Only the sizes that keep 30 pictures in a second on the laptop of the person. The very large one does not.
            new(Size, SetupPart.Land, ["large", "small"], "setup.size", (game, option, _) =>
                game.Place.Length > 0 ? game : game with { Scale = Enum.Parse<LandScale>(option, true) }),
            new(People, SetupPart.You, [.. names, .. surprise], "civilization", (game, option, luck) =>
                game with { People = Of(option, offered[(int)(luck % (ulong)offered.Count)]) }),
            new(Neighbors, SetupPart.Count, [.. Enumerable.Range(0, GameChoices.MostNeighbors + 1).Select(count => $"{count}")], "number", (game, option, _) =>
                game with { Neighbors = [.. Enumerable.Repeat(game.People, int.Parse(option, CultureInfo.InvariantCulture))] }) { Usual = $"{UsualNeighbors}" },
            .. Enumerable.Range(0, GameChoices.MostNeighbors).SelectMany(OfNeighbor),
            new(Amount, SetupPart.World, [.. Enum.GetNames<Materials>().Select(name => name.ToLowerInvariant())], "setup.materials", (game, option, _) =>
                game with { Materials = Enum.Parse<Materials>(option, true) }),
            new(Map, SetupPart.World, [Known, Explore], "setup.map", (game, option, _) => game with { Vision = game.Vision with { IsMapKnown = option == Known } }),
            new(Sight, SetupPart.World, [Fog, All], "setup.sight", (game, option, _) => game with { Vision = game.Vision with { HasFog = option == Fog } }),
            new(Cheats, SetupPart.World, [Off, On], "setup.cheats", (game, option, _) => game with { Cheats = option == On }),
        ];
        // Older versions had no number, only a neighbor or none. Later ones had one skill and one character for all neighbors.
        string Last(SetupChoice choice) => last(choice.Key) is { Length: > 0 } option ? option
            : choice.Key == Neighbors && last(NeighborAt(0)) == "none" ? "0"
            : choice.Topic is SkillTopic or TraitTopic ? last(choice.Topic) : "";
        _chosen = Choices.ToDictionary(choice => choice.Key, choice => Last(choice) is var option && choice.Options.Contains(option) ? option : choice.Usual);
        for (var place = NeighborCount; place < GameChoices.MostNeighbors; place++)
        {
            Forget(place);
        }

        // A new choice for a neighbor is one more row here, and its card shows it.
        IEnumerable<SetupChoice> OfNeighbor(int place) =>
        [
            new(NeighborAt(place), SetupPart.Neighbor, [.. surprise, .. names], "civilization", (game, option, luck) =>
                With(game, place, neighbor => neighbor with { People = Of(option, CivilizationKinds.NeighborOf([game.People, .. game.Neighbors.Take(place).Select(before => before.People)], offered, luck)) }))
            { Topic = "neighbor", Neighbor = place },
            new(SkillOf(place), SetupPart.Neighbor, [$"{RivalSkill.Easy}", $"{RivalSkill.Normal}", $"{RivalSkill.Hard}", $"{RivalSkill.VeryHard}"], SkillTopic, (game, option, _) =>
                With(game, place, neighbor => neighbor with { Skill = Enum.Parse<RivalSkill>(option) }))
            { Topic = SkillTopic, Neighbor = place, Usual = $"{RivalSkill.Normal}" },
            new(HomeOf(place), SetupPart.Neighbor, [UnknownHome, KnownHome, .. Enumerable.Range(1, GameChoices.MostNeighbors).Select(number => $"{number}")], "setup.home", (game, option, luck) =>
                With(game, place, neighbor => neighbor with { Place = NumberOf(option) ?? 0, Luck = NeighborSeats.LuckOf(luck, _cards[place], option == UnknownHome), IsSecret = option == UnknownHome }))
            { Topic = HomeTopic, Neighbor = place },
            new(TraitOf(place), SetupPart.BehindNeighbor, [Surprise, .. Enum.GetNames<Trait>().Where(trait => trait != $"{Trait.None}")], TraitTopic, (game, option, _) =>
                With(game, place, neighbor => neighbor with { Trait = option == Surprise ? Trait.None : Enum.Parse<Trait>(option) }))
            { Topic = TraitTopic, Neighbor = place },
        ];
    }

    public IReadOnlyList<SetupChoice> Choices { get; }

    /// <summary>The choice of the people of a neighbor, by its place in the list.</summary>
    public static string NeighborAt(int place) => place == 0 ? "neighbor" : $"neighbor{place + 1}";

    /// <summary>The choice of how well a neighbor plans.</summary>
    public static string SkillOf(int place) => $"{NeighborAt(place)}-{SkillTopic}";

    /// <summary>The choice of the character of a neighbor.</summary>
    public static string TraitOf(int place) => $"{NeighborAt(place)}-{TraitTopic}";

    /// <summary>The choice of the place where a neighbor lives.</summary>
    public static string HomeOf(int place) => $"{NeighborAt(place)}-{HomeTopic}";

    /// <summary>The number of the neighbors that the player wants. A small land can have room for fewer.</summary>
    public int NeighborCount => int.Parse(this[Neighbors], CultureInfo.InvariantCulture);

    /// <summary>One more neighbor, with the usual choices. It stops at the most that a game can have, and does not know the room of the land.</summary>
    public void Add() => this[Neighbors] = $"{Math.Min(NeighborCount + 1, GameChoices.MostNeighbors)}";

    /// <summary>A neighbor goes away. The ones after it move up and keep their choices.</summary>
    /// <param name="place">Its place in the list.</param>
    public void Remove(int place)
    {
        for (var at = place; at < NeighborCount - 1; at++)
        {
            foreach (var (here, next) in Of(at).Zip(Of(at + 1)))
            {
                this[here.Key] = this[next.Key];
            }
        }
        _cards.Add(_cards[place]);
        _cards.RemoveAt(place);
        (_move, _last) = (null, _last == place ? null : _last - (_last > place ? 1 : 0));
        Forget(NeighborCount - 1);
        this[Neighbors] = $"{NeighborCount - 1}";
    }

    /// <summary>The choices of one neighbor.</summary>
    public IEnumerable<SetupChoice> Of(int place) => Choices.Where(choice => choice.Neighbor == place);

    /// <summary>A neighbor on its card. The only one needs no number.</summary>
    public string TitleOf(int place, Texts texts) => NeighborCount == 1 ? texts["setup.neighbor"] : texts["setup.neighbor-number", place + 1];

    /// <summary>What a button does with a neighbor, such as "Remove neighbor 2". Without its number, a screen reader would say the same for each card.</summary>
    /// <param name="act">The key of the words.</param>
    public string SayOf(int place, string act, Texts texts) =>
        texts[act, NeighborCount == 1 ? texts["setup.neighbor-called-only"] : texts["setup.neighbor-called", place + 1]];

    /// <summary>What the button for one more neighbor says. A player with none reads what it means to be alone.</summary>
    public string HelpOfAdd(Texts texts) => texts[NeighborCount == 0 ? "setup.neighbors.alone" : "setup.neighbor.help"];

    /// <summary>Why nobody else can come, or nothing while there is room.</summary>
    /// <param name="room">How many neighbors fit on the land, or null while nobody knows it.</param>
    public string WhyFull(int? room, Texts texts) =>
        room < GameChoices.MostNeighbors && room <= NeighborCount ? room == 0 ? texts["setup.neighbors.no-room"] : texts["setup.neighbors.room", room.Value]
        : NeighborCount == GameChoices.MostNeighbors ? texts["setup.neighbors.most", GameChoices.MostNeighbors] : "";

    /// <summary>The option of a choice.</summary>
    public string this[string key]
    {
        get => _chosen[key];
        set => _chosen[key] = Choices.Single(choice => choice.Key == key).Options.Contains(value)
            ? value
            : throw new ArgumentException($"The choice {key} has no {value}.", nameof(value));
    }

    /// <summary>
    /// What the next game should remember, by the key of each choice. The usual option is no memory, so when another option
    /// becomes the usual one, a player who never chose gets it too. The number of a place goes away too, because each land has
    /// other places, and so do the one skill and character of older versions.
    /// </summary>
    public IEnumerable<(string Key, string Option)> Memory =>
        [.. Choices.Select(choice => (choice.Key, this[choice.Key] is var option && (option == choice.Usual || IsNumberOfHome(choice, option)) ? "" : option)), (SkillTopic, ""), (TraitTopic, "")];

    /// <summary>The option some places after the one of this moment. After the last one comes the first one.</summary>
    public void Turn(SetupChoice choice, int step)
    {
        var options = OptionsOf(choice);
        var at = options.ToList().IndexOf(Now(choice)) + step;
        var option = options[((at % options.Count) + options.Count) % options.Count];
        if (choice is { Topic: HomeTopic, Neighbor: { } neighbor })
        {
            Settle(neighbor, option);
        }
        else
        {
            this[choice.Key] = option;
        }
    }

    /// <summary>The choices for the rules.</summary>
    /// <param name="number">The number of a new land. It also decides what is left to the surprise there.</param>
    /// <param name="luck">Decides it on a real place, which has no number.</param>
    public GameChoices Choose(ulong number, ulong luck)
    {
        var isNew = this[Place] == NewLand;
        return Stay(Choices.Aggregate(GameChoices.Land(isNew ? number : 0), (game, choice) => choice.Fill(game, this[choice.Key], isNew ? number : luck)));
    }

    /// <summary>The name of the option of this moment.</summary>
    public string NameOf(SetupChoice choice, Texts texts) => NameOf(choice, Now(choice), texts);

    public static string NameOf(SetupChoice choice, string option, Texts texts) =>
        ((string[])[Own(choice, option), $"{choice.Words}.{option}"]).FirstOrDefault(texts.Has) is { } key ? texts[key] : option;

    /// <summary>One sentence about the option of this moment.</summary>
    public string HelpOf(SetupChoice choice, Texts texts) => HelpOf(choice, Now(choice), texts);

    public static string HelpOf(SetupChoice choice, string option, Texts texts) =>
        texts[((string[])[$"{Own(choice, option)}.help", $"{choice.Words}.{option}.help"]).FirstOrDefault(texts.Has) ?? $"setup.{choice.Topic}.help"];

    private static GameChoices With(GameChoices game, int place, Func<NeighborChoice, NeighborChoice> choose) => place >= game.Neighbors.Count
        ? game
        : game with { Neighbors = [.. game.Neighbors.Select((neighbor, at) => at == place ? choose(neighbor) : neighbor)] };

    private void Forget(int place)
    {
        foreach (var choice in Of(place))
        {
            this[choice.Key] = choice.Usual;
        }
    }

    private static string Own(SetupChoice choice, string option) => $"setup.{choice.Topic}.{option}";
}
