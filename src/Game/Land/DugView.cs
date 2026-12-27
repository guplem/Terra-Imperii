using Godot;
using Terra.Play.Maps;
using Terra.Sim.Deposits;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Land;

/// <summary>Shows how much people dug out of each zone: the ground turns pale and broken, and the large rocks go away.</summary>
internal sealed partial class DugView(SimWorld world, IReadOnlyList<ShaderMaterial> grounds, Outcrops rocks) : Node
{
    private const double Pause = 1;

    private readonly DugPicture _painter = new(world);
    private ImageTexture? _picture;
    private long _seen;
    private double _waited;

    public override void _Ready()
    {
        _seen = world.Revision<Deposit>();
        _picture = ImageTexture.CreateFromImage(Now());
        foreach (var ground in grounds)
        {
            ground.SetShaderParameter("dug_map", _picture);
            ground.SetShaderParameter("dug_length", _painter.Width * Relief.Cell);
        }
        rocks.Dig(_painter.Used, true);
    }

    public override void _Process(double delta)
    {
        _waited += delta;
        if (_waited < Pause || world.Revision<Deposit>() == _seen)
        {
            return;
        }
        (_waited, _seen) = (0, world.Revision<Deposit>());
        if (_painter.Refresh(world))
        {
            _picture!.Update(Now());
            rocks.Dig(_painter.Used, false);
        }
    }

    private Image Now() => Image.CreateFromData(_painter.Width, _painter.Height, false, Image.Format.Rg8, _painter.Pixels);
}
