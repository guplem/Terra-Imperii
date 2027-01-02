using System.Text;
using Terra.Play.Inspect;

namespace Terra.Play.Reports;

/// <summary>One part of the details, such as the last actions.</summary>
/// <param name="Title">The line above it.</param>
/// <param name="Lines">What it says.</param>
/// <param name="IsOldFirst">The first line is the oldest, so it leaves first when there is no room. Else the last line leaves first.</param>
public sealed record ReportPart(string Title, IReadOnlyList<string> Lines, bool IsOldFirst = false);

/// <summary>What the player wants to say.</summary>
/// <param name="IsBug">Something is broken. Else it is an idea.</param>
/// <param name="Title">A few words.</param>
/// <param name="What">What happens, or what the player would like.</param>
/// <param name="Steps">How somebody sees the fault again, or nothing.</param>
public sealed record Report(bool IsBug, string Title, string What, string Steps = "")
{
    public const int LongestTitle = 80;
    public const int LongestText = 600;

    /// <summary>It says enough for an issue.</summary>
    public bool IsReady => Title.Trim().Length > 0 && What.Trim().Length > 0;
}

/// <summary>
/// The web page with the form of GitHub, already full. The player sends it there with an own account, so the game needs no
/// key. The forms are in `.github/ISSUE_TEMPLATE`, and they give the issue its labels.
/// </summary>
public static class ReportLink
{
    /// <summary>GitHub refuses an address of about 8000 letters. A player who signs in first has each sign of it written longer.</summary>
    public const int Longest = 5500;

    private const string Page = "https://github.com/guplem/Terra-Imperii/issues/new";

    /// <param name="report">The words of the player.</param>
    /// <param name="parts">The details. When they are too long, the longest part loses its least useful line, again and again.</param>
    public static string Of(Report report, IReadOnlyList<ReportPart> parts)
    {
        var lines = parts.Select(part => part.Lines.Select(Clean).ToList()).ToArray();
        while (true)
        {
            var link = Link(report, Details(parts, lines));
            if (link.Length <= Longest)
            {
                return link;
            }
            if (lines.Sum(part => part.Count) == 0)
            {
                // Some alphabets need nine letters of an address for each of their own. The player sees the cut before sending.
                report = report.What.Length >= report.Steps.Length ? report with { What = Shorter(report.What) } : report with { Steps = Shorter(report.Steps) };
                continue;
            }
            var longest = Enumerable.Range(0, lines.Length).MaxBy(part => lines[part].Sum(line => line.Length + 1));
            lines[longest].RemoveAt(parts[longest].IsOldFirst ? 0 : lines[longest].Count - 1);
        }
    }

    private static string Shorter(string text) => $"{text[..Math.Max(0, text.Length - 20)]}…";

    /// <summary>A small web page that leads to this address at once.</summary>
    public static string Door(string link)
    {
        var safe = System.Net.WebUtility.HtmlEncode(link);
        return $"<!DOCTYPE html>\n<meta charset=\"utf-8\">\n<title>Terra Imperii</title>\n<meta http-equiv=\"refresh\" content=\"0;url={safe}\">\n<a href=\"{safe}\">GitHub</a>\n";
    }

    // A line can have a path with the name of a person. A fence in it would open the closed part.
    private static string Clean(string line) => InspectLines.Clean(line).Replace('`', '\'');

    private static string Link(Report report, string details)
    {
        List<(string Name, string Value)> fields =
        [
            ("template", report.IsBug ? "bug.yml" : "idea.yml"),
            ("title", $"{(report.IsBug ? "Bug" : "Improvement")}: {report.Title.Trim()}"),
            ("what", report.What.Trim()),
        ];
        if (report.IsBug && report.Steps.Trim() is { Length: > 0 } steps)
        {
            fields.Add(("steps", steps));
        }
        if (details.Length > 0)
        {
            fields.Add(("details", details));
        }
        return $"{Page}?{string.Join('&', fields.Select(field => $"{field.Name}={Uri.EscapeDataString(field.Value)}"))}";
    }

    private static string Details(IReadOnlyList<ReportPart> parts, IReadOnlyList<List<string>> lines)
    {
        var text = new StringBuilder();
        foreach (var (part, left) in parts.Zip(lines).Where(item => item.Second.Count > 0))
        {
            text.Append(text.Length > 0 ? "\n" : "").Append(part.Title).Append(":\n").AppendJoin('\n', left).Append('\n');
        }
        return text.Length == 0 ? "" : $"<details>\n<summary>For the developers: the game, the computer and the last actions</summary>\n\n```text\n{text}```\n\n</details>";
    }
}
