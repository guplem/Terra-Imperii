using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Build;

// The row "Advantage" of the card: what a later building gives more than the simple one of the same role.
public sealed class AdvantageTests
{
    private const int MostWords = 8;

    private static readonly Dictionary<string, Texts> Languages = new() { ["en"] = Texts.Load("en"), ["es"] = Texts.Load("es") };

    // All pairs of all peoples. A new one needs its two sentences here, so that somebody reads them.
    private static readonly (Civilization People, BuildingType Later, string English, string Spanish)[] Rows =
    [
        (Civilization.Rome, BuildingType.TimberHouse, "8 more mood and 1 more bed | than the hut", "8 de ánimo más y 1 cama más | que la cabaña"),
        (Civilization.Rome, BuildingType.BrickHouse, "12 more mood and 2 more beds | than the timber house", "12 de ánimo más y 2 camas más | que la casa de madera"),
        (Civilization.Rome, BuildingType.Store, "room for 50 more of most goods | than the shelter", "sitio para 50 más de casi todo | que el cobertizo"),
        (Civilization.Rome, BuildingType.WoodCamp, "room for 1 more woodcutter | than the chopping place", "sitio para 1 leñador más | que el puesto de leña"),
        (Civilization.Rome, BuildingType.Farm, "up to 40 more sacks each harvest | than the small\u00a0field", "hasta 40 sacos más por cosecha | que el campo\u00a0pequeño"),
        (Civilization.Rome, BuildingType.Well, "160% more water | than the dug well", "160 % más de agua | que el pozo excavado"),
        (Civilization.Rome, BuildingType.TimberTemple, "up to +5 mood and 3 more visitors | than the shrine", "hasta +5 de ánimo y 3 visitantes más | que el santuario"),
        (Civilization.Rome, BuildingType.Temple, "up to +5 mood and 4 more visitors | than the timber temple", "hasta +5 de ánimo y 4 visitantes más | que el templo de madera"),
        (Civilization.Rome, BuildingType.Bakery, "burns half as much wood | as the clay oven", "gasta la mitad de leña | que el horno de barro"),
        (Civilization.Rome, BuildingType.StoneBridge, "carts can cross it, unlike | the wooden bridge", "pasan carros, y por | el puente de madera | no"),
        (Civilization.Rome, BuildingType.TrainingGround, "better weapons | than the training clearing", "mejores armas | que el claro de entrenamiento"),
        (Civilization.Rome, BuildingType.Warehouse, "room for 60 more of most goods | than the store", "sitio para 60 más de casi todo | que el almacén"),
        (Civilization.Rome, BuildingType.EstateFarm, "up to 40 more sacks each harvest | than the farm", "hasta 40 sacos más por cosecha | que la granja"),
        (Civilization.Rome, BuildingType.Smithy, "faster tools | than the tool bench", "herramientas más rápidas | que el banco de herramientas"),
        (Civilization.Egypt, BuildingType.TrainingGround, "better weapons | than the training clearing", "mejores armas | que el claro de entrenamiento"),
        (Civilization.Egypt, BuildingType.BrickHouse, "20 more mood and 1 more bed | than the house", "20 de ánimo más y 1 cama más | que la casa"),
    ];

    public static TheoryData<Civilization, BuildingType> Later()
    {
        TheoryData<Civilization, BuildingType> all = [];
        foreach (var civilization in Enum.GetValues<Civilization>())
        {
            var people = PeopleKinds.Of(civilization);
            foreach (var type in people.Buildings.Where(type => people.Alike(type).First() != type && people.Of(people.Alike(type).First()).Stage < people.Of(type).Stage))
            {
                all.Add(civilization, type);
            }
        }
        return all;
    }

    private static string? Row(Civilization people, BuildingType type, string language)
    {
        var town = new SmallTown();
        Culture.Settle(town.World, people);
        return BuildingCards.Of(town.World, Languages[language].In(people), new(type)).Rows.SingleOrDefault(row => row.Part == CardPart.Better)?.Items.Single().Text;
    }

    [Theory]
    [MemberData(nameof(Later))]
    public void Each_later_building_says_its_advantage_in_at_most_eight_words(Civilization people, BuildingType type)
    {
        var row = Assert.Single(Rows, row => row.People == people && row.Later == type);
        foreach (var (language, sentence) in new[] { ("en", row.English), ("es", row.Spanish) })
        {
            Assert.Equal(sentence.Replace(" | ", " ", StringComparison.Ordinal), Row(people, type, language));
            // The name of the other building does not count.
            Assert.InRange(sentence.Split(" | ").Where((_, part) => part != 1).Sum(part => part.Split(' ', '\u00a0').Length), 1, MostWords);
        }
    }
}
