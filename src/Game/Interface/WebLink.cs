using Godot;
using Terra.Game.Shell;
using Terra.Play.Reports;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>A name with a line below. A click opens its web page, or its file, with the program that the player uses for it.</summary>
internal sealed partial class WebLink : LinkButton
{
    private readonly string _address;

    public WebLink()
        : this("", new("", ""))
    {
    }

    /// <param name="key">The name for a robot, such as "credits.heights".</param>
    /// <param name="link">The name, and the web page or the file.</param>
    /// <param name="size">The size of the letters.</param>
    /// <param name="isTitle">Letters as on a stone.</param>
    public WebLink(string key, CreditLink link, int size = Style.Lead, bool isTitle = false)
    {
        (Key, Text, _address, TooltipText) = (key, link.Name, link.Address, link.Tip);
        Theme = TipLook;
        FocusMode = FocusModeEnum.All;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        AddThemeFontSizeOverride("font_size", size);
        if (isTitle)
        {
            AddThemeFontOverride("font", Style.TitleOf(size));
        }
        AddThemeColorOverride("font_color", Style.TerracottaDark);
        AddThemeColorOverride("font_pressed_color", Style.BronzeDark);
        foreach (var state in (string[])["font_hover_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(state, Style.Terracotta);
        }
        var focus = Style.Box(new Color(Style.Marble, 0), Style.BronzeLight, 4, 2);
        focus.SetExpandMarginAll(3);
        AddThemeStyleboxOverride("focus", focus);
        Pressed += () => Open(Key, _address);
    }

    /// <summary>The key of the last link that somebody opened, for a robot.</summary>
    public static string Last { get; private set; } = "";

    /// <summary>Its web page or file, for a robot.</summary>
    public static string LastAddress { get; private set; } = "";

    public string Key { get; }

    /// <summary>The tip of a link that shows its address.</summary>
    public static Theme TipLook => field ??= Tip();

    // The gray plate of Godot lets the words below shine through.
    private static Theme Tip()
    {
        var plate = Style.Box(Style.Marble, Style.Bronze, 5, 1);
        plate.SetContentMarginAll(7);
        var theme = new Theme();
        theme.SetStylebox("panel", "TooltipPanel", plate);
        theme.SetColor("font_color", "TooltipLabel", Style.Ink);
        theme.SetFontSize("font_size", "TooltipLabel", Style.Body);
        return theme;
    }

    /// <summary>Opens a web page or a file.</summary>
    /// <param name="key">The name for a robot.</param>
    /// <param name="address">The page, or the path.</param>
    /// <returns>False when no program took it.</returns>
    public static bool Open(string key, string address)
    {
        (Last, LastAddress) = (key, address);

        // A test must not open a browser or an editor in front of the person.
        if (Arguments.Value("robot") is not null)
        {
            GD.Print($"ROBOT   the link is {System.Uri.UnescapeDataString(address)}");
            return true;
        }
        if (OS.ShellOpen(address) is not Error.Ok and var error)
        {
            GD.PushWarning($"{address[..Math.Min(address.Length, 80)]} did not open: {error}");
            return false;
        }
        return true;
    }

    /// <summary>Opens a web page with a very long address. Windows can cut one of more than 2000 letters, so a small file leads there.</summary>
    public static bool OpenLong(string key, string address)
    {
        if (OS.GetName() != "Windows" || Arguments.Value("robot") is not null)
        {
            return Open(key, address);
        }
        const string name = "user://report.html";
        using (var file = Godot.FileAccess.Open(name, Godot.FileAccess.ModeFlags.Write))
        {
            if (file is null)
            {
                return Open(key, address);
            }
            file.StoreString(ReportLink.Door(address));
        }
        return Open(key, ProjectSettings.GlobalizePath(name));
    }
}
