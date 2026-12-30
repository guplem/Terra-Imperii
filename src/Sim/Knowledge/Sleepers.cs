using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Notices;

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
        return last < Culture.PeopleOf(world, city).Stages.Count - 1 && StageOf(world, city, piece) > last;
    }

    /// <summary>The number of the stage that brings the piece. It is 0 for a piece that is there from the start.</summary>
    public static int StageOf(World world, int city, Piece piece)
    {
        var people = Culture.Of(world, city);
        var kind = PieceKinds.Of(piece);
        var stage = Gains.IsFor(Gains.Of(piece, people), people) ? 0 : Books.Opens(people, kind).Select(design => StageRules.Of(world, design, city)).DefaultIfEmpty().Min();
        return Books.Row(people, piece).Needs.Select(need => StageOf(world, city, need)).Append(stage).Max();
    }

    /// <summary>What the city learned from others before its stage.</summary>
    internal static IReadOnlyList<Piece> Of(World world, int city) => KnowledgeRules.Of(world, city) is not { } known ? []
        : [.. known.Pieces.Items.Where(item => item.IsKnown && IsHidden(world, city, item.Piece)).Select(item => item.Piece)];

    /// <summary>A stage opened. The city knows now what slept, and the young ones know it best.</summary>
    internal static void Wake(World world, int city, IReadOnlyList<Piece> slept)
    {
        foreach (var piece in slept.Where(piece => !IsHidden(world, city, piece)))
        {
            var holders = new Holders(Discovery.Youngest(world, city).Order());
            // The sentence names who heard it, so a click must find that person.
            var finder = KnowledgeRules.Of(world, city)?.Find(piece)?.Finder?.Person ?? 0;
            var who = world.Has<Citizen>(new(finder)) ? finder : holders.People is [var first, ..] ? first : 0;
            KnowledgeRules.Change(world, city, known => known.With(known.Find(piece)! with { At = world.Now, Holders = holders, LostAt = -1 }));
            News.Report(world, NoticeKind.Learned, Severity.Info, Ownership.Middle(world, city), who, city: city, piece: piece);
        }
    }
}
