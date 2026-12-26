using System.ComponentModel;
using System.Diagnostics;
using Terra.Updates;

// The shortcut of the player opens this program. It starts the newest version of the game that works.
var root = Path.GetDirectoryName(Environment.ProcessPath)!;
var versions = new InstalledVersions(root);
var failed = new List<string>();
while (versions.PickForStart(failed) is { } version)
{
    var start = new ProcessStartInfo(Path.Combine(versions.FolderOf(version), ReleaseFeed.GameProgram)) { UseShellExecute = false };
    foreach (var argument in args)
    {
        start.ArgumentList.Add(argument);
    }
    start.Environment["TERRA_INSTALL_ROOT"] = root;
    try
    {
        using var game = Process.Start(start);
        return 0;
    }
    catch (Win32Exception)
    {
        // An antivirus can remove the program. An older version can still work.
        failed.Add(version);
    }
}
Console.Error.WriteLine($"No version of Terra Imperii can start in {root}. Install the game again.");
return 1;
