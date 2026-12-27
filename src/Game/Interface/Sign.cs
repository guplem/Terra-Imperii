namespace Terra.Game.Interface;

/// <summary>The small drawings of <see cref="Glyph"/>.</summary>
internal enum Sign
{
    None,
    Pause,
    Slow,
    Middle,
    Fast,
    Person,

    /// <summary>Two people beside each other: who uses a place and does not work there.</summary>
    People,
    Free,
    Idle,
    Build,
    Close,
    GiveWork,
    LeaveJob,

    /// <summary>An anchor: the person stays in this job, or the people always make this good.</summary>
    Always,

    /// <summary>The anchor with a cut: the person can change the job.</summary>
    NotAlways,

    /// <summary>A closed lock: this is not possible yet.</summary>
    Lock,
    PutDown,
    ShowWorkers,
    BuildAnother,
    CancelSite,

    /// <summary>An arrow up to a line: this site before all others.</summary>
    First,
    Replace,
    Demolish,
    KeepBuilding,
    ChangeEffort,
    /// <summary>A signpost: the camera goes there.</summary>
    Center,

    /// <summary>An eye: the camera stays with somebody.</summary>
    Follow,

    /// <summary>A person who walks with a standard: the player leads this body.</summary>
    TakeControl,
    Remember,
    Warning,
    Done,

    /// <summary>A danger. Its shape differs from a warning too, for a player who does not see the red.</summary>
    Danger,
    News,
    Food,
    Water,
    Sleep,
    Warmth,
    Bed,
    Happy,
    Calm,
    Sad,
    Up,
    Down,

    /// <summary>The flag on the seal of our city.</summary>
    Pennant,
    Trust,
    Fear,
    Trade,
    Grievances,

    /// <summary>A line that goes up and down.</summary>
    Chart,
    Left,
    Right,

    /// <summary>An arrow with its shaft: this becomes that.</summary>
    Into,
    More,
    Less,

    /// <summary>One more of the same, such as another neighbor.</summary>
    Plus,

    /// <summary>What a land has: grain, a tree and rock. The river is the sign of the water.</summary>
    Fields,
    Woods,
    Rock,

    /// <summary>What a building gives, when it makes no good: room, or a way for people, water or animals.</summary>
    Store,
    Road,
    Bridge,
    Canal,
    Animals,

    /// <summary>A house alone: the buildings that each city needs first.</summary>
    Home,

    /// <summary>Two feet: people only go there.</summary>
    Feet,

    // Of a fight.
    Attack,
    Hold,

    /// <summary>Three lines of wind.</summary>
    Breath,

    /// <summary>A scroll that is half open.</summary>
    Knowledge,

    /// <summary>A star for a wish: the next one of the people, or the next lesson of the school.</summary>
    Wish,

    /// <summary>Money: the chest, a purse, a pay or the coins of a price.</summary>
    Coin,

    /// <summary>Grapes: a feast of the city.</summary>
    Feast,

    /// <summary>A pin that keeps a good in the top bar.</summary>
    Pin,
}
