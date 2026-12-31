using System.Text.RegularExpressions;
using Terra.Play.Keys;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Keys;

public sealed class KeyTextTests
{
    private static World Land(Civilization people = Civilization.Rome)
    {
        var town = new SmallTown();
        town.Deposit(1, 100, Good.Clay);
        Culture.Settle(town.World, people);
        return town.World;
    }

    [Fact]
    public void A_text_shows_the_key_that_the_player_chose()
    {
        var texts = Texts.Load("en");
        Assert.Contains("(B, Town, then E)", texts["site.good.from-new", "", texts.PathTo(Land(), BuildingType.Well)], StringComparison.Ordinal);
        Assert.Contains("Press Space", texts["saves.paused"], StringComparison.Ordinal);
        texts.Chosen = KeyChoice.Default.With(KeyActions.Build, "J").With(KeyActions.Of(BuildingType.Well)!, "Kp7").With(KeyActions.Pause, "Semicolon");
        texts.Printed = key => key == "Semicolon" ? "ñ" : key;
        Assert.Contains("(J, Town, then Pad 7)", texts["site.good.from-new", "", texts.PathTo(Land(), BuildingType.Well)], StringComparison.Ordinal);
        Assert.Contains("Press ñ", texts["saves.paused"], StringComparison.Ordinal);
    }

    [Fact]
    public void A_city_of_another_civilization_shows_the_same_keys()
    {
        var texts = Texts.Load("en");
        texts.Printed = key => key == "K" ? "k!" : key;
        var egypt = texts.In(Civilization.Egypt);
        texts.Chosen = KeyChoice.Default.With(KeyActions.Build, "J");
        Assert.Contains("(J, Village, then E)", egypt["site.good.from-new", "", egypt.PathTo(Land(Civilization.Egypt), BuildingType.Well)], StringComparison.Ordinal);
        egypt.Chosen = KeyChoice.Default.With(KeyActions.Build, "K");
        Assert.Contains("(k!, Town, then E)", texts["site.good.from-new", "", texts.PathTo(Land(), BuildingType.Well)], StringComparison.Ordinal);
    }

    [Fact]
    public void A_key_with_a_brace_is_no_place_for_a_value()
    {
        var texts = Texts.Load("es");
        texts.Chosen = KeyChoice.Default.With(KeyActions.Build, "Apostrophe");
        texts.Printed = key => key == "Apostrophe" ? "{" : key;
        Assert.Contains("Viene de: Choza ({, Aldea y luego Q).", texts["site.good.from-new", "Choza", texts.PathTo(Land(), BuildingType.Hut)], StringComparison.Ordinal);
    }

    [Fact]
    public void Each_action_and_each_key_has_words_in_each_language()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(KeyActions.All, action => Assert.True(texts.Has(action.Words), action.Words));
            Assert.All(Enum.GetNames<KeyGroup>(), group => Assert.True(texts.Has($"keys.group.{group}"), group));

            // The small box of a button has room for a short word.
            Assert.All((string[])["Space", "Pageup", "KpEnter", "Capslock", "Backspace"], key => Assert.InRange(texts.NameOf(key).Length, 1, 10));
            Assert.All((string[])["Pageup", "KpEnter", "Capslock"], key => Assert.NotEqual(key, texts.NameOf(key)));

            // A name in brackets that no action has would stay on the screen.
            Assert.All(texts.Keys, key => Assert.DoesNotMatch(@"\[\w+\]", texts[key]));
        }
    }

    // A letter alone in a sentence is a key that somebody wrote by hand, and it would be false after a change. A, I, O
    // and Y are also words, and no first key is one of these but A.
    [Fact]
    public void No_text_names_a_key_that_the_player_can_change()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            texts.Chosen = KeyChoice.Default.With(KeyActions.Pause, "Kp0").With(KeyActions.NextType, "Kp1").With(KeyActions.NextMenuType, "Kp2").With(KeyActions.Save, "Kp3");
            texts.Printed = _ => "?";
            var words = texts.Keys.Where(key => !key.StartsWith("key", StringComparison.Ordinal) && !key.StartsWith("trip.", StringComparison.Ordinal));
            Assert.Equal([], words.Where(key => Regex.IsMatch(texts[key], @"(^|[ (+])([B-HJ-NP-XZ]|F5|Tab|Space|Espacio)([ ),.:]|$)")));
        }
    }
}
