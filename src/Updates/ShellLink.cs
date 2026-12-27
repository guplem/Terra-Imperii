using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Terra.Updates;

/// <summary>One shortcut file of Windows (`.lnk`).</summary>
[SupportedOSPlatform("windows")]
[RequiresUnreferencedCode("Windows gives the shortcut as an object with no type. Only the game calls this, not the launcher.")]
internal sealed class ShellLink : IDisposable
{
    private readonly object _shell;
    private readonly object _link;

    public ShellLink(string file)
    {
        _shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!)!;
        _link = _shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, _shell, [file])!;
    }

    public string Target { get => Read("TargetPath"); set => Write("TargetPath", value); }

    public string Icon { get => Read("IconLocation"); set => Write("IconLocation", value); }

    public string Folder { get => Read("WorkingDirectory"); set => Write("WorkingDirectory", value); }

    public void Save() => _link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, _link, null);

    public void Dispose()
    {
        Marshal.FinalReleaseComObject(_link);
        Marshal.FinalReleaseComObject(_shell);
    }

    /// <summary>True for a path in the `versions` folder of this install.</summary>
    public static bool IsInVersions(string path, string root) =>
        path.StartsWith(Path.Combine(root, "versions") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    public static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    private string Read(string property) =>
        _link.GetType().InvokeMember(property, BindingFlags.GetProperty, null, _link, null) as string ?? "";

    private void Write(string property, string value) =>
        _link.GetType().InvokeMember(property, BindingFlags.SetProperty, null, _link, [value]);
}
