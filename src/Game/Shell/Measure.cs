using System.Globalization;
using Godot;

namespace Terra.Game.Shell;

/// <summary>
/// Measures the speed of the current view and closes the game: `--measure=8`, in seconds. The window has the pixels of
/// the screen of the target laptop.
/// </summary>
public sealed partial class Measure(double seconds) : Node
{
    // The first frames load the shaders, so they do not count.
    private const double SecondsToWait = 4;
    private readonly List<double> _frames = [];
    private double _passed;
    private ulong _last;
    private long _made;
    private TimeSpan _pauses;
    private double _longest;
    private int _full;

    // The milliseconds of all pictures, for the drawing part of the processor and for the graphics card.
    private double _processor;
    private double _card;

    public Measure()
        : this(8)
    {
    }

    public override void _Ready()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
        DisplayServer.WindowSetSize(new Vector2I(2560, 1600));
        DisplayServer.WindowSetPosition(Vector2I.Zero);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Picture.HoldLimit(true);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }

    // On a computer with no own memory for graphics, the pictures are in the same memory as all other things.
    private void PrintMemory()
    {
        static double Millions(double bytes) => bytes / (1024 * 1024);
        var pauses = GC.GetTotalPauseDuration() - _pauses;
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"MEMORY all={Millions(System.Environment.WorkingSet):F0} MB godot={Millions(OS.GetStaticMemoryUsage()):F0} net={Millions(GC.GetTotalMemory(false)):F0}/{Millions(GC.GetGCMemoryInfo().TotalCommittedBytes):F0} textures={Millions(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed)):F0} meshes={Millions(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed)):F0}"));
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"CLEANING made={Millions(GC.GetTotalAllocatedBytes() - _made) / seconds:F1} MB/s pauses={pauses.TotalMilliseconds / seconds:F1} ms/s longest={_longest:F0} ms full={GC.CollectionCount(2) - _full}"));
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var frame = (now - _last) / 1e6;
        _last = now;
        _passed += delta;
        if (_passed < SecondsToWait)
        {
            return;
        }
        if (_frames.Count == 0)
        {
            (_made, _pauses, _full) = (GC.GetTotalAllocatedBytes(), GC.GetTotalPauseDuration(), GC.CollectionCount(2));
        }
        _frames.Add(frame);
        var view = GetViewport().GetViewportRid();
        _processor += RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu();
        _card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(view);
        foreach (var pause in GC.GetGCMemoryInfo(GCKind.Any).PauseDurations)
        {
            _longest = Math.Max(_longest, pause.TotalMilliseconds);
        }
        if (_passed < SecondsToWait + seconds)
        {
            return;
        }
        SetProcess(false);
        _frames.Sort();
        var slow = _frames.TakeLast(Math.Max(1, _frames.Count / 100)).Average();
        var size = DisplayServer.WindowGetSize();
        var triangles = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        var calls = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"MEASURE fps={1 / _frames.Average():F1} slowest1%={1 / slow:F1} longest={_frames[^1] * 1000:F0}ms processor={_processor / _frames.Count:F1}ms card={_card / _frames.Count:F1}ms size={size.X}x{size.Y} scale={GetViewport().Scaling3DScale:F2} triangles={triangles} drawCalls={calls}"));
        PrintMemory();
        GetTree().Quit();
    }
}
