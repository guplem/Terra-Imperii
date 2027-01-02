using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Wishes;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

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

    /// <summary>A place, a building site or some plants: the player selects it, and the camera goes there.</summary>
    Look,

    /// <summary>A kind of work gets a high importance.</summary>
    Importance,

    /// <summary>The window of a new deal with a neighbor. The good that we lack is in it already.</summary>
    Ask,
}

/// <summary>The one button in the panel of a thing with a notice: what the player can do about it now.</summary>
/// <param name="Kind">What it does.</param>
/// <param name="Text">Two or three words.</param>
/// <param name="Why">The words of the notice.</param>
/// <param name="Build">The building, for <see cref="StepKind.Build"/>. For <see cref="StepKind.Importance"/> and <see cref="StepKind.Look"/>, the one that it is about.</param>
/// <param name="City">The neighbor.</param>
/// <param name="Piece">The piece of knowledge.</param>
/// <param name="Thing">What the player selects, for <see cref="StepKind.Look"/>.</param>
public sealed record NextStep(StepKind Kind, string Text, string Why, BuildingType? Build = null, int City = 0, Piece Piece = Piece.None, int Thing = 0)
{
    /// <summary>A good place for the building, or null. The player can choose another one.</summary>
    public Building? Place { get; init; }

    /// <summary>What we want from the neighbor, for <see cref="StepKind.Ask"/>.</summary>
    public Good Good { get; init; }

    /// <summary>The words over the button. When the click changes something at once, they say that first.</summary>
    public string Tip { get; init; } = Why;

    /// <summary>The choice that the button makes for the player, or null when it only opens or shows something.</summary>
    public ChooseImportance? Choice => Kind == StepKind.Importance && Build is { } work ? new(work, Importance.High) : null;
}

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
    /// <param name="waiting">The orders that wait, such as in a pause. What the player already chose is no step any more.</param>
    public static NextStep? Of(World world, Texts texts, IReadOnlyList<Notice> notices, int thing, string? last = null, IReadOnlyList<Order>? waiting = null)
    {
        var rows = notices.Where(notice => notice.Target == thing || (notice.Key == NoHome && HasNoHome(world, thing))).ToArray();
        var step = rows.FirstOrDefault(notice => notice.Id == last) is { } clicked ? StepOf(world, texts, clicked)
            : rows.Select(notice => StepOf(world, texts, notice)).FirstOrDefault(step => step is not null);
        return step is { Kind: StepKind.Importance, Build: { } work } && ImportanceWords.Of(world, waiting ?? [], work) == Importance.High ? null : step;
    }

    // The notice shows one of them, and each of the others needs the same.
    private static bool HasNoHome(World world, int thing) =>
        world.Has<Needs>(new(thing)) && !world.IsForeign(thing) && !world.Has<Resident>(new(thing));

    private static NextStep? StepOf(World world, Texts texts, Notice notice) => notice switch
    {
        { Key: WishList.Key, Way.Thing: var store and not 0 } => new(StepKind.Look, texts["step.store"], notice.Text, notice.Way.Type, Thing: store),

        // The button can stand in the panel of another place with a priority of its own, so it names the work.
        { Way: { Kind: StepKind.Importance, Type: { } work } way } => new(StepKind.Importance, texts["step.importance", texts[$"building.{work}"]], notice.Text, work, Thing: way.Thing)
        {
            Tip = $"{texts["step.importance.help"]}. {notice.Problem}",
        },
        { Way: { Kind: StepKind.Ask, Good: var good, Thing: var city } } => new(StepKind.Ask, texts["step.ask", NeighborNews.Name(world, texts, city), texts[$"good.{good}"]], notice.Text, City: city) { Good = good },
        { Way: { Kind: { } kind } way } => new(kind, texts[KeyOf(world, way)], notice.Text, way.Type, Thing: way.Thing),
        { Build: { } type } => new(StepKind.Build, texts[$"step.{type}"], notice.Text, type) { Place = notice.Place },
        { Key: "notice.DealRefused", City: { } } when Squares.Has(world, Ownership.FirstCity) => new(StepKind.Square, texts["step.square"], notice.Text),
        { City: { } city } when RelationWords.IsOnThePage(notice) => new(StepKind.Neighbor, texts[RelationWords.IsAboutDeals(notice) ? "step.deal" : "step.neighbor"], notice.Text, City: city),
        { Piece: not Piece.None } => new(StepKind.Knowledge, texts["step.knowledge"], notice.Text, Piece: notice.Piece),
        { Key: "notice.PayBegins" or "notice.FirstSale" or "notice.LessPay" or "notice.NoPay" or "notice.ChestFalls" or "notice.ChestFull" } => new(StepKind.Coins, texts["step.coins"], notice.Text),
        _ => null,
    };

    private static string KeyOf(World world, WayOut way) => way.Kind switch
    {
        StepKind.Build => $"step.{way.Type}",
        StepKind.Square => "step.square",
        _ => world.Has<Site>(new(way.Thing)) ? "step.site" : world.Has<Wild>(new(way.Thing)) ? "step.plants" : "step.people",
    };
}
