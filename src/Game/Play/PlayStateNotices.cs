using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Core;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Play;

/// <summary>What a click on a notice does, and the button that comes after it.</summary>
internal sealed partial class PlayState
{
    private string? _lastNotice;

    /// <summary>The list on the right side, in its order. The panel of a thing reads its next step from it.</summary>
    public IReadOnlyList<Notice> Notices { get; set; } = [];

    /// <summary>
    /// A click on a notice, and each notice does the same: it selects its thing, and the camera goes there and stays with it.
    /// It opens no page and gives no building to the hand, because the panel has the button for that.
    /// </summary>
    public void Help(Notice notice)
    {
        _lastNotice = notice.Id;

        // The grave of a dead person is nothing to see before the family laid the stone.
        var thing = notice.Target != 0 && world.Has<Position>(new(notice.Target)) && Kind.Of(world, notice.Target).Thing != Thing.None ? notice.Target : 0;
        if (thing == 0 && notice.At is null)
        {
            return;
        }
        ClosePages();
        Selection.Set(thing == 0 ? [] : [thing]);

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
    public NextStep? StepOf(int thing) => NextSteps.Of(world, texts, Notices, thing, _lastNotice);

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
            case StepKind.Neighbor or StepKind.Deal:
                ClosePages();
                OpenRelation(step.City);
                if (step.Kind == StepKind.Deal)
                {
                    OpenDeals();
                }
                return;
        }
        if (step.Build is not { } type || OpenIfUnknown(type))
        {
            return;
        }

        // The player looks for a place now, so the camera must not walk away with somebody.
        StopFollowing();
        Hold(type);
        if (Digs)
        {
            await Ground.Look();
            GoToStone();
        }
    }
}
