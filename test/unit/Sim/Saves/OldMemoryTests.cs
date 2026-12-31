using Terra.Sim.Core;
using Terra.Sim.History;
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

    // The day of the stage stood there in place of the day when somebody heard the piece.
    [Fact]
    public void A_piece_that_slept_until_its_stage_has_no_day()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        CityHistory.Add(town.World, new Mark(MarkKind.Stage, 400, 400, default, 1));
        Learning slept = new(Piece.Bricks, Way.Lesson, 400, null);
        Learning own = new(Piece.Mortar, Way.School, 390, null);
        KnowledgeRules.Change(town.World, 0, now => now with { Pieces = new([own, slept]) });
        Assert.Equal([own, slept with { At = -1 }], KnowledgeRules.Of(Opened(town.World))!.Pieces.Items);
    }

    [Fact]
    public void What_waited_to_be_forgotten_is_safe_and_a_forgotten_piece_keeps_its_half()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        Learning known = new(Piece.Weights, Way.Practice, 7, new(3, 0, 0));
        Learning half = new(Piece.Mortar, Way.School, -1, null);
        KnowledgeRules.Change(town.World, 0, now => now with { Pieces = new([half, known]) });
        foreach (var kind in (NoticeKind[])[NoticeKind.Learned, NoticeKind.FewClothes, NoticeKind.FirstSale])
        {
            town.World.Set(town.World.Create(), new Notice(kind, Severity.Warning, new(0, 0), 3, 1, 0, 9_000));
        }

        var opened = Opened(town.World, piece => piece == nameof(Piece.Mortar) ? OldBars.Full / 2 : OldBars.Full);
        Assert.Equal([known], KnowledgeRules.Of(opened)!.Pieces.Items);
        Assert.Equal(Begun.Whole / 2, KnowledgeRules.Of(opened)!.Begun.Of(Piece.Mortar));
        Assert.Equal([NoticeKind.FirstSale], opened.All<Notice>().Select(item => item.Component.Kind));
    }

    // Two of the notices stand for the ones that are gone.
    private static World Opened(World world, Func<string, long>? bar = null)
    {
        var saved = OldBars.Undo(SavedWorld.Of(SaveFile.Payload(world)), bar);
        saved.AddField(typeof(Learning).FullName!, "Holders", _ => saved.Make(Holders, ("_people", People)));
        saved.AddField(typeof(Learning).FullName!, "LostAt", _ => 5L);
        saved.RenameValue(typeof(NoticeKind).FullName!, nameof(NoticeKind.Learned), "KnowledgeFades");
        saved.RenameValue(typeof(NoticeKind).FullName!, nameof(NoticeKind.FewClothes), "Forgotten");
        SaveSteps.All[52 - 2](saved);
        SaveSteps.All[53 - 2](saved);
        return saved.Build([]);
    }
}
