namespace Terra.Sim.Saves;

/// <summary>
/// The save step for the permanent knowledge. Before, each piece had the people who knew it, and the city forgot it a year after the
/// last one. What a city knew when it was saved, it keeps. A piece that it forgot before has half of its way, and stays like that.
/// </summary>
internal static class LastingKnowledge
{
    private const string Learning = "Terra.Sim.Knowledge.Learning";
    private const string Notice = "Terra.Sim.Notices.Notice";
    private const string Kind = "Terra.Sim.Notices.NoticeKind";

    private static readonly string[] Gone = ["KnowledgeFades", "Forgotten"];

    public static void Keep(SavedWorld saved)
    {
        saved.DropField(Learning, "Holders");
        saved.DropField(Learning, "LostAt");
        saved.Drop("Terra.Sim.Knowledge.Holders");
        LoseWrongDays(saved);

        // The warning and the news of it say something that is not true any more.
        saved.Remove(Notice, saved.Stores.Where(store => store.Things[0].Kind.Name == Notice)
            .SelectMany(store => store.Ids.Zip(store.Things)).Where(item => Gone.Contains($"{item.Second["Kind"]}")).Select(item => (long)item.First).ToHashSet());
        foreach (var kind in Gone)
        {
            saved.DropValue(Kind, kind);
        }
    }

    // A piece that slept got the day of its stage in place of the day when somebody heard it. Nobody can say the true day any more.
    private static void LoseWrongDays(SavedWorld saved)
    {
        var steps = All(saved, "Terra.Sim.Civilizations.StageReached").Concat(All(saved, "Terra.Sim.History.Mark").Where(mark => $"{mark["Kind"]}" == "Stage"))
            .Select(step => (long)step["At"]!).ToHashSet();
        foreach (var piece in All(saved, Learning).Where(piece => steps.Contains((long)piece["At"]!)))
        {
            piece["At"] = -1L;
        }
    }

    private static IEnumerable<SavedThing> All(SavedWorld saved, string kind) => saved.Kinds.Where(known => known.Name == kind).SelectMany(known => saved.Things[known]);
}
