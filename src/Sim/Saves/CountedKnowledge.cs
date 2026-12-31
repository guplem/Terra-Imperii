using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the knowledge that comes from numbers. Before, each piece had a bar of its own, and work, lessons, loads and ideas
/// filled it. What a city knew, it keeps. A bar that began becomes a share of the new number, and the page says that it is from before.
/// The games of format 51 and 52 had the statistics already, so only the part that they do not cover is from before.
/// </summary>
internal static class CountedKnowledge
{
    private const string Names = "Terra.Sim.Knowledge.";
    private const string City = $"{Names}CityKnowledge";
    private const string Learning = $"{Names}Learning";
    private const string Way = $"{Names}Way";
    private const string Notice = "Terra.Sim.Notices.Notice";
    private const string Kind = "Terra.Sim.Notices.NoticeKind";
    private const string Study = "Terra.Sim.Orders.Study";
    private const string Falling = "Terra.Sim.Forests.Falling";

    /// <summary>The whole bar of the old game.</summary>
    private const long Full = 1_000_000;

    public static void Begin(SavedWorld saved)
    {
        saved.AddField(City, "School", _ => saved.Make("Terra.Sim.History.Counts", ("_of", new SavedAmounts([]))));
        saved.AddField(City, "Begun", city => Shares(saved, city));
        saved.DropField(Learning, "Progress");

        // The wish was a piece, and now it is a work. The school takes the nearest one until the player chooses again.
        saved.DropField(City, "Study");
        saved.AddField(City, "Study", _ => null);
        saved.DropField(Study, "Piece");
        saved.AddField(Study, "Statistic", _ => null);

        // Nobody has an idea by chance any more, and only a teacher brings a piece from a neighbor. The two old ways become the ones that
        // are nearest: an idea came at work, and somebody of the neighbor told the piece. The name of who only listened goes away.
        foreach (var piece in All(saved, Learning))
        {
            var by = (SavedName)piece["By"]!;
            piece["By"] = $"{by}" switch { "Idea" => Named(by.Kind, "Practice"), "Trade" => Named(by.Kind, "Lesson"), _ => by };
            piece["Finder"] = $"{by}" == "Trade" ? null : piece["Finder"];
        }
        saved.DropValue(Way, "Idea");
        saved.DropValue(Way, "Trade");

        saved.Remove(Notice, saved.Stores.Where(store => store.Things[0].Kind.Name == Notice)
            .SelectMany(store => store.Ids.Zip(store.Things)).Where(item => $"{item.Second["Kind"]}" == "NewIdea").Select(item => (long)item.First).ToHashSet());
        saved.DropValue(Kind, "NewIdea");
        saved.AddField(Notice, "Pieces", notice => $"{notice["Piece"]}" == "None" ? null : saved.MakeList($"{Names}PieceList", "_items", [notice["Piece"]]));
        saved.DropField(Notice, "Piece");

        // Nobody can say who cut a tree that falls in this moment.
        saved.AddField(Falling, "By", _ => 0L);
    }

    // The pieces that the city does not know yet leave its list.
    private static SavedThing Shares(SavedWorld saved, SavedThing city)
    {
        var pieces = (SavedThing)city["Pieces"]!;
        SavedThing[] all = [.. ((object?[])pieces["_items"]!).Cast<SavedThing>()];
        pieces["_items"] = all.Where(piece => (long)piece["Progress"]! >= Full).ToArray<object?>();
        var people = PeopleOf(saved, city);
        return saved.MakeList($"{Names}Begun", "_items", [.. all.Where(piece => (long)piece["Progress"]! < Full)
            .Select(piece => (Piece: piece["Piece"], Share: ((long)piece["Progress"]! * Begun.Whole / Full) - Counted(saved, city, people, $"{piece["Piece"]}")))
            .Where(begun => begun.Share > 0)
            .Select(begun => saved.Make($"{Names}BegunPiece", ("Piece", begun.Piece), ("Share", begun.Share)))]);
    }

    // The part of the number that the statistics have already.
    private static long Counted(SavedWorld saved, SavedThing city, Civilization people, string piece)
    {
        if (!Enum.TryParse<Piece>(piece, out var known) || Of(saved, city, "Terra.Sim.History.Statistics") is not { } statistics)
        {
            return 0;
        }
        var row = Books.Row(people, known);
        var total = (SavedAmounts)((SavedThing)statistics["Total"]!)["_of"]!;
        return total.Items.Where(item => $"{item.Name}" == $"{row.Statistic}").Sum(item => item.Amount) * Begun.Whole / row.Number;
    }

    private static Civilization PeopleOf(SavedWorld saved, SavedThing city) =>
        Of(saved, city, typeof(Culture).FullName!) is { } culture && Enum.TryParse<Civilization>($"{culture["Civilization"]}", out var people) ? people : Civilization.Rome;

    // What the city keeps: the first one at the land, and each other one at its own entity.
    private static SavedThing? Of(SavedWorld saved, SavedThing city, string kind)
    {
        var id = (long)city["City"]!;
        var keepers = id == 0 ? saved.Stores.Where(store => store.Things[0].Kind.Name == "Terra.Sim.Terrain.Land").SelectMany(store => store.Ids).Select(land => (long)land).ToArray() : [id];
        return saved.Stores.Where(store => store.Things[0].Kind.Name == kind).SelectMany(store => store.Ids.Zip(store.Things)).FirstOrDefault(item => keepers.Contains(item.First)).Second;
    }

    // An older save can lack a name that nobody used then.
    private static SavedName Named(SavedKind kind, string value)
    {
        if (!kind.Fields.Contains(value))
        {
            kind.Fields.Add(value);
        }
        return new(kind, SavedWorld.Find(kind, value));
    }

    private static IEnumerable<SavedThing> All(SavedWorld saved, string kind) => saved.Kinds.Where(known => known.Name == kind).SelectMany(known => saved.Things[known]);
}
