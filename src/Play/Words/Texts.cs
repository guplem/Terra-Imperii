using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Play.Words;

/// <summary>
/// All the words of the screen in one language. Each language is one file beside this one, and a folder with one more file
/// for each people. So a new people changes no file of the others. The name of an action, such as
/// <c>[Build]</c>, becomes the key that the player chose for it. <c>[ToHut]</c> becomes all keys to the hut in the menu.
/// </summary>
public sealed partial class Texts
{
    public static readonly IReadOnlyList<string> Languages = ["es", "en"];

    private readonly Dictionary<string, string> _of;
    private readonly string _end;
    private readonly PlayerKeys _keyboard;

    private Texts(string language, Dictionary<string, string> of, Civilization civilization, PlayerKeys keyboard) =>
        (Language, _of, _end, _keyboard, People) = (language, of, $"@{civilization}", keyboard, civilization);

    /// <summary>The people whose words these are.</summary>
    public Civilization People { get; }

    public string Language { get; }

    public IEnumerable<string> Keys => _of.Keys;

    /// <summary>The keys that the player chose.</summary>
    public KeyChoice Chosen
    {
        get => _keyboard.Chosen;
        set => _keyboard.Chosen = value;
    }

    /// <summary>What the keyboard of the player prints at the place of a key.</summary>
    public Func<string, string> Printed
    {
        get => _keyboard.Printed;
        set => _keyboard.Printed = value;
    }

    public string this[string key] => Find(key) is { } text ? WithKeys(text, name => name) : key;

    /// <summary>The words with values in the places {0}, {1} and so on. With the value 1, a key with the end `.one` wins.</summary>
    public string this[string key, params object[] values]
    {
        get
        {
            var one = $"{key}.one";
            var text = (values is [1, ..] ? Find(one) : null) ?? Find(key) ?? key;

            // A keyboard can print { on a key, and it is no place for a value.
            text = WithKeys(text, name => name.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal));
            return string.Format(CultureInfo.InvariantCulture, text, values);
        }
    }

    /// <summary>The key of an action, as the player reads it.</summary>
    public string KeyOf(KeyAction action) => NameOf(Chosen[action]);

    /// <summary>The way from the city to this building in the menu, such as "B, Town, Food, then Q".</summary>
    public string PathTo(World world, BuildingType type) => PathTo(type, Culture.PeopleOf(world).Stages[StageRules.Of(world, type)], name => name);

    // A text with a way inside knows no land. It never names a building whose stage depends on the land.
    private string PathTo(BuildingType type, Func<string, string> safe)
    {
        var stages = PeopleKinds.Of(People).Stages;
        return PathTo(type, stages.FirstOrDefault(stage => stage.Buildings.Contains(type)) ?? stages[0], safe);
    }

    // The menu opens at the first type, so the way does not name it. The stage is always the one that the player left, and it
    // comes first, because a type with nothing in that stage does not open.
    private string PathTo(BuildingType type, CityStage stage, Func<string, string> safe)
    {
        var tab = BuildMenu.CellOf(type)!.Type;
        return WithKeys(Find(tab == default ? "menu.path.first" : "menu.path")!, safe)
            .Replace("{0}", safe(KeyOf(KeyActions.Of(type)!)), StringComparison.Ordinal)
            .Replace("{1}", this[$"stage.{stage.Name}"], StringComparison.Ordinal)
            .Replace("{2}", this[$"menu.{tab}"], StringComparison.Ordinal);
    }

    /// <summary>The name of a key, as the player reads it.</summary>
    public string NameOf(string key) => KeyNames.Shown(this, key, Printed);

    /// <summary>
    /// The same words in a city of this civilization. A key can have another text there: `building.Hut@Egypt` wins over
    /// `building.Hut` in an Egyptian city. Both always show the same keys.
    /// </summary>
    public Texts In(Civilization civilization) => new(Language, _of, civilization, _keyboard);

    /// <summary>Names as a list, such as "Veii, Gabii and Caere".</summary>
    public string List(IReadOnlyList<string> names) => names.Count < 2 ? string.Concat(names)
        : $"{string.Join(", ", names.Take(names.Count - 1))}{this["and"]}{names[^1]}";

    public bool Has(string key) => _of.ContainsKey(key);

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex Name();

    private string WithKeys(string text, Func<string, string> safe) => !text.Contains('[', StringComparison.Ordinal) ? text
        : Name().Replace(text, match => match.Groups[1].Value is var name && KeyActions.Named(name) is { } action ? safe(KeyOf(action))
            : name.StartsWith("To", StringComparison.Ordinal) && Enum.TryParse<BuildingType>(name[2..], out var type) ? PathTo(type, safe) : match.Value);

    /// <summary>The language of a computer, such as "es_ES". Every language that we do not have becomes English.</summary>
    public static string Choose(string locale)
    {
        var start = locale.Split('_', '-', '.')[0];
        return Languages.FirstOrDefault(language => string.Equals(language, start, StringComparison.OrdinalIgnoreCase)) ?? "en";
    }

    public static Texts Load(string language)
    {
        var words = Read($"{language}.json") ?? throw new ArgumentException($"There are no texts in {language}.", nameof(language));
        foreach (var name in PeopleFiles(language))
        {
            foreach (var (key, text) in Read(name)!)
            {
                if (!words.TryAdd(key, text))
                {
                    throw new InvalidDataException($"{name} has the key {key}, which another file has too. A word only for a city of this people needs its name at the end, such as {key}@Egypt.");
                }
            }
        }
        return new(language, words, Civilization.Rome, new());
    }

    /// <summary>The files with the words of one people, such as "en/egypt.json".</summary>
    public static IEnumerable<string> PeopleFiles(string language) =>
        typeof(Texts).Assembly.GetManifestResourceNames().Where(name => name.StartsWith($"{language}/", StringComparison.Ordinal)).Order();

    /// <summary>The words of one file, or null when there is no such file.</summary>
    public static Dictionary<string, string>? Read(string name)
    {
        using var file = typeof(Texts).Assembly.GetManifestResourceStream(name);
        return file is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(file);
    }

    private string? Find(string key) => _of.GetValueOrDefault(key + _end) ?? _of.GetValueOrDefault(key);

    // One for all civilizations of a language, so a new key shows at once in each text.
    private sealed class PlayerKeys
    {
        public KeyChoice Chosen { get; set; } = KeyChoice.Default;

        public Func<string, string> Printed { get; set; } = key => key;
    }
}
