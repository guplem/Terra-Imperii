using Godot;
using Terra.Game.Interface;
using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Achievements;

/// <summary>The branches beside each other. Each line has a medal, what to do for it, and how much is there.</summary>
internal sealed partial class AchievementPage : HBoxContainer
{
    private const float BranchWidth = 350;
    private const float MedalSize = 36;

    public AchievementPage()
        : this(null, Profile.Empty, null!)
    {
    }

    /// <param name="city">The city of this game, or null for the profile of all games.</param>
    /// <param name="profile">What the player got in all games.</param>
    /// <param name="texts">The words.</param>
    public AchievementPage(SimWorld? city, Profile profile, Texts texts)
    {
        AddThemeConstantOverride("separation", 24);
        Style.Quiet(this);
        if (texts is null)
        {
            return;
        }
        foreach (var branch in Enum.GetValues<Branch>())
        {
            var lines = city is null ? AchievementWords.All(profile, texts, branch) : AchievementWords.City(city, texts, branch);
            var isWon = city?.All<Won>().Any(item => item.Component.Branch == branch) ?? profile.Has(branch);
            AddChild(Column(texts, branch, lines, isWon));
        }
    }

    private static VBoxContainer Column(Texts texts, Branch branch, IReadOnlyList<AchievementLine> lines, bool isWon)
    {
        var name = Style.Text(AchievementWords.Name(texts, branch), Style.Part, Style.TerracottaDark, true);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var done = lines.Count(line => line.IsDone);
        var count = Style.Text(isWon ? texts["achievements.complete"] : texts["achievements.count", done, lines.Count], Style.Body, isWon ? Style.Good : Style.SoftInk);
        count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var column = Style.Column(7, Style.Row(8, name, count), new SeasonBar { Share = done / (float)lines.Count });
        column.CustomMinimumSize = new(BranchWidth, 0);
        foreach (var line in lines)
        {
            column.AddChild(Row(line));
        }
        return column;
    }

    private static HBoxContainer Row(AchievementLine line)
    {
        const float words = BranchWidth - MedalSize - 10;
        var name = Style.Text(line.Name, Style.Body);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var state = Style.Text(line.State, Style.Small, line.IsDone ? Style.Good : Style.Ink);
        var column = line.IsDone ? Style.Column(1, name, state) : Style.Column(1, Style.Row(8, name, state), Style.Sentence(line.Text, words, Style.Small, Style.SoftInk));
        if (line.State.Length > 0 && !line.IsDone)
        {
            column.AddChild(new SeasonBar { Share = line.Share });
        }
        column.CustomMinimumSize = new(words, 0);
        return Style.Row(10, new Medal(MedalSize, line.IsDone), column);
    }
}
