using Terra.Play.Words;
using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>A picture of a good with its number.</summary>
/// <param name="Good">The good of the picture.</param>
/// <param name="Name">The name of the good, for a tip.</param>
/// <param name="Number">Such as "3", or "2 of 8" when a limit counts. It is empty when only the good itself matters.</param>
/// <param name="IsMissing">It is not enough. The screen shows a warning sign, so the color is not the only sign.</param>
public sealed record GoodSign(Good Good, string Name, string Number, bool IsMissing = false)
{
    /// <summary>What a tip says about this good, such as where the rest is.</summary>
    public string More { get; init; } = "";

    /// <summary>Not to take now, so the screen shows it pale.</summary>
    public bool IsPale { get; init; }
}

/// <summary>One line of signs. All panels, tips and messages show goods with it.</summary>
/// <param name="Title">One word before the signs, such as "Needs", or nothing.</param>
/// <param name="Signs">The goods.</param>
public sealed record GoodLine(string Title, IReadOnlyList<GoodSign> Signs)
{
    private readonly string? _name;

    /// <summary>What comes out of the first goods, behind an arrow.</summary>
    public IReadOnlyList<GoodSign> Into { get; init; } = [];

    /// <summary>The words are the result, so they stand behind an arrow.</summary>
    public bool MakesWords { get; init; }

    /// <summary>What is no good, such as "1 lesson". It ends the line.</summary>
    public string Words { get; init; } = "";

    /// <summary>The work of people, such as "about 3 h of work". It stands behind the goods, with a hammer.</summary>
    public string Work { get; init; } = "";

    /// <summary>What the work costs, such as "60". It stands behind the work, with a coin. It is empty in a city without coins.</summary>
    public string Coins { get; init; } = "";

    /// <summary>The same coins in words, for a tip.</summary>
    public string CoinsMore { get; init; } = "";

    /// <summary>What a tip says about the work: its parts.</summary>
    public string WorkMore { get; init; } = "";

    /// <summary>Low or bad gives the words a color.</summary>
    public Level Level { get; init; }

    /// <summary>The line as a sentence, for who cannot see the pictures.</summary>
    public string Name
    {
        get => _name ?? $"{(Title.Length > 0 ? $"{Title}: " : "")}{string.Join(", ", Signs.Concat(Into).Select(sign => $"{sign.Name} {sign.Number}".TrimEnd()).Concat(new[] { Words, Work, CoinsMore }.Where(text => text.Length > 0)))}";
        init => _name = value;
    }

    /// <summary>The same line with the coins of a site, as a number and as words.</summary>
    internal GoodLine With((string Number, string Words) coins) => this with { Coins = coins.Number, CoinsMore = coins.Words };

    /// <summary>Two lines with the same signs are equal, so the screen draws a line again only after a change.</summary>
    public bool Equals(GoodLine? other) => other is not null && Title == other.Title && Words == other.Words && MakesWords == other.MakesWords && Level == other.Level && Work == other.Work && Coins == other.Coins && CoinsMore == other.CoinsMore && WorkMore == other.WorkMore && Name == other.Name
        && Signs.SequenceEqual(other.Signs) && Into.SequenceEqual(other.Into);

    public override int GetHashCode() => HashCode.Combine(Title, Words, Signs.Count, Into.Count);
}
