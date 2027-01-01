using System.Globalization;

namespace Terra.Play.Setup;

/// <summary>
/// The code of a random map: the number that decides all of it. Nobody has to know it. It is for a player who shares a good
/// map, or who reports a fault.
/// </summary>
public static class MapCode
{
    public const int Codes = 9_999;

    public static string Digits(string written) => string.Concat(written.Where(char.IsAsciiDigit));

    public static ulong Of(string code, ulong empty) => ulong.TryParse(code, CultureInfo.InvariantCulture, out var map) ? map : empty;

    /// <summary>A code from 1 to <paramref name="codes"/> that is not the one of now.</summary>
    public static ulong Other(ulong now, Random chance, int codes = Codes)
    {
        var isAmong = now >= 1 && now <= (ulong)codes;
        var other = (ulong)chance.Next(1, isAmong ? codes : codes + 1);
        return isAmong && other >= now ? other + 1 : other;
    }
}
