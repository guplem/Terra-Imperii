using Terra.Sim.Goods;

namespace Terra.Play.Build;

/// <summary>What a row of the card says. The rows stand in this order.</summary>
public enum CardPart : byte
{
    Needs,

    /// <summary>The whole work to build it.</summary>
    Build,

    /// <summary>The goods or the lessons that its people make.</summary>
    Makes,

    /// <summary>What it gives with no work, such as beds, room or mood.</summary>
    Gives,

    /// <summary>The people who work there.</summary>
    Work,

    /// <summary>The people who use it and do not work there, such as pupils.</summary>
    Use,

    Where,

    /// <summary>What it does better than the simpler building of the same role.</summary>
    Better,
}

/// <summary>The drawn sign before some words of the card. A good has its picture and not one of these.</summary>
public enum CardSign : byte
{
    None,
    Hammer,
    Coin,
    Person,
    People,
    Bed,
    Mood,
    Knowledge,

    // Only on the buttons of the menu, for what a building with no good gives.
    Store,
    Road,
    Bridge,
    Canal,
    Animals,
    Deal,
}

/// <summary>A few words of the card with the sign before them.</summary>
/// <param name="Text">Such as "2 wood" or "up to 8 pupils".</param>
public sealed record CardItem(string Text)
{
    /// <summary>The good of the picture, or none.</summary>
    public Good Good { get; init; }

    public CardSign Sign { get; init; }

    /// <summary>The city has not enough of it. The screen shows a warning sign too.</summary>
    public bool IsMissing { get; init; }
}

/// <summary>One row of the card: a simple word, and what it says.</summary>
/// <param name="Part">What the row is about.</param>
/// <param name="Title">The word before the row, such as "Needs".</param>
/// <param name="Items">What it says. A row with nothing to say does not exist.</param>
public sealed record CardRow(CardPart Part, string Title, IReadOnlyList<CardItem> Items)
{
    /// <summary>The row as a sentence, for who cannot see it.</summary>
    public string Name => $"{Title}: {string.Join(", ", Items.Select(item => item.Text))}";

    /// <summary>Two rows with the same items are equal, so the screen draws the card again only after a change.</summary>
    public bool Equals(CardRow? other) => other is not null && Part == other.Part && Title == other.Title && Items.SequenceEqual(other.Items);

    public override int GetHashCode() => HashCode.Combine(Part, Title, Items.Count);
}

/// <summary>What the player reads about a building before the click.</summary>
/// <param name="Name">The name of the building.</param>
/// <param name="Block">Why nobody can build it now, or nothing. It stands directly below the name.</param>
/// <param name="About">What it is for, in a few words.</param>
/// <param name="Rows">The facts from the rules.</param>
/// <param name="Note">What happens after the click, or nothing.</param>
public sealed record BuildingCard(string Name, string Block, string About, IReadOnlyList<CardRow> Rows, string Note)
{
    /// <summary>The city must learn something first. It has the same sign as the button.</summary>
    public bool IsLocked { get; init; }

    /// <summary>How many of them the city has, such as "You have 3", or nothing. It stands at the top right.</summary>
    public string Have { get; init; } = "";

    public bool Equals(BuildingCard? other) =>
        other is not null && (Name, Have, Block, About, Note, IsLocked) == (other.Name, other.Have, other.Block, other.About, other.Note, other.IsLocked) && Rows.SequenceEqual(other.Rows);

    public override int GetHashCode() => HashCode.Combine(Name, Block, About, Rows.Count, Note);
}
