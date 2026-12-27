using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Deposits;
using Terra.Sim.Sight;

namespace Terra.Sim.Terrain;

/// <summary>
/// All that somebody chose before a game began. The same choices always give the same world. The land keeps them, so a
/// rule and a save can read them later.
/// </summary>
public sealed record GameChoices
{
    /// <summary>With more, the calm of the player ends.</summary>
    public const int MostNeighbors = 5;

    /// <summary>The name of a real place, such as "latium", or nothing for a new land.</summary>
    public string Place { get; init; } = "";

    /// <summary>Decides all of a new land. On a real place it is only the luck of its people, and 0 is the own luck of the place.</summary>
    public ulong Number { get; init; }

    /// <summary>How large a new land is. A real place has its own size, so there it says nothing.</summary>
    public LandScale Scale { get; init; }

    public Civilization People { get; init; } = Civilization.Rome;

    /// <summary>
    /// The people of each city that the computer leads. A land with less room has fewer cities: the first ones of the list.
    /// </summary>
    public PeopleList Neighbors { get; init; } = [];

    /// <summary>How much of each material the zones have.</summary>
    public Materials Materials { get; init; }

    /// <summary>How well the other cities plan.</summary>
    public RivalSkill NeighborSkill { get; init; } = RivalSkill.Normal;

    /// <summary>The clearest trait of the other cities, or none to leave it to the seed.</summary>
    public Trait NeighborTrait { get; init; }

    /// <summary>
    /// What the cities see. Until the picture (#162) follows the fog, a game without a choice has none.
    /// </summary>
    public Vision Vision { get; init; } = Vision.Absolute;

    /// <summary>A new land, with one Roman city.</summary>
    public static GameChoices Land(ulong number) => new() { Number = number };

    /// <summary>A real place, with one Roman city.</summary>
    public static GameChoices At(string place) => new() { Place = place };

    /// <summary>The choices of a game, or null for a game from before the choices.</summary>
    public static GameChoices? Of(World world) => world.All<GameChoices>() is [var (_, choices), ..] ? choices : null;
}
