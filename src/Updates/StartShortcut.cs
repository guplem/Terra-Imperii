using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;

namespace Terra.Updates;

/// <summary>
/// The shortcut in the Start menu of Windows. Until version 0.57 its icon came from the folder of one version.
/// An update deletes that folder later, so the icon must come from the launcher, which stays in its place.
/// </summary>
public static class StartShortcut
{
    private const string Name = "Terra Imperii";

    /// <summary>The place where the installer puts it. A test install uses its own folder.</summary>
    public static string File => Path.Combine(
        Environment.GetEnvironmentVariable("TERRA_SHORTCUT_DIR") is { Length: > 0 } folder
            ? folder
            : Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        $"{Name}.lnk");

    /// <summary>
    /// Changes only the icon, and only when it still points into a version of this install. It never makes a shortcut
    /// that the player deleted, and it leaves an icon that the player chose.
    /// </summary>
    [SupportedOSPlatform("windows")]
    [RequiresUnreferencedCode("See ShellLink.")]
    public static bool Repair(string root, string file)
    {
        var launcher = Path.Combine(root, "TerraImperii.exe");
        try
        {
            // The launcher of an old version has no icon yet.
            if (!System.IO.File.Exists(file) || !HasOurFace(launcher))
            {
                return false;
            }
            using var link = new ShellLink(file);
            var target = link.Target;

            // Windows writes a short path such as `RUNNER~1` in its long form. So it must write ours too, before we compare.
            link.Target = launcher;
            var ours = link.Target;
            var icon = link.Icon;
            if (!ShellLink.Same(target, ours) || !(ShellLink.IsInVersions(icon, root) || ShellLink.IsInVersions(icon, Path.GetDirectoryName(ours)!)))
            {
                return false;
            }
            link.Icon = $"{launcher},0";
            link.Save();
            return true;
        }
        catch (Exception)
        {
            // Some computers forbid this, each in its own way. An icon must never stop the game or its updates.
            return false;
        }
    }

    private static bool HasOurFace(string launcher) =>
        System.IO.File.Exists(launcher) && FileVersionInfo.GetVersionInfo(launcher).ProductName == Name;
}
