using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Selections;

/// <summary>A button of the panel of the selection.</summary>
public enum Command
{
    /// <summary>The next click chooses the work: a workplace, a site, a tree or goods.</summary>
    GiveWork,

    /// <summary>The selected people stay in their work. When somebody of them is fixed already, it releases them.</summary>
    Fix,

    /// <summary>The same for all people of a place.</summary>
    FixWorkers,
    PutDown,
    ShowWorkers,
    BuildAnother,

    /// <summary>Another type of building in the same place. It also works for many buildings at once.</summary>
    Replace,
    Demolish,

    /// <summary>The importance of the work, for all workplaces of this type.</summary>
    ChangeImportance,
    KeepBuilding,

    /// <summary>A home that waits for its new house stays as it is.</summary>
    KeepHome,
    CancelSite,

    /// <summary>People work at this site before all others.</summary>
    First,
    Center,

    /// <summary>The player becomes this person.</summary>
    TakeControl,

    /// <summary>The next click chooses an enemy, or a place to go to with weapons.</summary>
    Attack,

    /// <summary>The people become soldiers and hold their place.</summary>
    Hold,

    /// <summary>Marks the people, so that the player gets news of them. For people with the mark, it takes the mark away.</summary>
    Remember,
}

public static class Commands
{
    /// <summary>
    /// The key of each command. The keys are not W, A, S, D, Q or E, because these always move the camera while the
    /// building menu is closed.
    /// </summary>
    public static char Key(Command command) => command switch
    {
        Command.GiveWork => 'R',
        Command.ShowWorkers or Command.First => 'R',
        Command.Center => 'F',
        Command.Remember => 'X',
        Command.TakeControl or Command.ChangeImportance => 'T',
        Command.CancelSite or Command.Demolish or Command.KeepBuilding => 'X',
        Command.Hold or Command.KeepHome => 'Z',

        // The same key for a person and for a place, and beside no key that takes something away.
        Command.Fix or Command.FixWorkers => 'G',
        Command.PutDown or Command.Replace => 'C',
        _ => 'V',
    };

    /// <summary>The commands that all things share, so a mixed selection has fewer.</summary>
    public static IReadOnlyList<Command> Shared(World world, IReadOnlyList<int> selected)
    {
        if (selected.Count == 0)
        {
            return [];
        }
        var shared = selected.Select(id => Kind.Of(world, id)).Distinct()
            .Select(Of).Aggregate((all, next) => [.. all.Intersect(next)]);
        return [.. shared.Where(command => IsUseful(world, command, selected))];
    }

    private static Command[] Of(Kind kind) => kind.IsForeign ? [Command.Center] : kind.Thing switch
    {
        Thing.Adult => [Command.GiveWork, Command.TakeControl, Command.Attack, Command.Hold, Command.Fix, Command.PutDown, Command.Remember, Command.Center],
        Thing.Child => [Command.Remember, Command.Center],
        Thing.Site => [Command.First, Command.FixWorkers, Command.BuildAnother, Command.CancelSite, Command.Center],
        Thing.Demolition => [Command.FixWorkers, Command.KeepBuilding, Command.Center],
        Thing.Building when BuildingKinds.IsOpen(kind.Type) => [Command.BuildAnother, Command.Demolish, Command.Center],
        Thing.Building when kind.HasJobs =>
            [Command.ShowWorkers, Command.FixWorkers, Command.ChangeImportance, Command.BuildAnother, Command.Replace, Command.Demolish, Command.Center],
        Thing.Building => [Command.BuildAnother, Command.Replace, Command.KeepHome, Command.Demolish, Command.Center],
        _ => [Command.Center],
    };

    /// <summary>A bowl of the supper is no load. It is empty in a moment, and nobody puts it on the ground.</summary>
    public static bool IsLoad(Good good) => good is not (Good.None or Good.Stew);

    // A button that can do nothing only disturbs.
    private static bool IsUseful(World world, Command command, IReadOnlyList<int> selected) => command switch
    {
        Command.TakeControl or Command.First => selected.Count == 1,
        Command.Fix => selected.Any(id => world.Has<Job>(new(id)) || world.Has<Duty>(new(id))),
        Command.PutDown => selected.Any(id => world.TryGet<Hands>(new(id), out var hands) && IsLoad(hands.Load)),
        Command.ShowWorkers or Command.FixWorkers => selected.Any(id => HireSystem.Workers(world, new(id)).Count > 0),
        Command.BuildAnother => selected.Select(id => Kind.Of(world, id)).Select(kind => (kind.Type, kind.Builders)).Distinct().Count() == 1,
        // The field of an old farm belongs to the new one already.
        Command.KeepBuilding => !selected.Any(id => FarmChange.IsReplaced(world, new(id))) && selected.Any(id => world.Has<Demolition>(new(id))),
        Command.KeepHome => selected.Any(id => world.Has<HomeChange>(new(id))),
        Command.Replace => !selected.Any(id => world.Has<HomeChange>(new(id))),
        Command.ChangeImportance => selected.Select(id => Kind.Of(world, id).Role).Distinct().Count() == 1,
        _ => true,
    };
}
