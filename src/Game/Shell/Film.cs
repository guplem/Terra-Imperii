using System.Collections.Concurrent;
using System.Globalization;
using Godot;
using Terra.Play.Loading;

namespace Terra.Game.Shell;

/// <summary>
/// Writes the true time of each picture that the screen shows, also from one city to another: `--film=folder`. With
/// `--film-pictures=yes` it keeps the pictures too, for a film that stands still where the game stands still. A film of
/// Godot has a fixed time for each picture, so it hides each stop.
/// </summary>
internal sealed partial class Film(string folder, bool hasPictures) : Node
{
    // A slow disk must not fill the memory.
    private const int MostWaiting = 40;

    private static Film? _current;
    private readonly List<string> _lines = ["picture,milliseconds,mark"];
    private readonly List<string> _steps = ["picture,part,milliseconds,what"];
    private readonly ConcurrentQueue<string> _marks = new();
    private readonly List<Task> _writes = [];
    private int _count;

    public Film()
        : this(".", false)
    {
    }

    /// <summary>The one of this program, or null without the option.</summary>
    public static Film? Of()
    {
        if (_current is null && Arguments.Value("film") is { } folder)
        {
            Directory.CreateDirectory(folder);
            _current = new Film(folder, Arguments.Value("film-pictures") == "yes");
        }
        return _current;
    }

    /// <summary>A step of the loading ended. The file `steps.csv` shows all of them.</summary>
    public static void Step(WorkStep step, double seconds) =>
        _current?._steps.Add(string.Create(CultureInfo.InvariantCulture, $"{_current._count},{step.Part},{seconds * 1000:F1},{step.What}"));

    /// <summary>Writes a word beside the next picture.</summary>
    public static void Mark(string what) => _current?._marks.Enqueue(what);

    public override void _Ready() => RenderingServer.FramePostDraw += Take;

    public override void _ExitTree()
    {
        RenderingServer.FramePostDraw -= Take;
        File.WriteAllLines(Path.Combine(folder, "pictures.csv"), _lines);
        File.WriteAllLines(Path.Combine(folder, "steps.csv"), _steps);

        // The card does not send the last pictures any more, so do not wait for ever.
        Task.WaitAll([.. _writes], TimeSpan.FromSeconds(2));
    }

    private void Take()
    {
        var number = _count++;
        _lines.Add(string.Create(CultureInfo.InvariantCulture, $"{number},{Time.GetTicksUsec() / 1000.0:F1},{string.Join(' ', _marks)}"));
        _marks.Clear();
        _writes.RemoveAll(write => write.IsCompleted);
        if (!hasPictures || Closing.HasBegun || _writes.Count >= MostWaiting)
        {
            return;
        }

        // The card sends the picture some frames later, so the game does not wait for it.
        var view = GetViewport().GetTexture();

        // The view itself tells the size of the interface, which can be another one.
        var (wide, high) = (GetWindow().Size.X, GetWindow().Size.Y);
        var done = new TaskCompletionSource<byte[]>();
        _writes.Add(done.Task.ContinueWith(
            taken =>
            {
                // A window that changes its size sends one picture of the old size.
                if (taken.Result.Length != wide * high * 4)
                {
                    return;
                }
                using var image = Image.CreateFromData(wide, high, false, Image.Format.Rgba8, taken.Result);
                image.SaveJpg(Path.Combine(folder, $"{number:D5}.jpg"), 0.92f);
            },
            TaskScheduler.Default));
        RenderingServer.GetRenderingDevice().TextureGetDataAsync(RenderingServer.TextureGetRdTexture(view.GetRid()), 0, Callable.From((byte[] pixels) => done.SetResult(pixels)));
    }
}
