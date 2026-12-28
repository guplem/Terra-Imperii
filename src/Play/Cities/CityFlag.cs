using Terra.Play.Civilizations;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Play.Cities;

/// <summary>
/// The flag of a city: a color, a form and a light figure. Each neighbor has another one of all three, so a player who
/// sees colors badly still knows who it is. The screen draws the same flag on the banners, the map and the panels.
/// </summary>
/// <param name="Cloth">The color.</param>
/// <param name="Border">The same color, lighter, for the line on the ground.</param>
/// <param name="Rows">The heights where a new strip of the cloth begins, from 0 at the top to 1. The figure and the form need them.</param>
/// <param name="Columns">The same along the cloth, from 0 at the pole to 1 at the end.</param>
/// <param name="Length">The part of the whole length that the cloth has at a height.</param>
/// <param name="IsLight">The figure is at this height and this part of the length.</param>
public sealed record CityFlag(
    string Cloth, string Border, IReadOnlyList<double> Rows, IReadOnlyList<double> Columns, Func<double, double> Length, Func<double, double, bool> IsLight)
{
    // Next to each other in the list are colors that look different to everybody, because the first two or three are the
    // most common in a game.
    private static readonly CityFlag[] Neighbors =
    [
        // Two tails and one stripe.
        new("2f6fb0", "58a6e8", [0, 0.38, 0.5, 0.62, 1], [0, 1], Tails, (row, _) => row is > 0.38 and < 0.62),

        // A long point with a light part at the pole.
        new("5f9a3a", "9bd36a", [0, 0.5, 1], [0, 0.3, 1], row => 1.08 - (0.98 * Math.Abs((row * 2) - 1)), (_, column) => column < 0.3),

        // A square with a cross.
        new("3d414e", "c3c8d6", [0, 0.38, 0.62, 1], [0, 0.38, 0.62, 1], _ => 0.76, (row, column) => row is > 0.38 and < 0.62 || column is > 0.38 and < 0.62),

        // A round end with two thin stripes.
        new("8a3f8f", "d08ad6", [0, 0.06, 0.18, 0.34, 0.5, 0.66, 0.82, 0.94, 1], [0, 1], Round, (row, _) => row is > 0.18 and < 0.34 or > 0.66 and < 0.82),

        // Three teeth, and the lower half is light.
        new("17a78f", "62e6cc", [0, 1 / 6.0, 1 / 3.0, 0.5, 2 / 3.0, 5 / 6.0, 1], [0, 1], Teeth, (row, _) => row > 0.5),
    ];

    /// <summary>The flag of a city that nobody of us met: gray, with no figure. It does not tell which neighbor it is.</summary>
    public static CityFlag Unknown { get; } = Ours("8d8a82");

    /// <summary>How many flags there are.</summary>
    public static int Count => Neighbors.Length;

    /// <summary>The flag of our own city, in the color of its people.</summary>
    public static CityFlag Ours(string cloth) => new(cloth, cloth, [0, 0.5, 1], [0, 1], Tails, (_, _) => false);

    /// <summary>The flag of a neighbor by its place in the list of a new game.</summary>
    public static CityFlag Of(int place) => Neighbors[place % Neighbors.Length];

    /// <summary>The place of a neighbor in the list, or -1 for the city of the player.</summary>
    public static int PlaceOf(World world, int city) => Ownership.Cities(world).ToList().IndexOf(city) - 1;

    /// <summary>The flag of a city. Our own one has the color of the panels of its people, as on the map of a new game.</summary>
    public static CityFlag Of(World world, int city) => PlaceOf(world, city) is >= 0 and var place
        ? Of(place)
        : Of(Culture.Of(world, city));

    /// <summary>The flag of a people, in the color of its panels. It says whose way a building has.</summary>
    public static CityFlag Of(Civilization people) => Ours(CivilizationKinds.Filled(people).Palette!.Band);

    private static double Tails(double row) => 1 - (0.28 * (1 - Math.Abs((row * 2) - 1)));

    private static double Round(double row) => 0.55 + (0.4 * Math.Sqrt(Math.Max(0, 1 - Math.Pow((row * 2) - 1, 2))));

    private static double Teeth(double row) => 0.72 + (0.28 * (1 - Math.Abs((row * 3 % 1 * 2) - 1)));
}
