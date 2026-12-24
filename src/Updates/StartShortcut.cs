using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;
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
    [RequiresUnreferencedCode("Windows gives the shortcut as an object with no type. Only the game calls this, not the launcher.")]
    public static bool Repair(string root, string file)
    {
        var launcher = Path.Combine(root, "TerraImperii.exe");
        object? shell = null;
        object? link = null;
        try
        {
            // The launcher of an old version has no icon yet.
            if (!System.IO.File.Exists(file) || !HasOurFace(launcher))
            {
                return false;
            }
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
            link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [file])!;
            var target = Read(link, "TargetPath");

            // Windows writes a short path such as `RUNNER~1` in its long form. So it must write ours too, before we compare.
            link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, [launcher]);
            var ours = Read(link, "TargetPath");
            var icon = Read(link, "IconLocation");
            if (!Same(target, ours) || !(IsInVersions(icon, root) || IsInVersions(icon, Path.GetDirectoryName(ours)!)))
            {
                return false;
            }
            link.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, [$"{launcher},0"]);
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            return true;
        }
        catch (Exception)
        {
            // Some computers forbid this, each in its own way. An icon must never stop the game or its updates.
            return false;
        }
        finally
        {
            Release(link);
            Release(shell);
        }
    }

    private static bool HasOurFace(string launcher) =>
        System.IO.File.Exists(launcher) && FileVersionInfo.GetVersionInfo(launcher).ProductName == Name;

    private static bool IsInVersions(string icon, string root) =>
        icon.StartsWith(Path.Combine(root, "versions") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    [RequiresUnreferencedCode("See Repair.")]
    private static string Read(object link, string property) =>
        link.GetType().InvokeMember(property, BindingFlags.GetProperty, null, link, null) as string ?? "";

    [SupportedOSPlatform("windows")]
    private static void Release(object? thing)
    {
        if (thing is not null)
        {
            Marshal.FinalReleaseComObject(thing);
        }
    }
}
