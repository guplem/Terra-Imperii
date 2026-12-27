using Godot;
using Terra.Game.Shell;
using Terra.Play.Sight;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Gives the shaders the picture of what the city sees. The city looks around once in a second of the rules, and the
/// picture goes softly from one look to the next one. With absolute vision it does nothing.
/// </summary>
internal sealed partial class SightView(SimWorld world, Func<double> ticks) : Node
{
    private static readonly StringName Change = "sight_change";

    private SightPicture? _picture;
    private ImageTexture? _texture;
    private Task<bool>? _work;
    private double _since = double.NegativeInfinity;
    private long _look;

    private static SimWorld? _now;

    public SightView()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        // The game before this one can have left its fog.
        _now = null;
        RenderingServer.GlobalShaderParameterSet(Change, -1f);
        if (Vision.Of(world).IsAbsolute)
        {
            SetProcess(false);
            return;
        }
        _now = world;
        _look = LookOf(world);
        _picture = new(world);
        _texture = ImageTexture.CreateFromImage(Now(_picture));
        RenderingServer.GlobalShaderParameterSet("sight_map", _texture);
        RenderingServer.GlobalShaderParameterSet("sight_grid", new Vector3(SightPicture.Square, _picture.Width, _picture.Height));
        RenderingServer.GlobalShaderParameterSet(Change, 1f);
    }

    public override void _Process(double delta)
    {
        // A look can be ready early. The change before it must end first, or the picture jumps.
        var over = ticks() - _since - SightSystem.Round;
        if (_work is { IsCompleted: true } && over >= 0)
        {
            var isNew = _work.GetAwaiter().GetResult();
            _work = null;
            if (isNew)
            {
                _texture!.Update(Now(_picture!));
                _since = over < SightSystem.Round / 10.0 ? _since + SightSystem.Round : ticks();
            }
        }
        if (_work is null && LookOf(world) is var look && look != _look)
        {
            _look = look;
            // The screen changes its world in each tick, so the thread gets a copy.
            var copy = world.Copy([]);
            _work = Closing.Work(() => _picture!.Follow(copy));
        }
        RenderingServer.GlobalShaderParameterSet(Change, (float)Mathf.Clamp((ticks() - _since) / SightSystem.Round, 0, 1));
    }

    public override void _ExitTree()
    {
        _work?.Wait();

        // The next city can already be there.
        _now = ReferenceEquals(_now, world) ? null : _now;
    }

    /// <summary>What our people know of a place, for the sounds of the land and the animals. The rules do not know those.</summary>
    public static View At(Vector2 place) =>
        _now is { } now ? Sights.Of(now, Ownership.FirstCity, new Position((int)(place.X * 1000), (int)(place.Y * 1000))) : View.Seen;

    // The city looks in the first tick of each round.
    private static long LookOf(SimWorld world) => (world.Now - 1) / SightSystem.Round;

    private static Image Now(SightPicture picture) => Image.CreateFromData(picture.Width, picture.Height, false, Image.Format.Rgba8, picture.Pixels);
}
