using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>
/// Who stays because the player said so. One click fixes or releases, and the same click takes it back, also in a pause: the
/// orders that still wait count already.
/// </summary>
public static class Holds
{
    /// <summary>All people of the city whom the player sent.</summary>
    public static IReadOnlyList<int> All(World world, IReadOnlyList<Order> waiting) =>
        [.. world.Ours<Job>().Where(item => item.Component.IsFixed).Select(item => item.Entity.Id)
            .Union(waiting.OfType<AssignJob>().Select(order => order.Person)).Union(waiting.OfType<FixJob>().Select(order => order.Person))
            .Where(id => JobWords.IsFixed(world, waiting, id))];

    /// <summary>The people of the selection: the selected ones, and who works in a selected place.</summary>
    public static IReadOnlyList<int> People(World world, IReadOnlyList<int> selected) =>
        [.. selected.SelectMany(id => Selections.Kind.Of(world, id).IsBuilt ? HireSystem.Workers(world, new(id)).Select(worker => worker.Id) : [id])];

    /// <summary>Somebody of them stays because of the player, so the button releases.</summary>
    public static bool IsOn(World world, IReadOnlyList<Order> waiting, IReadOnlyList<int> selected) =>
        People(world, selected).Any(id => IsSoldier(world, waiting, id) || JobWords.IsFixed(world, waiting, id));

    /// <summary>Releases all who are fixed. When nobody is, it fixes each one who has work.</summary>
    public static IReadOnlyList<Order> Turn(World world, IReadOnlyList<Order> waiting, IReadOnlyList<int> selected)
    {
        var people = People(world, selected);
        return !IsOn(world, waiting, selected)
            ? [.. people.Where(id => JobWords.Of(world, waiting, id) == JobHold.Alone).Select(id => new FixJob(id, true))]
            :
            [
                .. people.Where(id => IsSoldier(world, waiting, id)).Select(id => new EndDuty(id)),
                .. people.Where(id => JobWords.IsFixed(world, waiting, id)).Select(id => new FixJob(id, false)),
            ];
    }

    private static bool IsSoldier(World world, IReadOnlyList<Order> waiting, int id) =>
        world.Has<Duty>(new(id)) && !waiting.OfType<EndDuty>().Any(order => order.Person == id);
}
