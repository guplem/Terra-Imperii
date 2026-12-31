using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Core;

namespace Terra.Play.Achievements;

/// <summary>One branch on the page of the achievements.</summary>
/// <param name="Branch">Which one it is.</param>
/// <param name="Title">Its name and how many are done, such as "Crafts 3/8".</param>
/// <param name="Lines">All that this city can get, the easy ones first.</param>
/// <param name="IsWon">The player won with it. It stays, also when a later version adds an achievement.</param>
public sealed record BranchPart(Branch Branch, string Title, IReadOnlyList<AchievementLine> Lines, bool IsWon);

/// <summary>The page of the achievements: first what the player can try next, and then all of them.</summary>
/// <param name="Now">How to win, or with what the player won.</param>
/// <param name="Near">The nearest one of each branch, and of these the nearest first.</param>
/// <param name="Branches">Each branch, in the order of the table.</param>
public sealed record AchievementSheet(PageNow Now, IReadOnlyList<AchievementLine> Near, IReadOnlyList<BranchPart> Branches)
{
    // The first axes are done or not, so they have no part to compare. With this share they come before a dozen workplaces, and a
    // third generation does not hide a town that is nearly there.
    private const float OneStep = 1 / 3f;

    public static AchievementSheet Of(World world, Texts texts)
    {
        var won = world.All<Won>().Select(item => item.Component.Branch).ToHashSet();
        BranchPart[] branches = [.. Enum.GetValues<Branch>().Select(branch =>
        {
            var lines = AchievementWords.City(world, texts, branch);
            return new BranchPart(branch, $"{AchievementWords.Name(texts, branch)} {lines.Count(line => line.IsDone)}/{lines.Count}", lines, won.Contains(branch));
        })];
        var names = string.Join(texts["and"], branches.Where(part => part.IsWon).Select(part => AchievementWords.Name(texts, part.Branch)));
        return new(
            new(names.Length > 0 ? texts["achievements.won", names] : texts["achievements.brief"], More: texts["achievements.help"]),
            [.. branches.Select(part => Nearest(part.Lines)).OfType<AchievementLine>().OrderByDescending(Nearness)],
            branches);
    }

    /// <summary>What the player can get next of a branch, or null when nothing is left to do now. Of two equal ones, it is the easy one.</summary>
    public static AchievementLine? Nearest(IReadOnlyList<AchievementLine> branch) => branch.Where(line => line is { IsDone: false, IsLater: false }).MaxBy(Nearness);

    private static float Nearness(AchievementLine line) => line.Way.Most == 1 ? OneStep : line.Share;
}
