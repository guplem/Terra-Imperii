using Terra.Play.Cities;
using Terra.Play.Civilizations;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Civilizations;

public sealed class CivilizationKindTests
{
    private static readonly Texts English = Texts.Load("en");

    public static TheoryData<Civilization> All => [.. Enum.GetValues<Civilization>()];

    // The list of the work that waits. When you fill a gap, take its line away. When a civilization has none, a player can
    // choose it.
    [Theory]
    [MemberData(nameof(All))]
    public void Each_gap_of_each_civilization_has_a_name_here(Civilization civilization)
    {
        string[] gaps = civilization switch
        {
            Civilization.Rome => [],
            Civilization.Egypt =>
            [
                "model.WoodCamp", "model.Quarry", "model.Farm", "model.Mill", "model.School", "model.TrainingGround", "model.Sheepfold", "model.Weaver", "model.ToolBench", "model.Stable", "model.TrainingClearing", "model.Square",
                "cities", "palette", "frame", "horn",
                "good.Papyrus", "good.Linen",
                "knowledge.FinestLinen",
            ],
            _ => throw new NotSupportedException($"Write the gaps of {civilization} here."),
        };
        Assert.Equal(gaps, CivilizationKinds.Gaps(civilization));
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_page_of_a_new_city_has_a_word_for_each_civilization(Civilization civilization)
    {
        Assert.All(Texts.Languages, language => Assert.True(Texts.Load(language).Has($"civilization.{civilization}"), language));
    }

    [Fact]
    public void The_words_of_each_people_are_in_its_own_file()
    {
        foreach (var language in Texts.Languages)
        {
            Assert.Equal(Enum.GetValues<Civilization>().Select(civilization => $"{language}/{Lower(civilization)}.json").Order(), Texts.PeopleFiles(language));
            Assert.DoesNotContain(Texts.Read($"{language}.json")!.Keys, key => key.Contains('@', StringComparison.Ordinal) || key.StartsWith("civilization.", StringComparison.Ordinal) || key.StartsWith("learned.", StringComparison.Ordinal));
            foreach (var civilization in Enum.GetValues<Civilization>())
            {
                // A word of its own is for all cities, such as its name. A word that changes another one ends with its name.
                var keys = Texts.Read($"{language}/{Lower(civilization)}.json")!.Keys;
                Assert.Contains($"civilization.{civilization}", keys);
                Assert.All(keys.Where(key => key.StartsWith("learned.", StringComparison.Ordinal)), key => Assert.StartsWith($"learned.{civilization}.", key, StringComparison.Ordinal));
                var ends = keys.Where(key => key.Contains('@', StringComparison.Ordinal)).ToArray();
                Assert.All(ends, key => Assert.EndsWith($"@{civilization}", key, StringComparison.Ordinal));
                Assert.All(ends, key => Assert.True(English.Has(key[..key.IndexOf('@', StringComparison.Ordinal)]), $"{key} changes no word."));
            }
        }
        static string Lower(Civilization civilization) => civilization.ToString().ToLowerInvariant();
    }

    [Fact]
    public void A_player_can_choose_only_a_civilization_with_no_gap() =>
        Assert.Equal(Enum.GetValues<Civilization>().Where(civilization => CivilizationKinds.Gaps(civilization).Count == 0), CivilizationKinds.Offered);

    [Fact]
    public void A_neighbor_has_another_civilization_when_there_is_one()
    {
        Assert.Equal(Civilization.Rome, CivilizationKinds.NeighborOf([Civilization.Rome], [Civilization.Rome], 5));
        Assert.Equal(Civilization.Egypt, CivilizationKinds.NeighborOf([Civilization.Rome], [Civilization.Rome, Civilization.Egypt], 5));

        // The next one is again a people that this land has the least.
        Assert.Equal(Civilization.Rome, CivilizationKinds.NeighborOf([Civilization.Rome, Civilization.Egypt, Civilization.Egypt], [Civilization.Rome, Civilization.Egypt], 5));
    }

    [Fact]
    public void The_people_of_a_neighbor_have_the_names_of_their_civilization()
    {
        var world = NewGame.Create(GameChoices.Land(12) with { Neighbors = [Civilization.Egypt] }, []);
        foreach (var (person, citizen) in world.All<Citizen>())
        {
            var names = CivilizationKinds.Of(world.IsForeign(person.Id) ? Civilization.Egypt : Civilization.Rome).Names;
            Assert.Contains(PersonWords.Name(world, English, person.Id).Split(' ', ',')[0], citizen.Sex == Sex.Female ? names.Women : names.Men);
        }
    }

    [Fact]
    public void A_building_that_a_people_never_builds_is_no_gap()
    {
        var rome = CivilizationKinds.Of(Civilization.Rome);
        var without = rome with { Models = rome.Models.Where(item => item.Key != BuildingType.Temple).ToDictionary() };
        Assert.Equal(["model.Temple"], CivilizationKinds.Gaps(without, PeopleKinds.Of(Civilization.Rome)));
        Assert.Equal([], CivilizationKinds.Gaps(without, new(
            [.. Enum.GetValues<BuildingType>().Where(type => type != BuildingType.Temple)], ["Rome"], [])));
    }

    // The words of the mill and of the grain itself stay, because no other crop goes there.
    [Fact]
    public void A_people_with_another_crop_needs_its_own_words_for_each_sentence_about_grain()
    {
        var aboutGrain = English.Keys.Where(key => English[key].Contains("grain", StringComparison.OrdinalIgnoreCase)
            && !key.Contains("Mill", StringComparison.Ordinal) && !key.Contains("Grain", StringComparison.Ordinal) && key != "hand.Grind"

            // Egypt counts its pay in measures of grain. That is its money and no crop.
            && !key.EndsWith("@Egypt", StringComparison.Ordinal));
        Assert.Equal(CivilizationKinds.CropWords.Order(), aboutGrain.Order());
        Assert.Empty(CivilizationKinds.WordGaps(Civilization.Egypt, Good.Grain));
        Assert.Equal(CivilizationKinds.CropWords.Select(key => $"word.{key}@Egypt"), CivilizationKinds.WordGaps(Civilization.Egypt, Good.Bread));
    }

    [Fact]
    public void Each_gap_shows_the_Roman_thing_and_the_rest_is_its_own()
    {
        var (egypt, rome) = (CivilizationKinds.Filled(Civilization.Egypt), CivilizationKinds.Of(Civilization.Rome));
        Assert.Equal(("egypt/house", "mill"), (egypt.Models[BuildingType.Hut], egypt.Models[BuildingType.Mill]));
        Assert.Equal(rome.Models.Keys.Order(), egypt.Models.Keys.Order());
        Assert.Equal("egyptian", egypt.Music);
        Assert.Equal((Clothes.Egyptian, rome.Palette, rome.Frame, rome.Horn), (egypt.Clothes, egypt.Palette, egypt.Frame, egypt.Horn));
    }

    [Fact]
    public void Each_people_has_many_names_and_each_color_is_a_color()
    {
        foreach (var kind in Enum.GetValues<Civilization>().Select(CivilizationKinds.Of))
        {
            foreach (var names in new[] { kind.Names.Women, kind.Names.Men })
            {
                Assert.True(names.Count >= 12);
                Assert.Equal(names.Count, names.Distinct().Count());

                // A person takes each seventh name, so a list of 14 would use only two of them.
                Assert.NotEqual(0, names.Count % 7);
            }
            Assert.Equal(kind.Names.Rule == NameRule.RomanFamily, kind.Names.Families.Count > 0);
            if (kind.Palette is { } colors)
            {
                Assert.All(
                    typeof(Palette).GetProperties().Where(part => part.PropertyType == typeof(string)).Select(part => (string)part.GetValue(colors)!),
                    color => Assert.Matches("^[0-9a-f]{6}$", color));
            }
        }
    }

    // 4.5 to 1 is the rule of the web (WCAG AA) for a text that everybody can read.
    [Fact]
    public void Each_text_is_easy_to_read_on_its_ground()
    {
        foreach (var colors in Enum.GetValues<Civilization>().Select(civilization => CivilizationKinds.Of(civilization).Palette).OfType<Palette>())
        {
            Assert.All(
                ((string, string)[])
                [
                    (colors.Ink, colors.Ground), (colors.Ink, colors.GroundShade), (colors.Ink, colors.ButtonActive),
                    (colors.SoftInk, colors.Ground), (colors.SoftInk, colors.GroundShade), (colors.SoftInk, colors.ButtonLight),
                    (colors.BandDark, colors.Ground), (colors.BandDark, colors.GroundShade), (colors.BandDark, colors.ButtonActive),
                    (colors.ButtonLight, colors.Band), (colors.ButtonLight, colors.BandDark),
                ],
                pair => Assert.True(Contrast(pair.Item1, pair.Item2) >= 4.5, $"{pair.Item1} on {pair.Item2}: {Contrast(pair.Item1, pair.Item2):F2}"));
        }
    }

    // A sign or a bar has a form of its own, so 3 to 1 is enough for it (WCAG 1.4.11).
    [Fact]
    public void The_color_of_a_state_is_easy_to_see_on_each_plate()
    {
        foreach (var colors in Enum.GetValues<Civilization>().Select(civilization => CivilizationKinds.Of(civilization).Palette).OfType<Palette>())
        {
            foreach (var ground in (string[])[colors.Ground, colors.GroundShade, colors.ButtonLight])
            {
                Assert.All(StateColors.Texts, color => Assert.True(Contrast(color, ground) >= 4.5, $"{color} on {ground}: {Contrast(color, ground):F2}"));
                Assert.All(StateColors.Bars, color => Assert.True(Contrast(color, ground) >= 3, $"{color} on {ground}: {Contrast(color, ground):F2}"));
            }
        }
    }

    private static double Contrast(string one, string other)
    {
        static double Light(string color)
        {
            double Part(int at) => Convert.ToInt32(color.Substring(at, 2), 16) / 255.0 is var part && part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
            return (0.2126 * Part(0)) + (0.7152 * Part(2)) + (0.0722 * Part(4));
        }
        var (high, low) = (Math.Max(Light(one), Light(other)), Math.Min(Light(one), Light(other)));
        return (high + 0.05) / (low + 0.05);
    }

    [Fact]
    public void An_Egyptian_has_one_name_and_a_child_has_the_name_of_its_father()
    {
        var egypt = NewGame.Create(GameChoices.Land(12) with { People = Civilization.Egypt }, []);
        var (child, family) = egypt.All<Family>().First(item => item.Component.Father != 0);
        var father = PersonWords.Name(egypt, English, family.Father);
        Assert.DoesNotContain(' ', father);
        var isGirl = egypt.Get<Citizen>(child).Sex == Sex.Female;
        Assert.EndsWith($"{(isGirl ? ", daughter" : ", son")} of {father}", PersonWords.Name(egypt, English, child.Id));
        Assert.EndsWith($"{(isGirl ? ", hija" : ", hijo")} de {father}", PersonWords.Name(egypt, Texts.Load("es"), child.Id));
    }

    // These are the names of the game before the civilizations.
    [Fact]
    public void A_Roman_keeps_the_name_and_its_family()
    {
        var names = CivilizationKinds.Of(Civilization.Rome).Names;
        Assert.Equal("Julia Naevia", names.Of(English, 7, true, 0));
        Assert.Equal(("Quintus Horatius", "Valeria Horatia"), (names.Of(English, 12, false, 2), names.Of(English, 15, true, 2)));
    }

    [Fact]
    public void A_text_can_be_another_one_in_a_civilization_and_all_others_stay()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.NotEqual(texts["building.Hut"], texts.In(Civilization.Egypt)["building.Hut"]);
            Assert.Equal(texts["building.Mill"], texts.In(Civilization.Egypt)["building.Mill"]);
            Assert.Equal(texts["units.Wood", 1], texts.In(Civilization.Egypt)["units.Wood", 1]);
            Assert.Equal(texts["building.Hut"], texts.In(Civilization.Egypt).In(Civilization.Rome)["building.Hut"]);
            foreach (var key in texts.Keys.Where(key => key.Contains('@')))
            {
                Assert.True(texts.Has(key.Split('@')[0]), key);
                Assert.True(Enum.IsDefined(typeof(Civilization), key.Split('@')[1]), key);
            }
        }
    }

    [Fact]
    public void Each_imperium_has_a_name_that_never_changes()
    {
        var names = CivilizationKinds.Of(Civilization.Rome).Cities!;
        Assert.Equal("Imperium Aurelium", names.Of(3 + (19 * 53)));
        Assert.Equal(names.Of(long.MinValue), names.Of(long.MinValue));
        Assert.Equal(53, Enumerable.Range(0, 53).Select(city => names.Of(city)).Distinct().Count());
    }
}
