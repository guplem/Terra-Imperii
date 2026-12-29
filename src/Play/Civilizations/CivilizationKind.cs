using Terra.Play.Maps.Drawing;
using Terra.Play.Pets;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Play.Civilizations;

/// <summary>The band on a large panel. The code of the panels draws each one.</summary>
public enum Frame : byte
{
    Meander,
}

/// <summary>The clothes, the hair and the skin. The code of the people chooses them for each person.</summary>
public enum Clothes : byte
{
    Roman,
    Egyptian,
    Greek,
    Punic,
}

/// <summary>The colors of the panels, as hex codes. Green, amber and red are the same for all.</summary>
public sealed record Palette
{
    /// <summary>The plate of a panel.</summary>
    public required string Ground { get; init; }

    /// <summary>The darker part of a plate.</summary>
    public required string GroundShade { get; init; }

    /// <summary>The lines around a plate.</summary>
    public required string Border { get; init; }

    /// <summary>The light on a border.</summary>
    public required string BorderLight { get; init; }

    /// <summary>The outer line of a border.</summary>
    public required string BorderDark { get; init; }

    /// <summary>The band of a large panel, and the main button.</summary>
    public required string Band { get; init; }

    /// <summary>The main button below the mouse.</summary>
    public required string BandLight { get; init; }

    /// <summary>The titles.</summary>
    public required string BandDark { get; init; }

    /// <summary>The letters.</summary>
    public required string Ink { get; init; }

    /// <summary>Less important letters.</summary>
    public required string SoftInk { get; init; }

    /// <summary>A button.</summary>
    public required string Button { get; init; }

    /// <summary>A button below the mouse.</summary>
    public required string ButtonLight { get; init; }

    /// <summary>A button that is on.</summary>
    public required string ButtonActive { get; init; }

    /// <summary>A button that is down.</summary>
    public required string ButtonDown { get; init; }

    /// <summary>A place to write in.</summary>
    public required string Field { get; init; }

    /// <summary>The empty part of a bar.</summary>
    public required string Hollow { get; init; }

    /// <summary>The empty part of the bar of the day.</summary>
    public required string HollowDark { get; init; }

    /// <summary>The ground behind a picture.</summary>
    public required string Niche { get; init; }
}

/// <summary>
/// All that makes a civilization look, sound and speak in its own way. It is data: a new civilization is one more of
/// these, a value in <see cref="Sim.Civilizations.Civilization"/>, a list of buildings in <see cref="PeopleKinds"/>, and its art and texts. An empty part is a gap, and
/// <see cref="CivilizationKinds.Gaps"/> names it. <c>docs/civilizations/README.md</c> has the checklist.
/// </summary>
/// <param name="Models">The model file of each building that <see cref="PeopleKind"/> lists for them.</param>
/// <param name="Names">The names of the people.</param>
/// <param name="Music">The name of its pieces in the music library.</param>
public sealed record CivilizationKind(IReadOnlyDictionary<BuildingType, string> Models, NameBook Names, string? Music)
{
    /// <summary>Models of others that fit its land better than the ones of Rome today. Each one stays a gap until it has its own.</summary>
    public IReadOnlyDictionary<BuildingType, string> Borrowed { get; init; } = new Dictionary<BuildingType, string>();

    /// <summary>The buildings whose own model has a floor of boards. A step sounds like wood there.</summary>
    public IReadOnlyList<BuildingType> Boards { get; init; } = [];

    /// <summary>The model file of a grave.</summary>
    public string? Grave { get; init; }

    public CityBook? Cities { get; init; }

    public Clothes? Clothes { get; init; }

    public Palette? Palette { get; init; }

    public Frame? Frame { get; init; }

    /// <summary>How its people draw a map.</summary>
    public MapStyle? Map { get; init; }

    /// <summary>
    /// The horn that tells good news and danger. Its sounds are the files with this name and the end `-good-news` or
    /// `-warning`.
    /// </summary>
    public string? Horn { get; init; }

    /// <summary>The animals that live with its families.</summary>
    public PetBook Pets { get; init; } = PetBook.None;

    /// <summary>The goods that make it special, by their names in <see cref="Sim.Goods.Good"/>. The rules can lack them.</summary>
    public IReadOnlyList<string> SpecialGoods { get; init; } = [];

    /// <summary>What it knows and others do not, by the names in <see cref="Sim.Knowledge.Piece"/>. The rules can lack them.</summary>
    public IReadOnlyList<string> SpecialKnowledge { get; init; } = [];
}
