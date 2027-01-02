using Godot;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Inspect;
using Terra.Play.Reports;
using Terra.Sim.Orders;

namespace Terra.Game.Reports;

/// <summary>What the program remembers for a report of the player. Nothing of it leaves the computer before the player sends it.</summary>
internal static partial class Diary
{
    private const int MostErrors = 12;
    private const int LongestError = 300;

    /// <summary>The file with the last error of the rules. It stays after the game closed.</summary>
    public const string ErrorFile = "user://error.txt";

    private static readonly ActionLog Actions = new(Seconds);
    private static readonly ActionLog Errors = new(Seconds, MostErrors);
    private static bool _isOpen;

    private static double Seconds() => Time.GetTicksMsec() / 1000.0;

    /// <summary>Call it when the program begins. A second call does nothing.</summary>
    public static void Open()
    {
        if (!_isOpen)
        {
            _isOpen = true;
            OS.AddLogger(new ErrorEar());
        }
    }

    public static void Note(string kind, string text = "") => Actions.Add(kind, text);

    public static void Note(Order order)
    {
        var (kind, text) = OrderLine.Of(order);
        // Each step of a led body is an order. They would push out all else.
        Note(kind, order is Perform ? "" : text);
    }

    /// <summary>The details of a report.</summary>
    /// <param name="city">What the game knows about the city of now, or nothing in the start menu.</param>
    public static IReadOnlyList<ReportPart> Parts(IReadOnlyList<string> city) =>
    [
        new("Game", city.Count > 0 ? [Computer(), .. city.Where(line => line.Length > 0)] : [$"v{Hud.Version}, start menu", Computer(), Screen()]),
        new("Saves", SaveLines.Of(Session.Folder.List())),
        new("Last actions, in minutes and seconds since the start", Actions.Lines, true),
        new("Last errors", Errors.Lines, true),
        new("Last stop of the rules, maybe of an older day", LastStop()),
    ];

    private static string Computer() => $"{OS.GetName()} {OS.GetVersion()}, {Engine.GetArchitectureName()}, language {Language.Texts.Language}";

    private static string Screen() => $"{RenderingServer.GetVideoAdapterName()}, {OS.GetProcessorName()}, {DisplayServer.WindowGetSize()}, quality {Picture.Choice.Shown}";

    private static string[] LastStop() => Godot.FileAccess.FileExists(ErrorFile)
        ? [.. Godot.FileAccess.GetFileAsString(ErrorFile).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).Take(MostErrors)]
        : [];

    // The engine calls it from any thread. It must never print, because a print would call it again.
    private sealed partial class ErrorEar : Logger
    {
        public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
        {
            var words = (rationale.Length > 0 ? rationale : code).ReplaceLineEndings(" ");
            Errors.Add((ErrorType)errorType == ErrorType.Warning ? "warning" : "error", InspectLines.Clean(words[..Math.Min(words.Length, LongestError)]));
        }
    }
}
