using Terra.Play.Panels;
using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>One good in one place, as a bar. A full bar means that the goal is there.</summary>
/// <param name="Good">The good.</param>
/// <param name="Name">Its name, for a tip and for who cannot see the picture.</param>
/// <param name="Held">What is there.</param>
/// <param name="Goal">What the player or the city wants to have. It is zero when nobody works for this good here.</param>
/// <param name="Room">What fits, so it is the largest goal.</param>
public sealed record ShelfRow(Good Good, string Name, int Held, int Goal, int Room)
{
    /// <summary>What counts for the goal. For a tool and an arm, it is more than what lies there.</summary>
    public int Ready { get; init; } = Held;

    /// <summary>What people bring here now.</summary>
    public int Coming { get; init; }

    /// <summary>The work of the place makes it, and nobody brings it.</summary>
    public bool IsMade { get; init; }

    /// <summary>The goal of the player, and not of the city.</summary>
    public bool IsOwn { get; init; }

    /// <summary>The player wants none of it here. Without a goal, the good still comes in.</summary>
    public bool IsNone { get; init; }

    /// <summary>The player can choose the goal.</summary>
    public bool CanChoose { get; init; }

    /// <summary>The goal moves in steps of so many units.</summary>
    public int Step { get; init; } = 1;

    /// <summary>A workshop always gets so many, for one piece of work.</summary>
    public int Floor { get; init; }

    /// <summary>The goal or the next piece of work waits for it, and nobody can get it.</summary>
    public bool IsMissing { get; init; }

    /// <summary>The good is in use here. The others wait behind the arrow of the panel.</summary>
    public bool IsUsed { get; init; } = true;

    /// <summary>The number beside the bar: "38/60", or only what is there when nobody works for it.</summary>
    public string Count { get; init; } = "";

    /// <summary>What happens now, in few words: "Here: 38, on the way: 6".</summary>
    public string State { get; init; } = "";

    /// <summary>What the goal means, in one sentence.</summary>
    public string Rule { get; init; } = "";

    /// <summary>What the player must know about the goal, such as that the homes always get their wood.</summary>
    public string Note { get; init; } = "";

    /// <summary>More parts of a bar than this are hard to count.</summary>
    private const int MostParts = 5;

    /// <summary>The bar. With no goal, it says how full the place is.</summary>
    public MeterState Meter => new(Goal > 0 ? Ready : Held, Goal > 0 ? Goal : Math.Max(Room, Held), IsShort: IsMissing, Words: Count, Coming: Goal > 0 ? Coming : 0, HasParts: Goal is > 1 and <= MostParts);
}
