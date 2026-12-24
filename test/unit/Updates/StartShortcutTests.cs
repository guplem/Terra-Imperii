using System.Reflection;
using System.Runtime.Versioning;
using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

[SupportedOSPlatform("windows")]
public sealed class StartShortcutTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("terra-shortcut-").FullName;

    public StartShortcutTests() => Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has this kind of shortcut.");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Launcher => Path.Combine(_root, "TerraImperii.exe");

    private string OldIcon => Path.Combine(_root, "versions", "0.56.0", "TerraImperiiGame.exe") + ",0";

    private string Shortcut => Path.Combine(_root, "Terra Imperii.lnk");

    // The program of this test has the name of our launcher. The library has not, as a launcher of an old version.
    private void PutLauncher(bool old = false) =>
        File.Copy(old ? typeof(StartShortcut).Assembly.Location : typeof(StartShortcutTests).Assembly.Location, Launcher);

    private static object Open(string file)
    {
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        return shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, [file])!;
    }

    private void PutShortcut(string target, string icon)
    {
        var link = Open(Shortcut);
        link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, [target]);
        link.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, [icon]);
        link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
    }

    private string Icon()
    {
        var link = Open(Shortcut);
        return (string)link.GetType().InvokeMember("IconLocation", BindingFlags.GetProperty, null, link, null)!;
    }

    [Fact]
    public void A_shortcut_of_an_old_install_gets_the_icon_of_the_launcher_once()
    {
        PutLauncher();
        PutShortcut(Launcher, OldIcon);
        Assert.True(StartShortcut.Repair(_root, Shortcut));
        Assert.Equal($"{Launcher},0", Icon());
        Assert.False(StartShortcut.Repair(_root, Shortcut));
    }

    // Windows gives the target in the long form, but the launcher can start with the short one.
    [Fact]
    public void A_folder_with_a_short_name_is_the_same_folder()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "a folder with a long name")).FullName;
        var root = Path.Combine(_root, "AFOLDE~1");
        Assert.SkipUnless(Directory.Exists(root), "This disk makes no short names.");
        File.Copy(typeof(StartShortcutTests).Assembly.Location, Path.Combine(folder, "TerraImperii.exe"));
        PutShortcut(Path.Combine(folder, "TerraImperii.exe"), Path.Combine(folder, "versions", "0.56.0", "TerraImperiiGame.exe") + ",0");
        Assert.True(StartShortcut.Repair(root, Shortcut));
    }

    [Fact]
    public void A_shortcut_that_the_player_deleted_stays_away()
    {
        PutLauncher();
        Assert.False(StartShortcut.Repair(_root, Shortcut));
        Assert.False(File.Exists(Shortcut));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void An_old_launcher_another_game_or_an_own_icon_changes_nothing(bool oldLauncher, bool otherGame, bool ownIcon)
    {
        PutLauncher(oldLauncher);
        var icon = ownIcon ? @"C:\pictures\mine.ico,0" : OldIcon;
        PutShortcut(otherGame ? @"C:\other\TerraImperii.exe" : Launcher, icon);
        Assert.False(StartShortcut.Repair(_root, Shortcut));
        Assert.Equal(icon, Icon());
    }
}
