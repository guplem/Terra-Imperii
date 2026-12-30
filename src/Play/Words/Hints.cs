using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>
/// The first minutes: a few small hints, one at a time. A hint goes away when the player did it, even before it came.
/// </summary>
public sealed class Hints
{
    public static readonly IReadOnlyList<string> Steps = ["camera", "wood-camp", "people", "first-log"];

    private readonly bool[] _done = new bool[Steps.Count];
    private int _woodBefore = -1;

    /// <summary>The number of the hint to show, or -1 when the player knows all.</summary>
    public int Current => Array.IndexOf(_done, false);

    /// <summary>A sign for each hint, for a save: 1 is done.</summary>
    public string State
    {
        get => string.Concat(_done.Select(done => done ? '1' : '0'));
        set
        {
            for (var i = 0; i < Math.Min(value.Length, _done.Length); i++)
            {
                _done[i] = value[i] == '1';
            }
        }
    }

    /// <summary>The words of the hint, or null.</summary>
    public string? Key => Current < 0 ? null : $"hint.{Steps[Current]}";

    public void CameraMoved() => _done[0] = true;

    public void Gave(World world, Order order)
    {
        _done[1] |= order is PlaceBuilding place && BuildingKinds.RoleOf(place.Type) == Role.Wood;
        _done[2] |= IsForWood(world, order) && (_done[1] || HasCamp(world));
    }

    // The words that follow speak of a tree, so another order must not end this step.
    private static bool IsForWood(World world, Order order) => order switch
    {
        AssignJob job => world.Has<Site>(new(job.Workplace)),
        Send send => send.Errand.Kind is ErrandKind.Chop or ErrandKind.Build,
        _ => false,
    };

    /// <summary>Counts each order of an answer.</summary>
    public void Gave(World world, Response response)
    {
        foreach (var order in response.Orders)
        {
            Gave(world, order);
        }
    }

    public void Skip() => Array.Fill(_done, true);

    /// <summary>Looks at the world. It is true at the moment when the first new log lies in a camp or a store.</summary>
    public bool Watch(World world)
    {
        if (_done[3])
        {
            return false;
        }
        _done[1] |= world.Ours<Building>().Any(item => item.Component.Role == Role.Wood);
        var wood = world.Ours<Stock>().Where(item => Storage.IsStore(world, item.Entity) || world.TryGet<Building>(item.Entity, out var place) && place.Role == Role.Wood && !world.Has<Site>(item.Entity)).Sum(item => item.Component.Held[Good.Wood]);
        var isNew = _woodBefore >= 0 && wood > _woodBefore && _done[1] && HasCamp(world);
        _woodBefore = wood;
        if (isNew)
        {
            // Who sees the log does not need the hint about people any more.
            _done[2] = _done[3] = true;
        }
        return isNew;
    }

    private static bool HasCamp(World world) =>
        world.Ours<Building>().Any(item => item.Component.Role == Role.Wood && !world.Has<Site>(item.Entity));
}
