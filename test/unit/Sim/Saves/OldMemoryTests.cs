using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 52, people held the knowledge, and a city could forget a piece.
public sealed class OldMemoryTests
{
    private const string Holders = "Terra.Sim.Knowledge.Holders";
    private static readonly int[] People = [3];

    [Fact]
    public void What_waited_to_be_forgotten_is_safe_and_a_forgotten_piece_keeps_its_half()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        Learning known = new(Piece.Weights, Learning.Full, Way.Practice, 7, new(3, 0, 0));
        Learning half = new(Piece.Mortar, Learning.Full / 2, Way.School, -1, null);
        KnowledgeRules.Change(town.World, 0, now => now with { Pieces = new([half, known]) });
        foreach (var kind in (NoticeKind[])[NoticeKind.Learned, NoticeKind.NewIdea, NoticeKind.FewClothes, NoticeKind.FirstSale])
        {
            town.World.Set(town.World.Create(), new Notice(kind, Severity.Warning, new(0, 0), 3, 1, 0, 9_000, Piece: Piece.Weights));
        }

        var saved = SavedWorld.Of(SaveFile.Payload(town.World));
        saved.AddField(typeof(Learning).FullName!, "Holders", _ => saved.Make(Holders, ("_people", People)));
        saved.AddField(typeof(Learning).FullName!, "LostAt", _ => 5L);
        // Two of the notices stand for the ones that are gone.
        saved.RenameValue(typeof(NoticeKind).FullName!, nameof(NoticeKind.Learned), "KnowledgeFades");
        saved.RenameValue(typeof(NoticeKind).FullName!, nameof(NoticeKind.FewClothes), "Forgotten");
        SaveSteps.All[52 - 2](saved);
        var opened = saved.Build([]);
        Assert.Equal([half, known], KnowledgeRules.Of(opened)!.Pieces.Items);
        Assert.Equal([NoticeKind.NewIdea, NoticeKind.FirstSale], opened.All<Notice>().Select(item => item.Component.Kind));
    }
}
