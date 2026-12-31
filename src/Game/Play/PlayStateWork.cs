using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

/// <summary>What buildings cost, before and after the click.</summary>
internal sealed partial class PlayState
{
    /// <summary>The work of the plans and the sites.</summary>
    public WorkAnswers Work { get; } = new();

    /// <summary>The trees around a camp.</summary>
    public WoodAnswers Wood { get; } = new();

    /// <summary>What the people of a gatherers' camp find.</summary>
    public WildAnswers Wild { get; } = new();

    /// <summary>The nearest free person comes to work at this place.</summary>
    public void Call(Entity place)
    {
        _called.RemoveAll(call => world.Now > call.At + ShowsSoon);
        var response = SmartClick.Call(place, [.. clock.Waiting, .. _called.Select(call => call.Order)]);
        _called.AddRange(response.Orders.Select(order => (world.Now, order)));
        Answer(response, PlaceOf(place.Id));
    }

    // The picture shows an order a moment after the click. A fast second click must not mean the same person.
    private const int ShowsSoon = 5; // ticks
    private readonly List<(long At, Order Order)> _called = [];

    /// <summary>The replace tool can make this building out of one of the selected ones.</summary>
    public bool CanBecome(Design design) => Selection.Active(world).Any(id => world.TryGet<Building>(new(id), out var old) && Replacing.CanBecome(old.Type, design.Type));

    private readonly ChangeAnswers _changes = new();

    /// <summary>The same as <see cref="Change"/>, for a card that asks in each picture.</summary>
    public Replacing ChangeForCard(Design design) => _changes.Of(world, Selection.Active(world), design);

    /// <summary>What a type of building would do with the selection.</summary>
    public Replacing Change(Design design) => Replacing.Of(world, Selection.Active(world), design);
}
