using Godot;
using Terra.Game.Shell;

namespace Terra.Game.Camera;

/// <summary>
/// Moves the camera through a list of views and closes the game: `--fly=view;view;view` and `--seconds=20`.
/// With `--write-movie file.avi --fixed-fps 30` before the `--`, Godot saves the flight as a video.
/// </summary>
public sealed partial class Flight(StrategyCamera camera, CameraView[] views, double seconds) : Node
{
    // The first frames load the shaders.
    private const int FramesToWait = 20;
    private int _frames;
    private double _passed;

    public static CameraView[] Parse(string text) => [.. text.Split(';').Select(CameraView.Parse)];

    public override void _Process(double delta)
    {
        if (++_frames < FramesToWait)
        {
            return;
        }
        _passed += delta;
        if (_passed > seconds)
        {
            Closing.Quit(GetTree());
            return;
        }

        // It starts and ends slowly, and it goes through each view with no corner.
        var along = Mathf.SmoothStep(0, 1, (float)(_passed / seconds)) * (views.Length - 1);
        var part = Math.Min((int)along, views.Length - 2);
        CameraView At(int i) => views[Math.Clamp(i, 0, views.Length - 1)];
        var (a, b, c, d) = (At(part - 1), At(part), At(part + 1), At(part + 2));
        float Curve(Func<CameraView, float> value) => Mathf.CubicInterpolate(value(b), value(c), value(a), value(d), along - part);
        camera.Lead(new(
            Curve(view => view.X), Curve(view => view.Z), Mathf.Exp(Curve(view => Mathf.Log(view.Zoom))), Curve(view => view.Turn), Curve(view => view.Tilt)));
    }
}
