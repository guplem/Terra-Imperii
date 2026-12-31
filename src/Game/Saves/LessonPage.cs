using Godot;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Tutorial;

namespace Terra.Game.Saves;

/// <summary>The lessons that the player already met, to read them again, and the button that teaches all of them again.</summary>
internal abstract partial class MenuLayer
{
    private void ShowLessons()
    {
        var met = Lesson.Memory.Met;
        var again = Choice("tutorial.again", TeachAgain, Style.Name);
        (again.Disabled, again.Why) = (LessonRows.All.All(row => !Lesson.Memory.Knows(row.Name)), Texts["tutorial.again.none"]);
        SettingsPage(
            "tutorial.list",
            [
                Help(met.Count > 0 ? "tutorial.list.help" : "tutorial.list.none"),
                .. met.Select(row => Style.Column(2, Style.Text(LessonRows.Title(Texts, row), Style.Lead, Style.TerracottaDark), Style.Sentence(LessonRows.Again(Texts, row), SettingsWidth, Style.Body))),
            ],
            again);
    }

    private void TeachAgain()
    {
        Lesson.Memory.Forget();
        Go(ShowLessons);
        Say(Texts["tutorial.again.done"]);
    }
}
