using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Saves;

namespace Terra.Sim.Tests.Saves;

/// <summary>Makes a save look as before format 53, when each piece had a bar of its own. Then a test can run the later steps on it.</summary>
internal static class OldBars
{
    public const long Full = 1_000_000;
    private const string Piece = "Terra.Sim.Knowledge.Piece";
    private const string City = "Terra.Sim.Knowledge.CityKnowledge";
    private const string Notice = "Terra.Sim.Notices.Notice";

    /// <param name="saved">The save.</param>
    /// <param name="bar">How full the bar of a piece was, or null for a whole one.</param>
    public static SavedWorld Undo(SavedWorld saved, Func<string, long>? bar = null)
    {
        saved.AddField(typeof(Learning).FullName!, "Progress", learning => bar?.Invoke($"{learning["Piece"]}") ?? Full);
        foreach (var field in (string[])["School", "Begun", "Study"])
        {
            saved.DropField(City, field);
        }
        saved.AddField(City, "Study", _ => None(saved));
        saved.DropField(Notice, nameof(Sim.Notices.Notice.Pieces));
        saved.AddField(Notice, "Piece", notice => $"{notice["Kind"]}" == nameof(NoticeKind.Learned) ? new SavedName(None(saved).Kind, SavedWorld.Find(None(saved).Kind, "Weights")) : None(saved));
        return saved;
    }

    private static SavedName None(SavedWorld saved)
    {
        var kind = saved.Kinds.FirstOrDefault(kind => kind.Name == Piece);
        if (kind is null)
        {
            saved.Kinds.Add(kind = new(Piece, true));
            saved.Things[kind] = [];
        }
        kind.Fields.AddRange(Enum.GetNames<Sim.Knowledge.Piece>().Except(kind.Fields));
        return new(kind, SavedWorld.Find(kind, "None"));
    }
}
