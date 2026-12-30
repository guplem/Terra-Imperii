using System.Globalization;
using System.Text;

namespace Terra.Sim.Saves;

/// <summary>A name that a person wrote. It can come from another computer, and each screen shows it.</summary>
public static class CleanName
{
    private const int MostBytesOfLetter = 4;

    /// <summary>The name with normal letters only, or an empty text when nothing good is left.</summary>
    public static string Of(string? name, int mostLetters)
    {
        var text = new StringBuilder();
        foreach (var rune in (name ?? "").EnumerateRunes())
        {
            var isGood = Rune.IsLetterOrDigit(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark || "-_'’.".Contains((char)Math.Min(rune.Value, char.MaxValue));
            text.Append(isGood ? rune.ToString() : " ");
        }
        var words = string.Join(' ', text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var letters = new StringInfo(words);
        var short_ = letters.LengthInTextElements > mostLetters ? letters.SubstringByTextElements(0, mostLetters).Trim() : words;

        // One letter can carry very many marks, and they would cover the screen.
        return Encoding.UTF8.GetByteCount(short_) > mostLetters * MostBytesOfLetter ? "" : short_;
    }
}
