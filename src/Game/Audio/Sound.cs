using Terra.Play.Hearing;

namespace Terra.Game.Audio;

/// <summary>
/// One sound of the game. The files are `Sounds/name.ogg`, or `name-1.ogg`, `name-2.ogg` and so on for a
/// sound with variations. `Reach` is the distance in meters at which nobody hears it.
/// The horn is not in this list, because each people has its own: `CityLook` makes it from the name in the definition.
/// `IsSmall` is for a sound that comes from everybody all the time: only a few of them play, so the work stays clear.
/// `Dip` is for a call for the player: the music goes down by so many decibels while it sounds.
/// </summary>
public sealed record Sound(string Name, string Bus = AudioBuses.Sounds, float Reach = 160, bool Loop = false, bool IsSmall = false, float Dip = 0)
{
    public static readonly Sound Achievement = new("achievement", Dip: MusicDip.Fanfare);
    public static readonly Sound BuildingPlaced = new("building-placed");
    public static readonly Sound BuildingReady = new("building-ready", Reach: 300);

    public static readonly Sound Axe = new("axe");
    public static readonly Sound StoneOnTrunk = new("stone-on-trunk", Reach: 130);
    public static readonly Sound FallingTree = new("falling-tree", Reach: 250);
    public static readonly Sound Pick = new("pick");
    public static readonly Sound Hammer = new("hammer");
    public static readonly Sound Footstep = new("footstep", Reach: 45, IsSmall: true);
    public static readonly Sound StepPaved = new("step-paved", Reach: 45, IsSmall: true);
    public static readonly Sound StepWood = new("step-wood", Reach: 45, IsSmall: true);
    public static readonly Sound StepSnow = new("step-snow", Reach: 45, IsSmall: true);

    public static readonly Sound Sickle = new("sickle", Reach: 110);
    public static readonly Sound Seeds = new("seeds", Reach: 80);
    public static readonly Sound Dough = new("dough", Reach: 85);
    public static readonly Sound Rope = new("rope", Reach: 90);
    public static readonly Sound Bucket = new("bucket", Reach: 100);
    public static readonly Sound JarFills = new("jar-fills", Reach: 85);
    public static readonly Sound LogDown = new("log-down", Reach: 120);
    public static readonly Sound StoneDown = new("stone-down", Reach: 120);
    public static readonly Sound SackDown = new("sack-down", Reach: 100);
    public static readonly Sound JarDown = new("jar-down", Reach: 100);
    public static readonly Sound BasketDown = new("basket-down", Reach: 80);
    public static readonly Sound Tool = new("tool", Reach: 90);
    public static readonly Sound Swing = new("swing", Reach: 45);
    public static readonly Sound Blow = new("blow", Reach: 110);
    public static readonly Sound ShieldBlow = new("shield-blow", Reach: 170);
    public static readonly Sound FallingWall = new("falling-wall", Reach: 250);

    public static readonly Sound Millstone = new("millstone", Reach: 120, Loop: true);
    public static readonly Sound Oven = new("oven", Reach: 95, Loop: true);
    public static readonly Sound Hearth = new("hearth", Reach: 75, Loop: true);
    public static readonly Sound Murmur = new("murmur", Reach: 85, Loop: true);
    public static readonly Sound Market = new("market", Reach: 150, Loop: true);
    public static readonly Sound School = new("school", Reach: 110, Loop: true);
    public static readonly Sound Town = new("town", Reach: 420, Loop: true);
    public static readonly Sound Baby = new("baby", Reach: 95);

    public static readonly Sound WindInTrees = new("wind-in-trees", AudioBuses.Nature, 140, Loop: true);
    public static readonly Sound River = new("river", AudioBuses.Nature, 120, Loop: true);
    public static readonly Sound Blackbird = new("blackbird", AudioBuses.Nature);
    public static readonly Sound Sparrow = new("sparrow", AudioBuses.Nature, 90);
    public static readonly Sound Dove = new("dove", AudioBuses.Nature);
    public static readonly Sound Owl = new("owl", AudioBuses.Nature);
    public static readonly Sound Gull = new("gull", AudioBuses.Nature, 200);
    public static readonly Sound Wings = new("wings", AudioBuses.Nature, 90);
    public static readonly Sound Splash = new("splash", AudioBuses.Nature, 220);
    public static readonly Sound SmallSplash = new("small-splash", AudioBuses.Nature, 80);
    public static readonly Sound Sea = new("sea", AudioBuses.Nature, 170, Loop: true);
    public static readonly Sound RipeGrain = new("ripe-grain", AudioBuses.Nature, 95, Loop: true);
    public static readonly Sound WinterWind = new("winter-wind", AudioBuses.Nature, 140, Loop: true);
    public static readonly Sound Hooves = new("hooves", AudioBuses.Nature, 120);
    public static readonly Sound Bark = new("bark", AudioBuses.Nature, 110);
    public static readonly Sound Meow = new("meow", AudioBuses.Nature, 45);
    public static readonly Sound Purr = new("purr", AudioBuses.Nature, 14);
    public static readonly Sound Crickets = new("crickets", AudioBuses.Nature, 110, Loop: true);

    /// <summary>A step in shallow water. It is small, as each other step.</summary>
    public static Sound StepWater { get; } = SmallSplash with { Reach = 45, IsSmall = true };
}
