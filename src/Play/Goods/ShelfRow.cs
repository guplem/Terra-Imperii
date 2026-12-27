using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>One good in one place, as a bar: what is there, the least and the most.</summary>
/// <param name="Good">The good.</param>
/// <param name="Name">Its name, for a tip and for who cannot see the picture.</param>
/// <param name="Held">What is there.</param>
/// <param name="Least">Below it, somebody brings more. It is zero when nobody brings it on purpose.</param>
/// <param name="Most">The place takes no more.</param>
/// <param name="Room">What fits, so it is the whole bar.</param>
public sealed record ShelfRow(Good Good, string Name, int Held, int Least, int Most, int Room)
{
    /// <summary>The work of the place makes it, so it stands behind the arrow.</summary>
    public bool IsMade { get; init; }

    /// <summary>The numbers of the player, and not of the city.</summary>
    public bool IsOwn { get; init; }

    /// <summary>The player can fix the numbers.</summary>
    public bool CanChoose { get; init; }

    /// <summary>Nobody brings what a workshop makes itself, so only the most counts.</summary>
    public bool HasLeast { get; init; } = true;

    /// <summary>The mark moves in steps of so many units.</summary>
    public int Step { get; init; } = 1;

    /// <summary>A workshop always gets so many, for one piece of work.</summary>
    public int Floor { get; init; }

    /// <summary>It is too little for the next piece of work.</summary>
    public bool IsMissing { get; init; }

    /// <summary>The good is in use here. The others wait behind the arrow of the panel.</summary>
    public bool IsUsed { get; init; } = true;

    /// <summary>The numbers in words, such as "Below 40, people bring more. It takes no more than 80."</summary>
    public string Rule { get; init; } = "";

    /// <summary>What the player must know about these numbers, such as that the homes always get their wood.</summary>
    public string Note { get; init; } = "";
}
