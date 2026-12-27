using Godot;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Achievements;

/// <summary>The branches beside each other. Each line has a medal, its name and how much is there.</summary>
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
        var count = Style.Text(isWon ? texts["achievements.complete"] : $"{done}/{lines.Count}", Style.Body, isWon ? Style.Good : Style.SoftInk);
        count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var column = Style.Column(7, Style.Row(8, name, count), new SeasonBar { Share = done / (float)lines.Count });
        column.CustomMinimumSize = new(BranchWidth, 0);
        // Only the nearest one says what to do. The others say it in their tip.
        var next = lines.Where(line => !line.IsDone).MaxBy(line => line.Share);
        foreach (var line in lines)
        {
            column.AddChild(Row(line, line == next));
        }
        return column;
    }

    private static HBoxContainer Row(AchievementLine line, bool isNext)
    {
        const float words = BranchWidth - MedalSize - 10;
        var name = Style.Text(line.Name, Style.Lead, line.IsDone ? Style.Good : Style.Ink);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var top = Style.Row(8, name);
        var column = Style.Column(1, top);
        column.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (line is { IsDone: false, Way.Most: > 1 })
        {
            top.AddChild(Style.Text(line.Way.Text, Style.Small, Style.SoftInk));
            column.AddChild(new SeasonBar { Share = line.Share });
        }
        if (isNext)
        {
            column.AddChild(Style.Sentence(line.Text, words, Style.Small, Style.SoftInk));
        }
        column.CustomMinimumSize = new(words, 0);
        var row = Style.Row(10, new Medal(MedalSize, line.IsDone), column);
        (row.MouseFilter, row.FocusMode) = (MouseFilterEnum.Pass, FocusModeEnum.All);
        return ChoiceStrip.Explain(row, () => new(line.Name, line.State.Length > 0 ? $"{line.Text}\n{line.State}" : line.Text));
    }
}
