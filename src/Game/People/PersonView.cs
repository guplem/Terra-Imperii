using Godot;

namespace Terra.Game.People;

/// <summary>What a person does. The crowd chooses the arms for a load or a long tool by itself.</summary>
public enum Move : byte
{
    Idle,
    IdleFold,
    Walk,
    Run,
    Talk,
    Cheer,
    Sit,
    Eat,

    /// <summary>On the back. The place is the middle of the body, and the feet are to its front.</summary>
    Sleep,
    Chop,
    DigStone,

    /// <summary>With a spade, in a canal.</summary>
    Shovel,
    Hammer,
    Hoe,
    Sow,
    Harvest,

    /// <summary>Bends down, picks something by hand and lays it into the load at the hip.</summary>
    Gather,
    DrawWater,
    Knead,

    /// <summary>Lifts a load from the ground in front. Give the load from the start.</summary>
    Take,

    /// <summary>Puts a load on the ground in front. Give the load until the end.</summary>
    Put,

    /// <summary>Falls dead, and stays on the ground.</summary>
    Die,

    /// <summary>Pushes the beam of a mill, at the height of the chest.</summary>
    Grind,

    /// <summary>Walks between the two poles of a cart, with a hand at each one.</summary>
    Pull,

    /// <summary>Stands between the poles.</summary>
    HoldPoles,

    /// <summary>Walks beside an animal, with its rope in the right hand.</summary>
    Lead,

    /// <summary>Stands beside the animal with the rope.</summary>
    HoldRope,

    // --- Combat. The crowd takes the arms of a sword, a spear or a bow from the things in the hands.

    /// <summary>The stance: ready to fight. Most movements of combat begin and end in it.</summary>
    Ready,

    /// <summary>A walk in the stance, to the front. The feet follow the way over the ground.</summary>
    StepFront,
    StepBack,
    StepLeft,
    StepRight,

    /// <summary>A cut from the own right side. `AttackTimes` in the rules has the times of each attack.</summary>
    CutRight,
    CutLeft,
    CutDown,
    Thrust,

    /// <summary>The own weapon meets a shield and jumps back.</summary>
    Blocked,
    RaiseShield,
    HoldShield,
    LowerShield,

    /// <summary>A weapon meets the own shield, which is up.</summary>
    ShieldHit,

    /// <summary>A fast step. The person covers `AttackTimes.DodgeMillimetres` at an even speed.</summary>
    DodgeFront,
    DodgeBack,
    DodgeLeft,
    DodgeRight,
    LightWound,
    HeavyWound,

    /// <summary>Falls on the back, but lives.</summary>
    Fall,
    Lie,
    GetUp,

    /// <summary>Takes an arrow from the back and pulls the string.</summary>
    DrawBow,
    AimBow,
    ReleaseBow,
    Salute,

    // --- Free time.

    /// <summary>Stands with open hands to the sky.</summary>
    Pray,

    /// <summary>Bends over a table, points at a thing and thinks about it.</summary>
    Browse,

    /// <summary>On one knee, with a hand on the head of a dog that is as high as the knee of a person.</summary>
    Stroke,

    /// <summary>The same for a cat or a small dog.</summary>
    StrokeLow,

    // --- In deep water. The feet are `Swimmers.Surface` below the surface.

    /// <summary>Swims with the head over the water. A tool lies on the back.</summary>
    Swim,

    /// <summary>Stays at one place in deep water.</summary>
    Tread,

    /// <summary>Throws the tool in the right hand. It leaves the hand at the end of the action, `HuntRules.ThrowTicks`.</summary>
    Throw,
}

/// <summary>What the right hand holds.</summary>
public enum Tool : byte
{
    None,
    Axe,
    Pick,
    Hammer,
    Hoe,
    Sickle,
    Bucket,
    Bread,

    /// <summary>The rope of a well. A person who draws water gets it with no other tool.</summary>
    Rope,

    /// <summary>In the closed hand of a person who has no axe.</summary>
    Stone,
    Gladius,
    TrainingSword,
    Spear,

    /// <summary>An archer gets it with no other tool.</summary>
    Arrow,
    Spade,

    /// <summary>The first tools of the field are only of wood. The names without it have a stone edge.</summary>
    WoodHoe,
    WoodSickle,

    /// <summary>The spears of the hunt. They fly away with the throw.</summary>
    WoodSpear,
    StoneSpear,

    /// <summary>The same five tools with a head or a blade of iron.</summary>
    IronAxe,
    IronPick,
    IronSpade,
    IronHoe,
    IronSickle,

    /// <summary>The supper of a family. It stays level, and it is no load.</summary>
    Bowl,
}

/// <summary>What the left hand holds. It stays in the hand in each movement.</summary>
public enum LeftHand : byte
{
    None,
    LargeShield,
    SmallShield,
    Bow,
}

/// <summary>What the arms or the right shoulder carry.</summary>
public enum Load : byte
{
    None,
    Log,
    Sack,
    Amphora,
    Block,
    Basket,
    BreadBasket,
    BerryBasket,
    GreensBasket,
    StoneBasket,
    ClayBasket,

    /// <summary>Bricks and tiles on the arms, on a small board.</summary>
    Bricks,
    Straw,

    /// <summary>The basket of a home keeper on the way to the store.</summary>
    EmptyBasket,

    /// <summary>The same basket with bread, leaves and berries.</summary>
    HomeFood,
    HomeGrain,

    /// <summary>The same basket with firewood and food.</summary>
    HomeWood,
    MeatBasket,

    /// <summary>An animal of the hunt, over the shoulder.</summary>
    Deer,

    /// <summary>Two of them, over the arms.</summary>
    Rabbits,

    /// <summary>Over the shoulder, as a deer.</summary>
    WildPig,

    /// <summary>A long thing in the arms. The crowd does not draw it, because it moves with its own place, such as a log of a bridge.</summary>
    LongInArms,

    /// <summary>A long thing or a rope on the shoulder. The crowd does not draw it.</summary>
    LongOnShoulder,
}

/// <summary>One person at one tick of the rules.</summary>
/// <param name="Id">The same number for the same person in each tick.</param>
/// <param name="Place">Where the feet are, in metres.</param>
/// <param name="Turn">The direction in radians, around the up axis. 0 looks to +Z.</param>
/// <param name="Look">The body, the clothes and the colors.</param>
/// <param name="Move">What the person does.</param>
/// <param name="Progress">
/// How far the move is. For take, put, die and each movement of combat that does not repeat: from 0 to 1. For the others: the number of strokes, so that a hit can
/// be at the same moment as in the rules: the tool hits at each whole number. Without it, the crowd uses its own clock.
/// </param>
/// <param name="Tool">In the right hand.</param>
/// <param name="Load">In the arms or on the shoulder.</param>
/// <param name="Left">In the left hand.</param>
/// <param name="Slip">The metres that the tool goes back through the hand, along its shaft.</param>
/// <param name="Shown">Below 1, a stranger comes into sight or goes out of it.</param>
/// <param name="WetTo">The clothes are wet up to this height, in metres of the model.</param>
/// <param name="Wetness">How wet they are, from 0 to 1.</param>
/// <param name="IsToolInBelt">The load needs both hands, so the tool hangs in the belt behind the back.</param>
public readonly record struct PersonView(
    int Id,
    Vector3 Place,
    float Turn,
    Look Look,
    Move Move,
    float? Progress = null,
    Tool Tool = Tool.None,
    Load Load = Load.None,
    LeftHand Left = LeftHand.None,
    float Slip = 0,
    float Shown = 1,
    float WetTo = 0,
    float Wetness = 0,
    bool IsToolInBelt = false)
{
    /// <summary>The hands work at one place before the body.</summary>
    public bool IsAtWork => Move is Move.Chop or Move.DigStone or Move.Shovel or Move.Hammer or Move.Hoe or Move.Sow
        or Move.Harvest or Move.Gather or Move.DrawWater or Move.Knead or Move.Grind;
}
