using Terra.Play.Words;

namespace Terra.Play.Civilizations;

/// <summary>What comes after the first name of a person.</summary>
public enum NameRule : byte
{
    /// <summary>The family of the father, with the Latin endings: Livia Horatia and Marcus Horatius.</summary>
    RomanFamily,

    /// <summary>The father himself, when the game knows him: Baki, son of Qaha.</summary>
    Father,
}

/// <summary>The names of a people. The number of a person chooses one, so a person always has the same name.</summary>
public sealed record NameBook(NameRule Rule, IReadOnlyList<string> Women, IReadOnlyList<string> Men)
{
    /// <summary>For <see cref="NameRule.RomanFamily"/>: the names of the families, in the form of a woman.</summary>
    public IReadOnlyList<string> Families { get; init; } = [];

    /// <param name="texts">The words of the player.</param>
    /// <param name="person">The number of the person.</param>
    /// <param name="isWoman">Else it is a man.</param>
    /// <param name="father">The number of the father, or 0.</param>
    public string Of(Texts texts, int person, bool isWoman, int father)
    {
        var first = First(person, isWoman);
        if (Rule == NameRule.Father)
        {
            return father == 0 ? first : texts[isWoman ? "name.daughter" : "name.son", first, First(father, false)];
        }

        // A child has the name of the father, and a Roman wife keeps the name of her own family.
        var family = Families[(father == 0 ? person : father) % Families.Count];
        return $"{first} {(isWoman ? family : family[..^1] + "us")}";
    }

    /// <summary>A first name for a number, of a woman or of a man in turn.</summary>
    public string Any(int number) => number % 2 == 0 ? Women[number / 2 % Women.Count] : Men[number / 2 % Men.Count];

    /// <summary>The name that the family says. It is the start of the full name.</summary>
    public string First(int person, bool isWoman)
    {
        var names = isWoman ? Women : Men;
        return names[person * 7 % names.Count];
    }
}
