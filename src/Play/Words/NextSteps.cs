using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;

namespace Terra.Play.Words;

/// <summary>What the button does.</summary>
public enum StepKind
{
    /// <summary>The player holds the building and looks for its place.</summary>
    Build,

    /// <summary>The page of the neighbor.</summary>
    Neighbor,

    /// <summary>The panel of the square, which has the answers to our orders.</summary>
    Square,

    /// <summary>The page of the knowledge, at one piece.</summary>
    Knowledge,

    /// <summary>The page of the coins.</summary>
    Coins,
}

/// <summary>The one button in the panel of a thing with a notice: what the player can do about it now.</summary>
/// <param name="Kind">What it does.</param>
/// <param name="Text">Two or three words.</param>
/// <param name="Why">The words of the notice.</param>
/// <param name="Build">The building, for <see cref="StepKind.Build"/>.</param>
/// <param name="City">The neighbor.</param>
/// <param name="Piece">The piece of knowledge.</param>
public sealed record NextStep(StepKind Kind, string Text, string Why, BuildingType? Build = null, int City = 0, Piece Piece = Piece.None);

/// <summary>Finds the next step of a thing. A click on a notice only selects, so the way out is in the panel.</summary>
public static class NextSteps
{
    private const string NoHome = "notice.NoHome";

    /// <summary>The next step, or null when nothing on the list says one.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="notices">The list.</param>
    /// <param name="thing">The selected person or building.</param>
    /// <param name="last">
    /// The row that the player clicked last, or null. When it is about this thing, only its own step counts: the way out of
    /// another problem would be a false answer.
    /// </param>
    public static NextStep? Of(World world, Texts texts, IReadOnlyList<Notice> notices, int thing, string? last = null)
    {
        var rows = notices.Where(notice => notice.Target == thing || (notice.Key == NoHome && HasNoHome(world, thing))).ToArray();
        return rows.FirstOrDefault(notice => notice.Id == last) is { } clicked ? StepOf(world, texts, clicked)
            : rows.Select(notice => StepOf(world, texts, notice)).FirstOrDefault(step => step is not null);
    }

    // The notice shows one of them, and each of the others needs the same.
    private static bool HasNoHome(World world, int thing) =>
        world.Has<Needs>(new(thing)) && !world.IsForeign(thing) && !world.Has<Resident>(new(thing));

    private static NextStep? StepOf(World world, Texts texts, Notice notice) => notice switch
    {
        { Build: { } type } => new(StepKind.Build, texts[$"step.{type}"], notice.Text, type),
        { Key: "notice.DealRefused", City: { } } when Squares.Has(world, Ownership.FirstCity) => new(StepKind.Square, texts["step.square"], notice.Text),
        { City: { } city } when RelationWords.IsOnThePage(notice) => new(StepKind.Neighbor, texts[RelationWords.IsAboutDeals(notice) ? "step.deal" : "step.neighbor"], notice.Text, City: city),
        { Piece: not Piece.None } => new(StepKind.Knowledge, texts["step.knowledge"], notice.Text, Piece: notice.Piece),
        { Key: "notice.PayBegins" or "notice.FirstSale" or "notice.LessPay" or "notice.ChestFalls" or "notice.ChestFull" } => new(StepKind.Coins, texts["step.coins"], notice.Text),
        _ => null,
    };
}
