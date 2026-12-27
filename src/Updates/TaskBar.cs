using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Terra.Updates;

/// <summary>
/// The game in the task bar of Windows. The window belongs to the program of one version, and an update deletes that
/// program later. Godot also gives each version another id. So the window must tell Windows: a pin starts the launcher,
/// and all versions are one program.
/// </summary>
public static partial class TaskBar
{
    /// <summary>Never change it: Windows would see another program, and each pin would lose its game.</summary>
    public const string Id = "TriunityStudios.TerraImperii";

    // The numbers of Windows for System.AppUserModel.RelaunchCommand, RelaunchIconResource, RelaunchDisplayNameResource and ID.
    public const int CommandKey = 2, IconKey = 3, NameKey = 4, IdKey = 5;

    private const string Name = "Terra Imperii";
    private const ushort TextType = 31;
    private const int ReadWrite = 2;

    /// <summary>The folder where Windows keeps the pins. A test install uses its own folder.</summary>
    public static string PinFolder => Environment.GetEnvironmentVariable("TERRA_SHORTCUT_DIR") is { Length: > 0 } folder
        ? Path.Combine(folder, "TaskBar")
        : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

    /// <summary>The install that holds this program, or null. An old pin starts the game with no launcher.</summary>
    public static string? RootOf(string program) =>
        Path.GetDirectoryName(Path.GetDirectoryName(program)) is { } versions
        && Path.GetFileName(versions) == "versions"
        && Path.GetDirectoryName(versions) is { } root
        && File.Exists(LauncherOf(root))
            ? root
            : null;

    /// <summary>Tells Windows what a pin of this window must open.</summary>
    [SupportedOSPlatform("windows")]
    public static bool Guide(nint window, string root)
    {
        var launcher = LauncherOf(root);
        if (window == 0 || !File.Exists(launcher))
        {
            return false;
        }
        try
        {
            // The id is the last one, because Windows reads the others when the id changes.
            Write(OfWindow(window), (CommandKey, $"\"{launcher}\""), (IconKey, $"{launcher},0"), (NameKey, Name), (IdKey, Id));
            return true;
        }
        catch (Exception)
        {
            // Windows can refuse this in many ways. A pin must never stop the game or its updates.
            return false;
        }
    }

    /// <summary>Windows asks each program to take its words back before the window closes.</summary>
    [SupportedOSPlatform("windows")]
    public static void Forget(nint window)
    {
        try
        {
            Write(OfWindow(window), (CommandKey, null), (IconKey, null), (NameKey, null), (IdKey, null));
        }
        catch (Exception)
        {
            // The game closes. Nothing depends on it.
        }
    }

    /// <summary>
    /// Old pins open the program of one version. This lets them open the launcher, also when that version is gone.
    /// A pin or shortcut that opens the launcher only gets the id. It never touches the pin of another program.
    /// </summary>
    [SupportedOSPlatform("windows")]
    [RequiresUnreferencedCode("See ShellLink.")]
    public static int RepairPins(string root, string folder)
    {
        if (!File.Exists(LauncherOf(root)) || !Directory.Exists(folder))
        {
            return 0;
        }
        return Directory.GetFiles(folder, "*.lnk").Count(file => Repair(root, file));
    }

    [SupportedOSPlatform("windows")]
    [RequiresUnreferencedCode("See ShellLink.")]
    public static bool Repair(string root, string file)
    {
        var launcher = LauncherOf(root);
        try
        {
            if (!File.Exists(file) || !File.Exists(launcher))
            {
                return false;
            }
            using (var link = new ShellLink(file))
            {
                var target = link.Target;
                // Windows writes a short path such as `RUNNER~1` in its long form, so it must write ours too.
                link.Target = launcher;
                var ours = link.Target;
                if (ShellLink.IsInVersions(target, root) || ShellLink.IsInVersions(target, Path.GetDirectoryName(ours)!))
                {
                    // The icon of the old program, but never one that the player chose.
                    if (link.Icon is not { Length: > 0 } icon || icon.StartsWith(',')
                        || ShellLink.IsInVersions(icon, root) || ShellLink.IsInVersions(icon, Path.GetDirectoryName(ours)!))
                    {
                        link.Icon = $"{launcher},0";
                    }
                    link.Folder = root;
                    link.Save();
                }
                else if (!ShellLink.Same(target, ours) || ReadFile(file, IdKey) == Id)
                {
                    return false;
                }
            }
            Write(OfFile(file, ReadWrite), (IdKey, Id));
            return true;
        }
        catch (Exception)
        {
            // Some computers forbid this, each in its own way. A pin must never stop the game or its updates.
            return false;
        }
    }

    [SupportedOSPlatform("windows")]
    public static string? ReadWindow(nint window, int key) => Read(OfWindow(window), key);

    [SupportedOSPlatform("windows")]
    public static string? ReadFile(string file, int key) => Read(OfFile(file, 0), key);

    private static string LauncherOf(string root) => Path.Combine(root, "TerraImperii.exe");

    private static IPropertyStore OfWindow(nint window)
    {
        Marshal.ThrowExceptionForHR(StoreOfWindow(window, typeof(IPropertyStore).GUID, out var store));
        return store;
    }

    private static IPropertyStore OfFile(string file, int flags)
    {
        Marshal.ThrowExceptionForHR(StoreOfFile(file, 0, flags, typeof(IPropertyStore).GUID, out var store));
        return store;
    }

    private static string? Read(IPropertyStore store, int id)
    {
        PropertyValue value = default;
        try
        {
            store.GetValue(new PropertyKey(id), out value);
            return value.Type == TextType ? Marshal.PtrToStringUni(value.Text) : null;
        }
        finally
        {
            _ = ClearValue(ref value);
            Release(store);
        }
    }

    private static void Write(IPropertyStore store, params ReadOnlySpan<(int Id, string? Text)> properties)
    {
        try
        {
            foreach (var (id, text) in properties)
            {
                var value = text is null ? default : new PropertyValue { Type = TextType, Text = Marshal.StringToCoTaskMemUni(text) };
                try
                {
                    store.SetValue(new PropertyKey(id), value);
                }
                finally
                {
                    _ = ClearValue(ref value);
                }
            }
            store.Commit();
        }
        finally
        {
            Release(store);
        }
    }

    // An open store holds its file, so it cannot wait for the memory cleaner of .NET.
    private static void Release(IPropertyStore store) => ((ComObject)(object)store).FinalRelease();

    [LibraryImport("shell32.dll", EntryPoint = "SHGetPropertyStoreForWindow")]
    private static partial int StoreOfWindow(nint window, in Guid kind, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IPropertyStore>))] out IPropertyStore store);

    [LibraryImport("shell32.dll", EntryPoint = "SHGetPropertyStoreFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int StoreOfFile(string file, nint context, int flags, in Guid kind, [MarshalUsing(typeof(UniqueComInterfaceMarshaller<IPropertyStore>))] out IPropertyStore store);

    [LibraryImport("ole32.dll", EntryPoint = "PropVariantClear")]
    private static partial int ClearValue(ref PropertyValue value);

    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct PropertyKey(int id)
    {
        private readonly Guid _family = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
        private readonly int _id = id;
    }

    // The PROPVARIANT of Windows. A text needs only its first pointer.
    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyValue
    {
        public ushort Type;
        private readonly ushort _a, _b, _c;
        public nint Text;
        private readonly nint _d;
    }

    [GeneratedComInterface]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    internal partial interface IPropertyStore
    {
        void GetCount(out uint count);

        void GetAt(uint index, out PropertyKey key);

        void GetValue(in PropertyKey key, out PropertyValue value);

        void SetValue(in PropertyKey key, in PropertyValue value);

        void Commit();
    }
}
