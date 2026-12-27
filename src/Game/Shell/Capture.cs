using System.Globalization;
using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Shell;

/// <summary>
/// Saves one picture and closes the game: `--capture=file.png`. `--size=1280x720` gives another
/// size, and `--after=4` waits some seconds first. It also prints how much the scene
/// costs to draw, so a check can limit it on a computer with no graphics card.
/// </summary>
public sealed partial class Capture(string file) : Node
{
    // The shadows and the light need some frames to settle.
    private const int FramesToWait = 12;

    // The card sends the last photo of the buttons some frames after the studio is ready.
    private const int FramesAfterPhotos = 6;
    private readonly double _after = double.Parse(Arguments.Value("after") ?? "0", CultureInfo.InvariantCulture);
    private IconStudio? _studio;
    private int _frames;
    private double _passed;

    public Capture()
        : this("capture.png")
    {
    }

    public override void _Ready()
    {
        // Every capture has the same size, on each screen.
        SetSize();
        _studio = GetTree().Root.FindChildren("*", owned: false).OfType<IconStudio>().FirstOrDefault();
    }

    /// <summary>The size of a picture or a test. A borderless window can be as large as the screen.</summary>
    public static void SetSize(string usual = "1600x900")
    {
        var size = (Arguments.Value("size") ?? usual).Split('x').Select(int.Parse).ToArray();
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
        DisplayServer.WindowSetSize(new Vector2I(size[0], size[1]));
        DisplayServer.WindowSetPosition(Vector2I.Zero);
    }

    public override void _Process(double delta)
    {
        _passed += delta;
        if (_studio is { IsBusy: true })
        {
            _frames = Math.Min(_frames, FramesToWait - FramesAfterPhotos);
        }
        if (++_frames < FramesToWait || _passed < _after)
        {
            return;
        }
        SetProcess(false);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"PICTURE seconds={Time.GetTicksMsec() / 1000.0:F2}"));
        var error = GetViewport().GetTexture().GetImage().SavePng(file);
        var triangles = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        var calls = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"CAPTURE triangles={triangles} drawCalls={calls}"));
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }
}
