using Terra.Play.Cities;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Diplomacy;

/// <summary>One thing that a city gives in a deal, as a card of the window. The board shows the same things as tiles.</summary>
/// <param name="Part">The part.</param>
/// <param name="Name">One or two words, such as "Wood" or "Lesson".</param>
/// <param name="Line">Which one it is, such as "Lime mortar". Goods have none.</param>
/// <param name="Text">What it means, for the tip.</param>
/// <param name="Id">The name of the button for the robot.</param>
public sealed record DealCard(DealPart Part, string Name, string Line, string Text, string Id)
{
    public bool IsGoods => Part.Kind == DealKind.Goods;

    /// <summary>All loads together. Only goods have a number.</summary>
    public int Amount => Part.Whole.Amount;
}

/// <summary>The things of a deal in words. <see cref="DealBoard"/> chooses them, <see cref="DealGuess"/> says the answer, and <see cref="DealRows"/> says how it goes on.</summary>
public static class DealWords
{
    /// <summary>The thing as a card.</summary>
    public static DealCard Card(World world, Texts texts, DealPart part, int giver) => new(part, Title(texts, part), Line(world, texts, part, giver), Help(world, texts, part, giver), IdOf(part));

    public static IReadOnlyList<DealCard> Cards(World world, Texts texts, DealParts parts, int giver) => [.. parts.Items.Select(part => Card(world, texts, part, giver))];

    /// <summary>All parts of one side in one sentence, such as "6 logs and peace".</summary>
    public static string List(World world, Texts texts, DealParts parts, int giver) =>
        parts.Items.Count == 0 ? texts["deal.part.nothing"] : texts.List([.. parts.Items.Select(part => Name(world, texts, part, giver))]);

    /// <summary>What we give and what we get, in one line: "4 logs for 2 stones".</summary>
    public static string Both(World world, Texts texts, DealParts gives, DealParts gets, int city, int us) =>
        texts["deal.for", List(world, texts, gives, us), List(world, texts, gets, city)];

    /// <summary>What happens to a city that breaks its word.</summary>
    public static string Cost(World world, Texts texts, bool hasPeace) => string.Join(' ', ((string[])
    [
        "deal.cost",
        .. hasPeace ? ["deal.cost.peace"] : Array.Empty<string>(),
        .. world.All<City>().Count(item => item.Entity.Id != Ownership.FirstCity) > 1 ? ["deal.cost.others"] : Array.Empty<string>(),
    ]).Select(key => texts[key]));

    /// <summary>What it would cost to break the new deal, or null when we promise nothing in it.</summary>
    public static string? Cost(World world, Texts texts, DealDraft draft) =>
        draft.IsPresent || !(draft.Has(DealKind.Peace) || draft.Gives.Items.Count > 0) ? null : Cost(world, texts, draft.Has(DealKind.Peace));

    /// <summary>A lesson costs no knowledge, and the player must read it before the deal. It is nothing when we teach nothing.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="ours">What we give.</param>
    public static string Keeps(Texts texts, DealParts ours) => ours.Find(DealKind.Knowledge) is null ? "" : texts["deal.keeps"];

    /// <summary>Why they said no, in some words: "they want more for their stone".</summary>
    public static string Why(Texts texts, Objection why, DealParts gets, DealPart? about = null) => why switch
    {
        // With one thing on their side, the words can name it.
        Objection.TooLittle when gets.Items is [var only] => texts["deal.why.TooLittle.for", Theirs(texts, only)],
        Objection.TooLittle => texts[gets.Items.Count == 0 ? "deal.why.TooLittle.nothing" : "deal.why.TooLittle"],
        Objection.WeCannot when about is { Kind: DealKind.Goods } => texts["deal.why.WeCannot.need", Theirs(texts, about)],
        _ => texts[$"deal.why.{why}"],
    };

    /// <summary>How long a peace of so many seasons is.</summary>
    public static string Length(Texts texts, int seasons) => texts[$"deal.length.{seasons}"];

    private static string Theirs(Texts texts, DealPart part) => texts[$"deal.their.{(part.Kind == DealKind.Goods ? $"{part.Load.Good}" : $"{part.Kind}")}"];

    private static string IdOf(DealPart part) => part.Kind switch
    {
        DealKind.Goods => $"{part.Load.Good}",
        DealKind.Knowledge => $"Teach{part.Piece}",
        _ => $"{part.Kind}",
    };

    private static string Title(Texts texts, DealPart part) => TopCase(texts[part.Kind == DealKind.Goods ? $"good.{part.Load.Good}" : $"deal.card.{part.Kind}"]);

    private static string Line(World world, Texts texts, DealPart part, int giver) => part.Kind switch
    {
        DealKind.Goods => "",
        DealKind.Knowledge => TopCase(KnowledgeWords.Name(texts, part.Piece)),
        DealKind.Land when world.TryGet<Building>(new(part.Place), out var building) =>
            texts[$"deal.card.Land.{Way(world, part, giver)}", BuildingWords.NameInside(world, texts, building)],
        DealKind.Land => texts["deal.card.Land.gone"],
        DealKind.Peace => texts["deal.card.Peace.line"],
        _ => texts[$"deal.card.{part.Kind}.{Side(giver)}"],
    };

    private static string Name(World world, Texts texts, DealPart part, int giver) => part.Kind switch
    {
        DealKind.Goods => MessengerWords.Units(texts, part.Whole),
        DealKind.Land when world.TryGet<Building>(new(part.Place), out var building) =>
            texts[$"deal.part.Land.{Way(world, part, giver)}", BuildingWords.NameInside(world, texts, building)],
        DealKind.Land => texts["deal.part.Land.gone"],
        DealKind.Knowledge => texts["deal.part.Knowledge", KnowledgeWords.Name(texts, part.Piece)],
        DealKind.Peace => texts[$"deal.part.Peace.{part.Seasons}"],
        _ => texts[$"deal.part.{part.Kind}"],
    };

    private static string Help(World world, Texts texts, DealPart part, int giver) => part.Kind switch
    {
        DealKind.Goods => texts[$"deal.help.Goods.{Side(giver)}", MessengerWords.Units(texts, part.Load)],
        DealKind.Land => texts[$"deal.help.Land.{Way(world, part, giver)}"],
        // The lesson counts only from the day of its stage, and the player must know it before the deal.
        DealKind.Knowledge when giver != Ownership.FirstCity && Sleepers.IsHidden(world, Ownership.FirstCity, part.Piece) =>
            $"{texts["deal.help.Knowledge.later", StageWords.Name(world, texts, Sleepers.StageOf(world, Ownership.FirstCity, part.Piece))]} {KnowledgeWords.Gives(world, texts, PieceKinds.Of(part.Piece))}. {texts["deal.help.Knowledge.theirs"]}",
        DealKind.Knowledge when giver != Ownership.FirstCity => $"{KnowledgeWords.Gives(world, texts, PieceKinds.Of(part.Piece))}. {texts["deal.help.Knowledge.theirs"]}",
        DealKind.Knowledge => texts["deal.help.Knowledge.ours"],
        DealKind.View => texts[$"deal.help.View.{Side(giver)}"],
        _ => texts[$"deal.help.{part.Kind}"],
    };

    // The owner takes the building away. The host lets it stay.
    private static string Way(World world, DealPart part, int giver) => Ownership.Of(world, new(part.Place)) == giver ? "leaves" : "stays";

    private static string Side(int giver) => giver == Ownership.FirstCity ? "ours" : "theirs";

    internal static string TopCase(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
