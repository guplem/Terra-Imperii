namespace Terra.Play.Civilizations;

/// <summary>The names that a new imperium can have, in two parts, such as "Imperium Aurelium".</summary>
public sealed record CityBook(IReadOnlyList<string> First, IReadOnlyList<string> Second)
{
    /// <param name="city">The number that all saves of one game share, so it always has the same name.</param>
    public string Of(long city)
    {
        var number = (ulong)city;
        var first = number % (ulong)First.Count;
        var second = number / (ulong)First.Count % (ulong)Second.Count;
        return $"{First[(int)first]} {Second[(int)second]}";
    }
}
