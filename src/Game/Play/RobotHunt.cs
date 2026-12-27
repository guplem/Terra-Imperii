using Godot;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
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

    // `game-carried`: who has meat in the hands.
    private IEnumerable<Entity> Loaded() => play.World.All<Hands>().Where(item => item.Component.Load == Good.Meat).Select(item => item.Entity);

    // `deer`, `rabbits` and `wildpigs`: the nearest animal in the picture. When nobody sees one, it is the home of the nearest herd that the city knows.
    private Vector2 Herd(string kind)
    {
        if (kind is "hunter" or "game-carried")
        {
            return Metres(play.World.Get<Position>((kind == "hunter" ? Hunters() : Loaded()).First()));
        }
        // `game` is the animal that the hunter wants.
        var (type, near) = kind != "game" ? (Enum.Parse<HerdType>(kind, true), play.Camera.Target)
            : (play.World.Get<WildHerd>(new(play.World.Get<Errand>(Hunters().First()).To)).Type, Metres(play.World.Get<Position>(Hunters().First())));
        return GetTree().Root.FindChildren("*", owned: false).OfType<Life.WildHerdsView>().Single().NearestOf(type, near)
            ?? HuntWords.Known(play.World).Where(herd => herd.Type == type).Select(herd => (Vector2?)Metres(herd.Home)).MinBy(at => at!.Value.DistanceTo(near))
            ?? throw new InvalidOperationException($"The city knows no {kind}.");
    }

    private float ToHerd(Entity person, Errand errand) => play.World.TryGet<WildHerd>(new(errand.To), out var herd)
        ? Metres(Herds.At(herd, play.World.Now)).DistanceTo(Metres(play.World.Get<Position>(person))) : float.MaxValue;

    private bool? Hunt(string[] parts, float number) => parts[0] switch
    {
        // `stalks:20`: a hunter is so near to the herd, in metres.
        "stalks" => play.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Hunt && ToHerd(item.Entity, item.Component) < number),
        "hunter" => Hunters().Any(),
        "game-carried" => Loaded().Any(),
        "prey" => play.World.All<Prey>().Count >= number,
        "herd" => GetTree().Root.FindChildren("*", owned: false).OfType<Life.WildHerdsView>().Any(herds => herds.Animals.Count() >= number),
        _ => null,
    };

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
