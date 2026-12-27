using Godot;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Terra.Sim.Hunting;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>What the robot sees of a hunt.</summary>
internal sealed partial class Robot
{
    // `hunter`: the one who is nearest to the own herd.
    private IEnumerable<Entity> Hunters() => play.World.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Hunt)
        .OrderBy(item => ToHerd(item.Entity, item.Component)).Select(item => item.Entity);

    private float ToHerd(Entity person, Errand errand) => play.World.TryGet<WildHerd>(new(errand.To), out var herd)
        ? Metres(Herds.At(herd, play.World.Now)).DistanceTo(Metres(play.World.Get<Position>(person))) : float.MaxValue;

    private bool? Hunt(string[] parts, float number) => parts[0] switch
    {
        // `stalks:20`: a hunter is so near to the herd, in metres.
        "stalks" => play.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Hunt && ToHerd(item.Entity, item.Component) < number),
        "hunter" => Hunters().Any(),
        "prey" => play.World.All<Prey>().Count >= number,
        "herd" => GetTree().Root.FindChildren("*", owned: false).OfType<Life.WildHerdsView>().Any(herds => herds.Animals.Count() >= number),
        _ => null,
    };

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
