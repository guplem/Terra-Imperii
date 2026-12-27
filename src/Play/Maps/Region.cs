using System.Text.Json;

namespace Terra.Play.Maps;

/// <summary>A closed line of a coast. Its places are pairs of a longitude and a latitude, in hundredths of a degree.</summary>
/// <param name="Kind">"land", or "sea" for closed water inside a land.</param>
/// <param name="At">The places, one after the other.</param>
public sealed record Coast(string Kind, IReadOnlyList<int> At);

/// <summary>
/// A part of the Earth that people know by its form, such as the Mediterranean. `bun run maps` makes it from
/// `art/maps/regions`, and each recipe names its own. All places are in degrees.
/// </summary>
/// <param name="Name">The words `region.{Name}` tell a screen reader what it shows.</param>
/// <param name="Places">The west, east, south and north of each real place in it.</param>
/// <param name="Coasts">The largest first, so each one lies on what is around it.</param>
public sealed record Region(string Name, double West, double East, double South, double North, IReadOnlyDictionary<string, double[]> Places, IReadOnlyList<Coast> Coasts)
{
    private const string Ending = ".region";

    private static readonly Lazy<IReadOnlyList<Region>> All = new(() =>
        [.. typeof(Region).Assembly.GetManifestResourceNames().Where(name => name.EndsWith(Ending, StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(Read)]);

    /// <summary>The region of a real place. Null for a land from a number, because it is not on the Earth.</summary>
    public static Region? Of(string place) => All.Value.FirstOrDefault(region => region.Places.ContainsKey(place));

    /// <summary>The middle of a real place.</summary>
    public (double Longitude, double Latitude) MiddleOf(string place) => Places[place] is [var west, var east, var south, var north]
        ? ((west + east) / 2, (south + north) / 2)
        : throw new InvalidDataException($"{place} needs its west, east, south and north.");

    private static Region Read(string resource)
    {
        using var file = typeof(Region).Assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<Region>(file, JsonSerializerOptions.Web)!;
    }
}
