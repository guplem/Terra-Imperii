using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Play.Civilizations;
using Terra.Play.Hearing;
using Terra.Sim.Civilizations;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Shell;

/// <summary>
/// The civilization that the screen shows: its models, people, words, colors and sounds. Each scene begins with
/// <see cref="Begin"/>, so nothing of another city stays.
/// </summary>
internal static class CityLook
{
    public static Civilization Civilization { get; private set; }

    /// <summary>The definition, with the Roman thing in each gap.</summary>
    public static CivilizationKind Kind { get; private set; } = CivilizationKinds.Filled(Civilization.Rome);

    /// <summary>The horn of the city tells good news.</summary>
    public static Sound GoodNews => new($"{Kind.Horn}-good-news", Dip: MusicDip.Horn);

    /// <summary>The horn of the city tells danger.</summary>
    public static Sound Warning => new($"{Kind.Horn}-warning", Dip: MusicDip.Horn);

    /// <summary>Call it before the first panel, because a panel keeps its words and its colors.</summary>
    public static void Begin(SimWorld world)
    {
        Civilization = Culture.Of(world);
        Kind = CivilizationKinds.Filled(Civilization);
        Language.Speak(Civilization);
        Style.Take(Kind.Palette!);
    }
}
