using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Play.Selections;

/// <summary>
/// The last row of a panel. The commands stand in a fixed order, so the finger finds each one again. What takes something
/// away stands alone at the end.
/// </summary>
/// <param name="Commands">From left to right.</param>
/// <param name="Last">The one at the right end, or null.</param>
/// <param name="Offered">What is possible now. The rest keeps its place, but it is pale.</param>
public sealed record CommandLine(IReadOnlyList<Command> Commands, Command? Last, IReadOnlyList<Command> Offered)
{
    // A load comes and goes all the time, so its command is the last one of the left side and moves no other.
    private static readonly Command[] Order =
    [
        Command.GiveWork, Command.ShowWorkers, Command.First, Command.FixWorkers, Command.TakeControl, Command.ChangeImportance, Command.Attack, Command.Hold,
        Command.BuildAnother, Command.Replace, Command.KeepHome, Command.Remember, Command.Center, Command.PutDown,
    ];

    private static readonly Command[] Ends = [Command.Fix, Command.KeepBuilding, Command.CancelSite, Command.Demolish];

    /// <param name="world">The city.</param>
    /// <param name="offered">What the buttons and the keys can do now.</param>
    /// <param name="selected">The selection. One workplace alone shows the steps of its work, and one person with work the row of the pin, so they need no command for them.</param>
    public static CommandLine Of(World world, IReadOnlyList<Command> offered, IReadOnlyList<int> selected)
    {
        var hasJobs = selected.Count > 0 && selected.All(id => Kind.Of(world, id) is { Thing: Thing.Building, HasJobs: true, IsForeign: false });
        var hasPeople = hasJobs || (selected.Count > 0 && selected.All(id => Kind.Of(world, id) is { Thing: Thing.Site or Thing.Demolition, IsForeign: false }));
        bool IsThere(Command command) => command switch
        {
            Command.ShowWorkers => hasJobs,
            Command.FixWorkers => hasPeople,
            Command.Fix => offered.Contains(command) && !(selected.Count == 1 && world.Has<Job>(new(selected[0]))),
            Command.ChangeImportance => selected.Count > 1 && offered.Contains(command),
            _ => offered.Contains(command),
        };
        return new([.. Order.Where(IsThere)], Ends.Where(IsThere).Cast<Command?>().FirstOrDefault(), offered);
    }

    public bool CanUse(Command command) => Offered.Contains(command);

    /// <summary>Something is gone after it, so it is red.</summary>
    public static bool IsLoss(Command command) => command is Command.Demolish or Command.CancelSite;
}
