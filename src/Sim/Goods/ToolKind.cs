namespace Terra.Sim.Goods;

/// <summary>The work that a tool is for. An axe breaks no stone, whatever it is made of.</summary>
public enum ToolUse : byte
{
    None,

    /// <summary>It cuts trees.</summary>
    Axe,

    /// <summary>It breaks rock.</summary>
    Pick,

    /// <summary>It moves earth.</summary>
    Spade,

    /// <summary>A hoe and a sickle in one bundle, so nobody walks for another tool in each season.</summary>
    Field,

    /// <summary>It flies at wild animals.</summary>
    Spear,
}

/// <summary>What a tool does. A tool of a new material is one more good with such a row.</summary>
/// <param name="use">The work that it is for.</param>
/// <param name="from">People make it from one unit of this good. The handle is a branch, and branches lie everywhere.</param>
/// <param name="speed">In percent of the normal work. Bare hands have <see cref="BareHands"/>.</param>
/// <param name="days">It breaks after so many days of work.</param>
public sealed class ToolKind(ToolUse use, Good from, int speed, int days)
{
    /// <summary>In percent of the normal work.</summary>
    public const int BareHands = 40;

    public ToolUse Use => use;

    public Good From => from;

    public int Speed => speed;

    public int Days => days;

    /// <summary>It also takes one unit of this good. Without one, the handle is a branch from the ground.</summary>
    public Good Handle { get; init; }

    /// <summary>What goes into one tool.</summary>
    public Amounts Materials => Handle == Good.None ? Amounts.Of((From, 1)) : Amounts.Of((From, 1), (Handle, 1));

    /// <summary>Any adult makes it alone from what is in the hands. A finer tool needs a bench.</summary>
    public bool IsByHand { get; init; } = true;

    /// <summary>For a spear: so many of a hundred throws hit, from the hand of a beginner.</summary>
    public int Hits { get; init; }
}
