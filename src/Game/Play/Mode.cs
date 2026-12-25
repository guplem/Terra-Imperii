namespace Terra.Game.Play;

/// <summary>What the next click does.</summary>
internal enum Mode
{
    Normal,

    /// <summary>The menu of buildings is open, and its letters choose a building.</summary>
    Menu,

    /// <summary>The pointer holds a building.</summary>
    Placing,

    /// <summary>The pointer looks for a work for the selected people.</summary>
    GivingWork,

    /// <summary>The next click says whom to attack, or which place to take.</summary>
    Attacking,

    /// <summary>The next click says where people bring what the player chose in the list.</summary>
    Bringing,

    /// <summary>The menu chooses the new type of the selected buildings.</summary>
    Replacing,

    /// <summary>The player is one of the people. See <see cref="DirectControl"/>.</summary>
    Leading,
}
