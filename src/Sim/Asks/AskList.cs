using Terra.Sim.Goods;

namespace Terra.Sim.Asks;

/// <summary>How long a place works for one line of its list.</summary>
public enum AskForm : byte
{
    /// <summary>People make so many units, and then the line goes away.</summary>
    Once,

    /// <summary>So many units always lie there. The number is the most of the shelf, and the line has none.</summary>
    Keep,

    /// <summary>People never stop, as long as the place has room.</summary>
    Always,

    /// <summary>Carriers bring so many units from other places, and then the line goes away.</summary>
    Bring,
}

/// <summary>What a line of the list waits for.</summary>
public enum AskWait : byte
{
    None,

    /// <summary>Another line goes first.</summary>
    Turn,

    /// <summary>A material for the next unit is not there.</summary>
    Materials,

    /// <summary>The place has no room for more.</summary>
    Full,

    /// <summary>No other place of the city can give the good.</summary>
    Nowhere,
}

/// <summary>One line: what the player asked a place for.</summary>
/// <param name="Good">The good.</param>
/// <param name="Form">How long it counts.</param>
/// <param name="Amount">The units that the player asked for. It is zero when the form needs none.</param>
/// <param name="Done">The units that people made or brought since then.</param>
public sealed record AskLine(Good Good, AskForm Form, int Amount, int Done)
{
    public bool IsBring => Form == AskForm.Bring;

    /// <summary>The line ends at a number.</summary>
    public bool Ends => Form is AskForm.Once or AskForm.Bring;

    /// <summary>The units until the end.</summary>
    public int Left => Ends ? Math.Max(0, Amount - Done) : int.MaxValue;
}

/// <summary>What the player asked a place for, the most important line first. A place with no list has no such component.</summary>
public sealed record AskList(AskLines Lines);

/// <summary>The lines. Two equal lists are equal, and the text of the state hash names each line.</summary>
public sealed class AskLines(IEnumerable<AskLine> items) : IEquatable<AskLines>
{
    public static AskLines None { get; } = new([]);

    // An array, because a save can keep it.
    private readonly AskLine[] _items = [.. items];

    public IReadOnlyList<AskLine> Items => _items;

    /// <summary>
    /// The list after one more wish. A good has one line for the workers and one for the carriers, so a second wish changes the
    /// line that is there, and a new number keeps what is done.
    /// </summary>
    public AskLines With(AskLine line)
    {
        var at = Array.FindIndex(_items, other => other.Good == line.Good && other.IsBring == line.IsBring);
        if (at < 0)
        {
            return new([.. _items, line with { Done = 0 }]);
        }
        AskLine[] next = [.. _items];
        next[at] = line with { Done = line.Ends && _items[at].Form == line.Form ? _items[at].Done : 0 };
        return new(next.Where(other => other.Left > 0));
    }

    public AskLines Without(Good good, bool isBring) => new(_items.Where(line => line.Good != good || line.IsBring != isBring));

    public bool Equals(AskLines? other) => other != null && _items.SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as AskLines);

    public override int GetHashCode() => _items.Aggregate(17, (all, line) => (all * 31) + ((int)line.Good * 16) + line.Amount);

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>What people make now in a place with several recipes.</summary>
/// <param name="Good">The good, or none while everything waits.</param>
/// <param name="Calls">The materials that the open lines still need. Carriers bring no more than this.</param>
public sealed record Making(Good Good, Amounts Calls);
