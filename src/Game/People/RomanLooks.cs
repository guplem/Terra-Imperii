using Godot;
using static Terra.Game.People.LookParts;

namespace Terra.Game.People;

/// <summary>Makes the look of a common Roman from the number, the sex and the age. The same input gives the same look.</summary>
public static class RomanLooks
{
    private static readonly Color[] Skins = Colors("E4B48F", "DCA782", "D9A07A", "CE9169", "BC7F58", "A06A48", "7F5238");
    private static readonly Color[] Hairs = Colors("2E211B", "3E2A1E", "523524", "6A4526", "7C5634", "96724C", "3A2620", "2A2220");

    // Wool without dye is the most common, so its colors are in the list more than once.
    private static readonly Color[] Tunics = Colors("E9DCC0", "E0D0AE", "D3BE97", "C9AF83", "E6D7B8", "B95540", "A9674A", "C98A4B", "8C9C6B", "7C9691", "7A93A3", "B7A58C", "8E7358");
    private static readonly Color[] Dresses = Colors("E9DCC0", "E0D0AE", "C96A52", "B95540", "D9A24A", "E2B95F", "8CA594", "749698", "7A93A3", "937A90", "B98E95", "9DAA6E", "D8C39C");
    private static readonly Color[] Trims = Colors("B0503A", "8F4133", "EAD9B4", "5E7F8C", "7A8A55", "C99A45", "7D4A5E", "F0E4CA");

    /// <param name="id">The number of the person.</param>
    /// <param name="male">Man or woman.</param>
    /// <param name="age">In years.</param>
    /// <param name="livery">The colors of a neighbor, or null for one of ours.</param>
    public static Look Of(int id, bool male, int age, Livery? livery = null)
    {
        var random = new Dice(id);
        var figure = FigureOf(male, age);
        var skin = random.Pick(Skins);

        // Dark skin goes with dark hair in most people.
        var hair = IsOld(age) ? random.Pick(Greys) : skin.Luminance < 0.42f ? Hairs[random.Below(2)] : random.Pick(Hairs);
        var cloth = Vary(random.Pick(livery?.Cloth ?? (male ? Tunics : Dresses)), ref random);
        var trim = Vary(random.Pick(livery?.Trims ?? Trims), ref random);
        if (Mathf.Abs(trim.Luminance - cloth.Luminance) < 0.08f)
        {
            trim = (livery, cloth.Luminance > 0.5f) switch
            {
                ({ } other, true) => other.Trims[1],
                ({ } other, false) => other.Trims[0],
                (_, true) => Trims[1],
                _ => Trims[2],
            };
        }
        var wear = WearOf(figure, ref random);
        if (livery is not null && wear.HasFlag(Wear.Veil))
        {
            // A dark veil looks like blue hair.
            trim = livery.Trims[0];
        }
        return new Look(figure, wear, Vary(skin, ref random, 0.03f), hair, cloth, trim, HeightOf(figure, age) * random.Between(0.955f, 1.045f), random.Between(0.93f, 1.10f));
    }

    private static Wear WearOf(Figure figure, ref Dice random)
    {
        var wear = figure switch
        {
            Figure.Man => random.Below(10) switch { < 5 => Wear.Cropped, < 9 => Wear.Curly, _ => Wear.Bald },
            Figure.Woman => random.Below(10) switch { < 4 => Wear.Bun, < 6 => Wear.HighBun, < 8 => Wear.Braid, _ => Wear.Veil },
            Figure.Boy => random.Below(2) == 0 ? Wear.Cropped : Wear.Curly,
            Figure.Girl => random.Below(3) switch { 0 => Wear.Pigtails, 1 => Wear.Bob, _ => Wear.Braid },
            Figure.OldMan => random.Below(3) == 0 ? Wear.Cropped : Wear.Bald,
            _ => random.Below(3) == 0 ? Wear.Veil : Wear.Bun,
        };
        wear |= figure switch
        {
            Figure.Man => (random.Below(3) == 0 ? Wear.Beard : 0) | (random.Below(8) switch { 0 => Wear.Cloak, 1 => Wear.Apron, _ => 0 }),
            Figure.Woman => random.Below(6) switch { 0 => Wear.Shawl, 1 => Wear.Apron, _ => 0 },
            Figure.OldMan => (random.Below(3) switch { 0 => Wear.Beard, 1 => Wear.LongBeard, _ => 0 }) | (random.Below(2) == 0 ? Wear.Drape : 0),
            Figure.OldWoman => random.Below(3) switch { 0 => Wear.Shawl, 1 => Wear.Apron, _ => 0 },
            _ => 0,
        };
        return wear;
    }
}
