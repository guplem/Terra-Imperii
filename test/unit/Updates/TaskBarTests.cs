using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

[SupportedOSPlatform("windows")]
public sealed partial class TaskBarTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("terra-taskbar-").FullName;

    public TaskBarTests() => Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has this task bar.");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Launcher => Path.Combine(_root, "TerraImperii.exe");

    private string Game(string version) => Path.Combine(_root, "versions", version, "TerraImperiiGame.exe");

    private void PutLauncher() => File.Copy(typeof(TaskBarTests).Assembly.Location, Launcher);

    private string PutPin(string name, string target)
    {
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(_root, "pins")).FullName, name);
        var link = Open(file);
        link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, [target]);
        link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        return file;
    }

    private static object Open(string file)
    {
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        return shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [file])!;
    }

    private static string Read(string file, string property)
    {
        var link = Open(file);
        return (string)link.GetType().InvokeMember(property, BindingFlags.GetProperty, null, link, null)!;
    }

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindow(
        int more, string kind, string title, int style, int x, int y, int width, int height, nint parent, nint menu, nint program, nint data);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(nint window);

    // Windows never shows this window, because it has no style to be visible.
    [Fact]
    public void A_pin_of_the_window_starts_the_launcher_in_each_version()
    {
        PutLauncher();
        var window = CreateWindow(0, "STATIC", "test", 0, 0, 0, 10, 10, 0, 0, 0, 0);
        try
        {
            Assert.NotEqual(0, window);
            Assert.True(TaskBar.Guide(window, _root));
            Assert.Equal(TaskBar.Id, TaskBar.ReadWindow(window, TaskBar.IdKey));
            Assert.Equal($"\"{Launcher}\"", TaskBar.ReadWindow(window, TaskBar.CommandKey));
            Assert.Equal($"{Launcher},0", TaskBar.ReadWindow(window, TaskBar.IconKey));
            Assert.Equal("Terra Imperii", TaskBar.ReadWindow(window, TaskBar.NameKey));
            TaskBar.Forget(window);
            Assert.Null(TaskBar.ReadWindow(window, TaskBar.CommandKey));
        }
        finally
        {
            DestroyWindow(window);
        }
    }

    [Fact]
    public void An_old_pin_opens_the_launcher_also_when_its_version_is_gone()
    {
        PutLauncher();
        var pin = PutPin("Terra Imperii.lnk", Game("0.56.0"));
        Assert.Equal(1, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
        Assert.Equal(Launcher, Read(pin, "TargetPath"), ignoreCase: true);
        Assert.Equal($"{Launcher},0", Read(pin, "IconLocation"), ignoreCase: true);
        Assert.Equal(TaskBar.Id, TaskBar.ReadFile(pin, TaskBar.IdKey));
        Assert.Equal(0, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
    }

    [Fact]
    public void A_pin_keeps_an_icon_that_the_player_chose()
    {
        PutLauncher();
        var pin = PutPin("Terra Imperii.lnk", Game("0.56.0"));
        var link = Open(pin);
        link.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, [@"C:\pictures\mine.ico,0"]);
        link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        Assert.Equal(1, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
        Assert.Equal(@"C:\pictures\mine.ico,0", Read(pin, "IconLocation"));
    }

    [Fact]
    public void A_window_that_windows_does_not_know_never_stops_the_game()
    {
        PutLauncher();
        Assert.False(TaskBar.Guide(0x7ffffff0, _root));
        TaskBar.Forget(0x7ffffff0);
    }

    [Fact]
    public void A_pin_of_another_program_stays_as_it_is()
    {
        PutLauncher();
        var pin = PutPin("Other.lnk", @"C:\other\versions\1.0.0\TerraImperiiGame.exe");
        Assert.Equal(0, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
        Assert.Equal(@"C:\other\versions\1.0.0\TerraImperiiGame.exe", Read(pin, "TargetPath"));
    }

    // The window and the shortcut need the same id. Then a pin from the Start menu and the game are one button.
    [Fact]
    public void The_shortcut_of_the_start_menu_gets_the_id_of_the_window_once()
    {
        PutLauncher();
        var pin = PutPin("Terra Imperii.lnk", Launcher);
        Assert.Equal(1, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
        Assert.Equal(TaskBar.Id, TaskBar.ReadFile(pin, TaskBar.IdKey));
        Assert.Equal(0, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
    }

    [Fact]
    public void No_folder_of_pins_and_no_launcher_change_nothing()
    {
        Assert.Equal(0, TaskBar.RepairPins(_root, Path.Combine(_root, "none")));
        var pin = PutPin("Terra Imperii.lnk", Game("0.56.0"));
        Assert.Equal(0, TaskBar.RepairPins(_root, Path.GetDirectoryName(pin)!));
    }

    [Fact]
    public void An_old_pin_starts_the_game_without_the_launcher_and_the_game_still_finds_it()
    {
        PutLauncher();
        Assert.Equal(_root, TaskBar.RootOf(Game("0.56.0")));
        Assert.Null(TaskBar.RootOf(Path.Combine(_root, "elsewhere", "TerraImperiiGame.exe")));
    }
}
