using Godot;
using Terra.Game.Shell;
using Terra.Play.Maps;
using Terra.Play.Trails;
using Terra.Sim.Trails;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>
/// Shows where people wore the grass away. The ground, the grass and the small plants read one picture of the whole map.
/// It holds the wear of a moment ago and the wear of now, and goes slowly from one to the other.
/// </summary>
internal sealed partial class TrailView(SimWorld world, int size, IReadOnlyList<Ford> fords) : Node
{
    private const float ChangeSeconds = 6;
    private static readonly StringName Change = "worn_change";

    private readonly WornPicture _painter = new(size, fords);
    private Task<byte[]>? _work;
    private byte[] _worn = [];
    private byte[] _pixels = [];
    private ImageTexture? _picture;
    private long _seen;
    private float _change = 1;

    /// <summary>No path took the flowers of this place away.</summary>
    public bool HasFlowers(Vector3 place) => _worn.Length == 0 || WornPicture.HasFlowers(_worn, size, place.X, place.Z);

    /// <summary>Paints the first picture. Another thread does it before the ground is on the screen.</summary>
    public TrailView Prepare()
    {
        _seen = world.Revision<WornGround>();
        _worn = _painter.Paint(WornGround.Of(world));
        _pixels = new byte[_worn.Length * 2];
        _picture = ImageTexture.CreateFromImage(Next(_worn));
        return this;
    }

    public override void _Ready()
    {
        RenderingServer.GlobalShaderParameterSet("worn_map", _picture!);
        RenderingServer.GlobalShaderParameterSet("worn_length", size * Relief.Cell);
        RenderingServer.GlobalShaderParameterSet(Change, 1f);
    }

    public override void _Process(double delta)
    {
        if (_change < 1)
        {
            _change = Mathf.Min(_change + ((float)delta / ChangeSeconds), 1);
            RenderingServer.GlobalShaderParameterSet(Change, _change);
        }
        else if (_work is { IsCompleted: true })
        {
            _picture!.Update(Next(_work.GetAwaiter().GetResult()));
            (_work, _change) = (null, 0);
            RenderingServer.GlobalShaderParameterSet(Change, 0f);
        }
        else if (_work is null && world.Revision<WornGround>() is var now && now != _seen)
        {
            _seen = now;
            // The wear never changes in place, so a thread can read it while the rules go on.
            var ground = WornGround.Of(world);
            _work = Closing.Work(() => _painter.Paint(ground));
        }
    }

    public override void _ExitTree() => _work?.Wait();

    // Red is the wear before the change, and green is the wear after it.
    private Image Next(byte[] worn)
    {
        for (var i = 0; i < worn.Length; i++)
        {
            (_pixels[i * 2], _pixels[(i * 2) + 1]) = (_worn[i], worn[i]);
        }
        _worn = worn;
        return Image.CreateFromData(size, size, false, Image.Format.Rg8, _pixels);
    }
}
