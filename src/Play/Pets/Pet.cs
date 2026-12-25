using Terra.Sim.Core;

namespace Terra.Play.Pets;

/// <summary>A kind of pet. Each one has a row in <see cref="PetKinds"/> and a model with the same name.</summary>
public enum PetKind : byte
{
    WatchDog,
    HouseDog,
    SlenderDog,
    Cat,
}

/// <summary>The pets of a people, as data.</summary>
/// <param name="InHundred">How many of a hundred homes have one.</param>
/// <param name="Kinds">Which ones, and how often each one comes. The first one lives with the first family of a city.</param>
public sealed record PetBook(int InHundred, IReadOnlyList<(PetKind Kind, int Share)> Kinds)
{
    public static PetBook None { get; } = new(0, []);

    /// <summary>The names in the language of the people.</summary>
    public IReadOnlyDictionary<PetKind, IReadOnlyList<string>> Names { get; init; } = new Dictionary<PetKind, IReadOnlyList<string>>();
}

/// <summary>One pet. It is only a picture: no rule knows it, and no save has it.</summary>
/// <param name="Id">Below zero, so it is never the number of a thing of the rules.</param>
/// <param name="Home">The building where it lives, or 0 when its family has none.</param>
/// <param name="Owners">The people of its family, the oldest number first.</param>
/// <param name="Look">A number for its coat and its size.</param>
public sealed record Pet(int Id, PetKind Kind, string Name, int City, int Home, IReadOnlyList<Entity> Owners, int Look);
