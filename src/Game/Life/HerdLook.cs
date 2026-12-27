using Terra.Game.Audio;
using Terra.Game.People;
using Terra.Sim.Herding;

namespace Terra.Game.Life;

/// <summary>How the animals of a wild herd look and sound. All else is in <see cref="HerdKinds"/>.</summary>
/// <param name="First">The model of the first animal, which leads the herd.</param>
/// <param name="Grown">The model of the others.</param>
/// <param name="Young">The model of an animal that is not grown.</param>
/// <param name="FallSeconds">The length of the movement `Fall` in the files of the models.</param>
/// <param name="Load">What a hunter carries home.</param>
/// <param name="Flight">The sound of the flight, or null for light animals.</param>
internal sealed record HerdLook(string First, string Grown, string Young, float FallSeconds, Load Load, Sound? Flight = null)
{
    private static readonly HerdLook Deer = new("Stag", "Doe", "Fawn", 1.1f, Load.Deer, Sound.Hooves);
    private static readonly HerdLook Rabbits = new("Rabbit", "Rabbit", "Kit", 0.6f, Load.Rabbits);
    private static readonly HerdLook WildPigs = new("Boar", "Sow", "Piglet", 1.1f, Load.WildPig, Sound.Hooves);

    /// <summary>All models, so that the first herd does not stop the picture.</summary>
    public static IEnumerable<string> Models => HerdKinds.Wild.Select(Of).SelectMany(look => (string[])[look.First, look.Grown, look.Young]).Distinct();

    public static HerdLook Of(HerdType type) => type switch
    {
        HerdType.Deer => Deer,
        HerdType.Rabbits => Rabbits,
        HerdType.WildPigs => WildPigs,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No wild herd looks so."),
    };
}
