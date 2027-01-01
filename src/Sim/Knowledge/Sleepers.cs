using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;

namespace Terra.Sim.Knowledge;

/// <summary>
/// The pieces that belong to a closed stage of the city. The city cannot learn one alone, and no page names it. An ally can still
/// teach it: then it sleeps, gives nothing, and wakes on the day of its stage.
/// </summary>
public static class Sleepers
{
    /// <summary>
    /// Each building that the piece opens belongs to a closed stage, or the piece needs another one like that first. A piece that
    /// only makes the work better has no stage.
    /// </summary>
    public static bool IsHidden(World world, int city, Piece piece)
    {
        var last = StageRules.Last(world, city);
        return HasNoUse(world, city, piece) || (last < Culture.PeopleOf(world, city).Stages.Count - 1 && StageOf(world, city, piece) > last);
    }

    // All that it opens needs a material that this land does not have, such as ore on a land from an old save.
    private static bool HasNoUse(World world, int city, Piece piece) => Books.Opens(Culture.Of(world, city), PieceKinds.Of(piece)) is { Count: > 0 } opens
        && opens.All(design => BuildingKinds.Of(design.Type, design.People ?? Culture.Of(world, city)).LandNeeds is not Good.None and var needed && !Digging.Exists(world, needed));

    /// <summary>The number of the stage that brings the piece. It is 0 for a piece that is there from the start.</summary>
    public static int StageOf(World world, int city, Piece piece)
    {
        var people = Culture.Of(world, city);
        var kind = PieceKinds.Of(piece);
        var stage = Gains.IsFor(kind, people) ? 0 : Books.Opens(people, kind).Select(design => StageRules.Of(world, design, city)).DefaultIfEmpty().Min();
        return Books.Row(people, piece).Needs.Select(need => StageOf(world, city, need)).Append(stage).Max();
    }

    /// <summary>What the city learned from others before its stage.</summary>
    internal static IReadOnlyList<Piece> Of(World world, int city) => KnowledgeRules.Of(world, city) is not { } known ? []
        : [.. known.Pieces.Items.Where(item => IsHidden(world, city, item.Piece)).Select(item => item.Piece)];

    /// <summary>A stage opened. What slept wakes up, and what the people practiced long enough comes now. One piece of news tells all of it.</summary>
    internal static void Wake(World world, int city, IReadOnlyList<Piece> slept)
    {
        Discovery.Settle(world, city, also: [.. slept]);
    }
}
