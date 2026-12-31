using Terra.Play.Knowledge;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

/// <summary>What the player does with the page of the knowledge.</summary>
internal sealed partial class PlayState
{
    /// <summary>The page of the knowledge is on the screen.</summary>
    public bool IsKnowledgeOpen { get; private set; }

    /// <summary>The piece that the page explains.</summary>
    public Piece Piece { get; private set; }

    public void ToggleKnowledge()
    {
        if (IsKnowledgeOpen)
        {
            ClosePages();
            return;
        }
        OpenKnowledge(KnowledgeSheet.First(world));
    }

    public void OpenKnowledge(Piece piece)
    {
        ClosePages();
        (IsKnowledgeOpen, Piece) = (true, piece);
    }

    /// <summary>The pupils shall practice this. The same choice again gives it back to the school.</summary>
    public void Practice(Statistic statistic)
    {
        var isNow = SchoolSheet.Of(world, texts, Clock.Waiting) is { IsOwn: true } sheet && sheet.Rows.Any(row => row.IsNow && row.Statistic == statistic);
        Give([new Study(isNow ? null : statistic)]);
        Say(isNow ? texts["practice.said.auto"] : texts["practice.said", KnowledgeWords.Inside(texts[$"practice.{statistic}"])]);
    }

    /// <summary>The player takes a school to the pointer.</summary>
    public void PlaceSchool()
    {
        ClosePages();
        Hold(Culture.PeopleOf(world).First(Role.School));
    }

    // A building that nobody knows fits nowhere. So the page tells how to learn it, in place of a red shape at the pointer.
    private bool OpenIfUnknown(Design design)
    {
        if (KnowledgeRules.Lacks(world, design) is not { } kind)
        {
            return false;
        }
        OpenKnowledge(kind.Piece);
        return true;
    }
}
