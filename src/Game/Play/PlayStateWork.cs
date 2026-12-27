using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>What buildings cost, before and after the click.</summary>
internal sealed partial class PlayState
{
    /// <summary>The work of the plans and the sites.</summary>
    public WorkAnswers Work { get; } = new();

    /// <summary>The trees around a camp.</summary>
    public WoodAnswers Wood { get; } = new();

    /// <summary>The nearest free person comes to work at this place.</summary>
    public void Call(Entity place) => Answer(SmartClick.Call(place, clock.Waiting), PlaceOf(place.Id));

    /// <summary>What a type of building would do with the selection.</summary>
    public Replacing Change(Design design) => Replacing.Of(world, Selection.Active(world), design);
}
