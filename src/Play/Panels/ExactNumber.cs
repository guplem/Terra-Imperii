namespace Terra.Play.Panels;

/// <summary>A number that the player writes. It is always between zero and a highest one.</summary>
public static class ExactNumber
{
    /// <summary>Only the digits, because the player can write anything.</summary>
    public static string Digits(string text) => string.Concat(text.Where(char.IsAsciiDigit));

    /// <summary>The number of this text, or null when there is none.</summary>
    public static int? Of(string text, int most) => Digits(text) is { Length: > 0 } digits ? int.TryParse(digits, out var number) ? Math.Min(number, most) : most : null;
}
