namespace Terra.Play.Words;

/// <summary>A name that opens a web page, or a file of the game.</summary>
/// <param name="Name">A name of a person, a product or a license. It is the same in each language.</param>
/// <param name="Address">The web page, or the path of the file.</param>
public sealed record CreditLink(string Name, string Address)
{
    /// <summary>What the mouse shows: the web page, or only the name of a file, because its path has the name of the player.</summary>
    public string Tip => Address.StartsWith("https://", StringComparison.Ordinal) ? Address : Path.GetFileName(Address);
}

/// <summary>One source of the game: what it is for, and whose it is.</summary>
/// <param name="Id">The words `credits.for.{Id}` say what it is for.</param>
/// <param name="Names">The source, in one part or more.</param>
/// <param name="License">The license, when the source is a part of the game.</param>
/// <param name="By">The makers, when the name does not say it.</param>
public sealed record Credit(string Id, IReadOnlyList<CreditLink> Names, CreditLink? License = null, string? By = null);

/// <summary>Some sources under one title, `credits.{Id}`.</summary>
public sealed record CreditGroup(string Id, IReadOnlyList<Credit> Credits, bool HasNote = false);

/// <summary>The page of credits. docs/credits.md says the same, with the full citations.</summary>
public static class Credits
{
    /// <summary>The file beside the installed game with all license notices. `scripts/lib/licenses.ts` writes it.</summary>
    public const string LicensesFile = "LICENSES.txt";

    /// <summary>The path of that file. On macOS the program is deep in an app, and the file is beside the app.</summary>
    public static string LicensesPath(string program)
    {
        var folder = program[..program.LastIndexOf('/')];
        const string Inside = ".app/Contents/MacOS";
        if (folder.EndsWith(Inside, StringComparison.Ordinal))
        {
            folder = folder[..folder.LastIndexOf('/', folder.Length - Inside.Length)];
        }
        return $"{folder}/{LicensesFile}";
    }

    /// <summary>The person who has the idea, directs the game and designs it.</summary>
    public static readonly Credit Author = new("author", [new("Guillem Poy", "https://triunitystudios.com/")]);

    /// <summary>The studio that makes the game. Its logo opens its web page, also from the start menu.</summary>
    public static readonly Credit Studio = new("studio", [new("Triunity Studios", "https://triunitystudios.com/")]);

    public static readonly IReadOnlyList<CreditGroup> Groups =
    [
        new(
            "maps",
            [
                new(
                    "heights",
                    [new("ETOPO 2022", "https://doi.org/10.25921/fd45-gt74")],
                    By: "NOAA National Centers for Environmental Information"),
                new(
                    "plants",
                    [new("RESOLVE Ecoregions 2017", "https://ecoregions.appspot.com/")],
                    new("CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/"),
                    "Dinerstein et al."),
                new("coasts", [new("Natural Earth", "https://www.naturalearthdata.com/")]),
            ],
            HasNote: true),
        new(
            "people",
            [
                new(
                    "movements",
                    [
                        new("Universal Animation Library 1", "https://quaternius.itch.io/universal-animation-library"),
                        new("2", "https://quaternius.itch.io/universal-animation-library-2"),
                    ],
                    new("CC0", "https://creativecommons.org/publicdomain/zero/1.0/"),
                    "Quaternius"),
            ]),
        new(
            "letters",
            [
                new(
                    "titles",
                    [new("Cormorant Garamond", "https://github.com/CatharsisFonts/Cormorant")],
                    new("SIL OFL", "https://openfontlicense.org/"),
                    "The Cormorant Project Authors"),
                new(
                    "texts",
                    [new("Alegreya Sans", "https://github.com/huertatipografica/Alegreya-Sans")],
                    new("SIL OFL", "https://openfontlicense.org/"),
                    "The Alegreya Sans Project Authors"),
            ]),
        new(
            "tools",
            [
                new("engine", [new("Godot Engine", "https://godotengine.org/")], new("MIT", "https://godotengine.org/license/")),
                new("rules", [new(".NET", "https://dotnet.microsoft.com/")], new("MIT, .NET Library License", "https://github.com/dotnet/core/blob/main/license-information.md")),
                new("models", [new("Blender", "https://www.blender.org/")]),
                new("sounds", [new("NumPy", "https://numpy.org/")]),
            ]),
    ];

    public static IEnumerable<Credit> All => Groups.SelectMany(group => group.Credits).Prepend(Studio).Prepend(Author);
}
