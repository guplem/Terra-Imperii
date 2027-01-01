using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Homes;
using Terra.Sim.Orders;

namespace Terra.Play.Orders;

/// <summary>The orders of a button that needs no more clicks.</summary>
public static class CommandOrders
{
    /// <summary>All of them have the mark, so the button takes it away.</summary>
    public static bool IsRemembered(World world, IReadOnlyList<int> selected) =>
        selected.Count > 0 && selected.All(id => world.Has<Remembered>(new(id)) || !Kind.Of(world, id).IsPerson);

    /// <summary>The site has the first place already, so the button gives it back.</summary>
    public static bool IsFirst(World world, IReadOnlyList<int> selected) => selected.Count == 1 && world.Has<FirstSite>(new(selected[0]));

    /// <summary>The button is on, and the next press takes its wish back.</summary>
    public static bool IsOn(World world, Command command, IReadOnlyList<int> selected) =>
        (command == Command.Remember && IsRemembered(world, selected)) || (command == Command.First && IsFirst(world, selected));

    /// <summary>The key of the short answer after the button.</summary>
    public static string Done(World world, Command command, IReadOnlyList<int> selected) =>
        !IsOn(world, command, selected) ? $"done.{command}" : command == Command.First ? "done.NotFirst" : "done.Forget";

    public static IReadOnlyList<Order> Of(World world, Command command, IReadOnlyList<int> selected) => command switch
    {
        Command.Remember => [.. selected.Where(id => Kind.Of(world, id).IsPerson).Select(id => new Remember(id, !IsRemembered(world, selected)))],
        Command.First => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Site).Select(id => new GoFirst(id, !IsFirst(world, selected)))],
        Command.Hold => FightClick.Hold(world, selected.Where(id => Kind.Of(world, id) is { Thing: Thing.Adult, IsForeign: false })),
        Command.CancelSite => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Site).Select(id => new CancelSite(id))],
        Command.KeepBuilding => [.. selected.Where(id => Kind.Of(world, id) is { IsForeign: false, Thing: Thing.Demolition } && world.Has<Demolition>(new(id))).Select(id => new CancelSite(id))],
        Command.KeepHome => [.. selected.Where(id => Ownership.Of(world, new(id)) == Ownership.FirstCity && world.Has<HomeChange>(new(id))).Select(id => new CancelSite(id))],
        Command.Demolish => [.. selected.Where(id => Kind.Of(world, id).Thing == Thing.Building).Select(id => new Demolish(id))],
        Command.PutDown =>
        [
            .. from id in selected
               // A bowl of the supper is no load. It is empty in a moment.
               where world.TryGet<Hands>(new(id), out var hands) && hands.Load is not (Good.None or Good.Stew)
               let load = world.Get<Hands>(new(id))
               select new Perform(id, Act.Drop(load.Load, load.Amount)),
        ],
        _ => [],
    };
}
