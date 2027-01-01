using Terra.Play.Diplomacy;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Work;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Play;

/// <summary>What a click on a notice does, and the button that comes after it.</summary>
internal sealed partial class PlayState
{
    // The row counts until the player selects something else.
    private (string? Row, int Selection) _last;

    /// <summary>What the player removed and pinned, and the time of each row.</summary>
    public NoticeList NoticeRows { get; set; } = new();

    /// <summary>All that is true, in the order of the list. The panel of a thing reads its next step from it.</summary>
    public IReadOnlyList<Notice> Notices { get; set; } = [];

    /// <summary>
    /// A click on a notice, and each notice does the same: it selects its thing, and the camera goes there and stays with it.
    /// It opens no page and gives no building to the hand, because the panel has the button for that.
    /// </summary>
    public void Help(Notice notice)
    {
        // The grave of a dead person is nothing to see before the family laid the stone.
        var thing = notice.Target != 0 && world.Has<Position>(new(notice.Target)) && Kind.Of(world, notice.Target).Thing != Thing.None ? notice.Target : 0;
        if (thing == 0 && notice.At is null)
        {
            return;
        }
        ClosePages();
        Selection.Set(thing == 0 ? [] : [thing]);
        _last = (notice.Id, Selection.Version);

        // Who leads a person sees the city through that person.
        if (Mode == Mode.Leading)
        {
            return;
        }
        SetMode(Mode.Normal);
        StopFollowing();
        if (thing == 0)
        {
            var at = notice.At!;
            camera.GoTo(new(at.X / 1000f, at.Z / 1000f));
            return;
        }
        GoTo([thing]);
        if (Following.Begin(world, [thing]))
        {
            camera.StartFollowing();
        }
    }

    /// <summary>What the player can do now about the notice of this thing, or null.</summary>
    public NextStep? StepOf(int thing) => NextSteps.Of(world, texts, Notices, thing, _last.Selection == Selection.Version ? _last.Row : null, clock.Waiting);

    /// <summary>The button of the next step.</summary>
    public async void Take(NextStep step)
    {
        switch (step.Kind)
        {
            case StepKind.Knowledge:
                OpenKnowledge(step.Piece);
                return;
            case StepKind.Coins:
                OpenChest();
                return;
            case StepKind.Neighbor:
                ClosePages();
                OpenRelation(step.City);
                return;
            case StepKind.Ask:
                OpenDeals(step.City);
                if (IsDealsOpen)
                {
                    GoodAsk.Fill(Draft, step.Good);
                }
                return;
            case StepKind.Look:
                Selection.Set([step.Thing]);
                GoTo([step.Thing]);
                return;
            case StepKind.Importance when step.Choice is { } choice:
                Choose(choice.Type, choice.Importance);
                return;
        }
        if (step.Kind == StepKind.Square)
        {
            SelectSquare();
            return;
        }
        if (step.Build is not { } type || OpenIfUnknown(type))
        {
            return;
        }

        Hold(type);
        if (step.Place is { } place)
        {
            // Else the camera goes on with the person who asked.
            StopFollowing();
            Suggest(place);
        }
        if (Digs)
        {
            await Ground.Look();
            GoToStone();
        }
    }
}
