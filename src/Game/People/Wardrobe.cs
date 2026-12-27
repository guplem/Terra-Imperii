using Godot;
using Terra.Play.Civilizations;
using static Terra.Game.People.LookParts;

namespace Terra.Game.People;

/// <summary>
/// The colors and the clothes of one people, as data. Each person takes one thing of each list, by the number of the
/// person. A thing that is more common is in the list more than once.
/// </summary>
internal sealed record Wardrobe(Clothes Clothes)
{
    public required Color[] Skins { get; init; }

    /// <summary>From dark to light. A person with dark skin takes one of the first two.</summary>
    public required Color[] Hairs { get; init; }

    /// <summary>The cloth of men and boys.</summary>
    public required Color[] Men { get; init; }

    /// <summary>The cloth of women and girls.</summary>
    public required Color[] Women { get; init; }

    public required Color[] Trims { get; init; }

    /// <summary>A veil or the cloth of the hair. In white it looks like the hair of an old person, and in brown like hair.</summary>
    public Color[] HeadCloths { get; init; } = [];

    /// <summary>For each figure, lists of which a person takes one thing each.</summary>
    public required IReadOnlyDictionary<Figure, Wear[][]> Wears { get; init; }

    public Look Of(int id, bool male, int age, Livery? livery)
    {
        var random = new Dice(id);
        var figure = FigureOf(male, age);
        var skin = random.Pick(Skins);
        var hair = random.Pick(IsOld(age) ? Greys : skin.Luminance < 0.42f ? Hairs[..2] : Hairs);
        var wear = Wears[figure].Aggregate(Wear.None, (all, list) => all | random.Pick(list));
        var trims = (wear & (Wear.Veil | Wear.HairCloth)) != 0 ? livery?.HeadCloths ?? HeadCloths : livery?.Trims ?? Trims;
        var cloth = Vary(random.Pick(livery?.Cloth ?? (male ? Men : Women)), ref random);
        var trim = Vary(random.Pick(trims), ref random);
        if (Mathf.Abs(trim.Luminance - cloth.Luminance) < 0.10f)
        {
            // The border must show.
            trim = trims.MaxBy(color => Mathf.Abs(color.Luminance - cloth.Luminance));
        }
        return new Look(figure, wear, Vary(skin, ref random, 0.03f), hair, cloth, trim, HeightOf(figure, age) * random.Between(0.955f, 1.045f), random.Between(0.93f, 1.08f)) { Clothes = Clothes };
    }
}
