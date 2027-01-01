using Terra.Play.Hearing;
using Terra.Sim.Actions;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using GoodLooks = Terra.Game.Goods.GoodLooks;

namespace Terra.Game.Audio;

/// <summary>A sound that belongs to a moment of a motion.</summary>
public sealed record Cue(Sound Sound, Beat Beat);

/// <summary>
/// The sound of each thing that a person does. The game plays only what these lists say. A new <see cref="Deed"/> needs a
/// place here, and a test looks for it.
/// </summary>
public static class WorkSounds
{
    /// <summary>These have no sound. A spear has its own: see <see cref="Goods.SpearsView"/>. The fire and the murmur of the home are around a person who cooks, eats or sleeps. The voices of a market belong to the place.</summary>
    public static IReadOnlySet<Deed> Silent { get; } = new HashSet<Deed> { Deed.Wait, Deed.Learn, Deed.Eat, Deed.Sleep, Deed.Strike, Deed.Guard, Deed.Dodge, Deed.Train, Deed.Browse, Deed.Pray, Deed.Talk, Deed.Play, Deed.Celebrate, Deed.Rest, Deed.Herd, Deed.Dress, Deed.Shear, Deed.Weave, Deed.Carve, Deed.Shape, Deed.Mourn, Deed.Throw, Deed.Cook };

    /// <summary>The voice of each kind of place in a town.</summary>
    public static IReadOnlyDictionary<TownSound, Sound> Places { get; } = new Dictionary<TownSound, Sound>
    {
        [TownSound.Mill] = Sound.Millstone,
        [TownSound.Oven] = Sound.Oven,
        [TownSound.Hearth] = Sound.Hearth,
        [TownSound.Murmur] = Sound.Murmur,
        [TownSound.Market] = Sound.Market,
        [TownSound.School] = Sound.School,
        [TownSound.Town] = Sound.Town,
        [TownSound.Grain] = Sound.RipeGrain,
    };

    // The game asks for these at each picture, so nothing is made again.
    private static readonly IReadOnlyList<Cue> Hammering = [new(Sound.Hammer, new())];

    private static readonly IReadOnlyList<Cue> WithStone = [new(Sound.StoneOnTrunk, new())];

    /// <summary>The spade throws the earth to the side, and it lands as a soft weight.</summary>
    public static IReadOnlyList<Cue> InEarth { get; } = [new(Sound.SackDown, new(0.62f))];

    private static readonly Dictionary<Deed, IReadOnlyList<Cue>> InMotion = new()
    {
        [Deed.Chop] = [new(Sound.Axe, new())],
        [Deed.Dig] = [new(Sound.Pick, new())],
        [Deed.Build] = Hammering,
        [Deed.Demolish] = Hammering,

        // The blade is through the grain at 0, and the swish is strongest just before its end.
        [Deed.Harvest] = [new(Sound.Sickle, new(0, 0.28f))],

        // The hand lays what it picked into the basket.
        [Deed.Gather] = [new(Sound.BasketDown, new())],

        // The hand opens at 0, and the seeds need a moment to fall.
        [Deed.Sow] = [new(Sound.Seeds, new())],

        // The hands land on the dough. The weight of the body follows in the same sound.
        [Deed.Bake] = [new(Sound.Dough, new(0.53f))],

        // A small stone takes a chip from the wood or from the other stone.
        [Deed.MakeTool] = [new(Sound.StoneOnTrunk, new(0.53f))],
        [Deed.DrawWater] = [new(Sound.Rope, new(0.04f, Times: 2))],
    };

    private static readonly Dictionary<Deed, IReadOnlyList<Cue>> InBatch = new()
    {
        [Deed.DrawWater] = [new(Sound.Bucket, new(0.06f)), new(Sound.JarFills, new(0.8f))],
    };

    /// <summary>The sounds of the strokes. They follow the motion of the body. Without an axe, a stone hits the tree.</summary>
    public static IReadOnlyList<Cue> Strokes(Deed deed, bool hasStone = false) => hasStone && deed == Deed.Chop ? WithStone : InMotion.GetValueOrDefault(deed, []);

    /// <summary>The sounds that follow the work for one unit, and not the body: the bucket goes down, and the jar fills.</summary>
    public static IReadOnlyList<Cue> Batch(Deed deed) => InBatch.GetValueOrDefault(deed, []);

    /// <summary>The one sound of a short action, when the hands meet the thing. It is null for all other work.</summary>
    public static Sound? Touch(Deed deed, Good good, Civilization people) => deed switch
    {
        Deed.Take or Deed.Put => good == Good.None ? null : GoodLooks.Of(good, people).Down,
        Deed.Drink => Sound.SmallSplash,
        Deed.Fill => Sound.JarFills,
        Deed.Kindle or Deed.TakePoles or Deed.LetGo => Sound.LogDown,
        _ => null,
    };

    /// <summary>The sound of a step on each ground.</summary>
    public static Sound Of(Footing ground) => ground switch
    {
        Footing.Paved => Sound.StepPaved,
        Footing.Wood => Sound.StepWood,
        Footing.Snow => Sound.StepSnow,
        Footing.Water => Sound.StepWater,
        _ => Sound.Footstep,
    };
}
