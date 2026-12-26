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
public sealed class GameSetup
{
    /// <summary>The land that nobody knows yet, in the choice "place".</summary>
    public const string NewLand = "new";
    public const string Place = "place";

    /// <summary>How large a new land is. A real place has its own size.</summary>
    public const string Size = "size";
    public const string People = "people";

    /// <summary>How many cities the computer leads.</summary>
    public const string Neighbors = "neighbors";
    public const string NeighborSkill = "skill";
    public const string NeighborTrait = "trait";
    public const string Amount = "materials";
    public const string Map = "map";
    public const string Sight = "sight";

    private const string Surprise = "surprise";

    /// <summary>One neighbor gives the calm start that we know best.</summary>
    private const int UsualNeighbors = 1;
    private const string Known = "known";
    private const string Explore = "explore";
    private const string All = "all";
    private const string Fog = "fog";

    private readonly Dictionary<string, string> _chosen;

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
            new(People, SetupPart.City, [.. names, .. surprise], "civilization", (game, option, luck) =>
                game with { People = Of(option, offered[(int)(luck % (ulong)offered.Count)]) }),
            new(Neighbors, SetupPart.City, [.. Enumerable.Range(0, GameChoices.MostNeighbors + 1).Select(count => $"{count}")], "number", (game, option, _) =>
                game with { Neighbors = [.. Enumerable.Repeat(game.People, int.Parse(option, CultureInfo.InvariantCulture))] }) { Usual = $"{UsualNeighbors}" },
            new(NeighborSkill, SetupPart.City, [$"{RivalSkill.Easy}", $"{RivalSkill.Normal}", $"{RivalSkill.Hard}", $"{RivalSkill.VeryHard}"], "skill", (game, option, _) =>
                game with { NeighborSkill = Enum.Parse<RivalSkill>(option) })
            {
                Usual = $"{RivalSkill.Normal}",
            },
            .. Enumerable.Range(0, GameChoices.MostNeighbors).Select(place => new SetupChoice(
                NeighborAt(place), SetupPart.Neighbor, [.. surprise, .. names], "civilization", (game, option, luck) =>
                {
                    Civilization[] before = [game.People, .. game.Neighbors.Take(place)];
                    return place >= game.Neighbors.Count ? game
                        : game with { Neighbors = [.. game.Neighbors.Take(place), Of(option, CivilizationKinds.NeighborOf(before, offered, luck)), .. game.Neighbors.Skip(place + 1)] };
                }) { Topic = "neighbor" }),
            new(Amount, SetupPart.More, [.. Enum.GetNames<Materials>().Select(name => name.ToLowerInvariant())], "setup.materials", (game, option, _) =>
                game with { Materials = Enum.Parse<Materials>(option, true) }),
            new(NeighborTrait, SetupPart.More, [Surprise, .. Enum.GetValues<Trait>().Where(trait => trait != Trait.None).Select(trait => $"{trait}")], "trait", (game, option, _) =>
                game with { NeighborTrait = option == Surprise ? Trait.None : Enum.Parse<Trait>(option) }),
            new(Map, SetupPart.More, [Known, Explore], "setup.map", (game, option, _) => game with { Vision = game.Vision with { IsMapKnown = option == Known } }),
            new(Sight, SetupPart.More, [Fog, All], "setup.sight", (game, option, _) => game with { Vision = game.Vision with { HasFog = option == Fog } }),
        ];
        // Older versions had no number, only a neighbor or none.
        string Last(string key) => last(key) is { Length: 0 } && key == Neighbors && last(NeighborAt(0)) == "none" ? "0" : last(key);
        _chosen = Choices.ToDictionary(choice => choice.Key, choice => Last(choice.Key) is var option && choice.Options.Contains(option) ? option : choice.Usual);
    }

    public IReadOnlyList<SetupChoice> Choices { get; }

    /// <summary>The choice of the people of a neighbor, by its place in the list.</summary>
    public static string NeighborAt(int place) => place == 0 ? "neighbor" : $"neighbor{place + 1}";

    /// <summary>The number of the neighbors that the player wants. A small land can have room for fewer.</summary>
    public int NeighborCount => int.Parse(this[Neighbors], CultureInfo.InvariantCulture);

    /// <summary>The player can choose the people of each neighbor. With only one civilization, five rows would all say the same.</summary>
    public bool HasNeighborRows => Choices.Any(choice => choice is { Part: SetupPart.Neighbor, Options.Count: > 1 });

    /// <summary>The option of a choice.</summary>
    public string this[string key]
    {
        get => _chosen[key];
        set => _chosen[key] = Choices.Single(choice => choice.Key == key).Options.Contains(value)
            ? value
            : throw new ArgumentException($"The choice {key} has no {value}.", nameof(value));
    }

    /// <summary>
    /// What the next game should remember of a choice. The usual option is no memory, so when another option becomes the
    /// usual one, a player who never chose gets it too.
    /// </summary>
    public string MemoryOf(SetupChoice choice) => this[choice.Key] is var option && option == choice.Usual ? "" : option;

    /// <summary>The option some places after the one of this moment. After the last one comes the first one.</summary>
    public void Turn(SetupChoice choice, int step)
    {
        var at = choice.Options.ToList().IndexOf(this[choice.Key]) + step;
        this[choice.Key] = choice.Options[((at % choice.Options.Count) + choice.Options.Count) % choice.Options.Count];
    }

    /// <summary>The choices for the rules.</summary>
    /// <param name="number">The number of a new land. It also decides what is left to the surprise there.</param>
    /// <param name="luck">Decides it on a real place, which has no number.</param>
    public GameChoices Choose(ulong number, ulong luck)
    {
        var isNew = this[Place] == NewLand;
        return Choices.Aggregate(GameChoices.Land(isNew ? number : 0), (game, choice) => choice.Fill(game, this[choice.Key], isNew ? number : luck));
    }

    /// <summary>The name of the option of this moment.</summary>
    public string NameOf(SetupChoice choice, Texts texts) => NameOf(choice, this[choice.Key], texts);

    public static string NameOf(SetupChoice choice, string option, Texts texts) =>
        ((string[])[Own(choice, option), $"{choice.Words}.{option}"]).FirstOrDefault(texts.Has) is { } key ? texts[key] : option;

    /// <summary>One sentence about the option of this moment.</summary>
    public string HelpOf(SetupChoice choice, Texts texts) => HelpOf(choice, this[choice.Key], texts);

    public static string HelpOf(SetupChoice choice, string option, Texts texts) =>
        texts[((string[])[$"{Own(choice, option)}.help", $"{choice.Words}.{option}.help"]).FirstOrDefault(texts.Has) ?? $"setup.{choice.Topic}.help"];

    private static string Own(SetupChoice choice, string option) => $"setup.{choice.Topic}.{option}";
}
