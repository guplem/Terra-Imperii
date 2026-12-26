using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Play.Pictures;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The topic of the letters and the language. The page itself shows the new size at once.</summary>
internal abstract partial class MenuLayer
{
    protected void ShowLetters() => SettingsPage(
        "menu.letters",
        [
            Group(
                "letters.size",
                Enum.GetValues<LetterSize>().All(Letters.HasRoom) ? "letters.help" : "letters.no-room",
                [.. Enum.GetValues<LetterSize>().Select(size => Pick($"letters.{size}", Texts[$"letters.{size}"], () => TakeLetters(size), Letters.Shown == size, Letters.HasRoom(size) ? "" : Texts["letters.no-room"], Texts["letters.help"]))]),
            Group(
                "menu.language",
                "menu.language.help",
                [.. Texts.Languages.Select(language => Pick($"language.{language}", Terra.Play.Words.Texts.Load(language)["menu.language.name"], () => TakeLanguage(language), Texts.Language == language, help: Texts["menu.language.help"]))]),
        ]);

    private void TakeLetters(LetterSize size)
    {
        Letters.Change(size);
        Go(ShowLetters);
        Stay($"letters.{size}");
    }

    private void TakeLanguage(string language)
    {
        if (language == Texts.Language)
        {
            return;
        }
        if (Together.IsOn)
        {
            // Another language needs a new scene, and the other players do not wait for it.
            Say(Texts["together.no-language"]);
            return;
        }
        Language.Take(language);
        var current = Current();
        Leave(() => current, false);
    }
}
