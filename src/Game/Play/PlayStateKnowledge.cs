using Terra.Play.Knowledge;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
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

    /// <summary>The school shall teach this next.</summary>
    public void Wish(Piece piece)
    {
        Give([new Study(piece)]);
        Say(texts["said.wish", KnowledgeWords.Name(texts, piece)]);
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
