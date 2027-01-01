namespace Terra.Sim.Knowledge;

/// <summary>
/// One piece of knowledge. The saves keep the name, so it never changes. <see cref="PieceKinds"/> says what
/// a piece gives, and the book of each people says how it learns the piece.
/// </summary>
public enum Piece : byte
{
    None,

    // Earth
    SeedRows,
    Sickle,
    Plough,
    ThreshingFloor,
    Calendar,

    // Stone
    Wedges,
    Mortar,
    Bricks,
    Arch,
    Crane,

    // Hands
    AxeHeads,
    FrameSaw,
    DomeOven,
    Millstones,
    WaterWheel,
    WellPulley,

    // People
    Writing,
    Weights,
    Accounts,
    Herbs,

    // From Egypt
    Shaduf,
    WalledGarden,
    GreatStoneTemples,
    PapyrusSheets,

    /// <summary>Hands: how a beam holds the next one with a joint of wood.</summary>
    Carpentry,

    /// <summary>Hands: how a hot fire makes metal from red rock.</summary>
    Smelting,
}

/// <summary>The four families of the knowledge.</summary>
public enum Realm : byte
{
    Earth,
    Stone,
    Hands,
    People,
}

/// <summary>How a piece came to the city.</summary>
public enum Way : byte
{
    /// <summary>The city knew it before anybody counted: the start of a neighbor, or an old save.</summary>
    Old,

    /// <summary>The last step was a lesson of the school.</summary>
    School,

    /// <summary>The last step was the work of somebody. With no finder, all the people did it before a stage opened.</summary>
    Practice,

    /// <summary>A teacher of a neighbor came for a deal. That person is the finder.</summary>
    Lesson,
}

/// <summary>The number of the rules that a piece makes better.</summary>
public enum Gain : byte
{
    None,
    Sowing,
    Harvest,
    Chopping,
    Digging,
    Building,
    Grinding,
    Water,

    /// <summary>The loaves of one batch.</summary>
    Bread,

    /// <summary>The units of each good in a store.</summary>
    Shelves,

    /// <summary>The sacks that a farm keeps.</summary>
    Barn,

    /// <summary>The age from which people can die of old age.</summary>
    LongLife,
    Lessons,

    /// <summary>The days of work until a hoe or a sickle breaks.</summary>
    FieldToolLife,

    /// <summary>The same for an axe, a pick and a spade.</summary>
    ToolLife,
}
