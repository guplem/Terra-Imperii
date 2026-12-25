using Godot;
using Terra.Game.Land;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Water;

/// <summary>
/// Tells the shaders of the ground how wet each place is: dry ground is pale. While the player places a field, the ground
/// also shows it in clear colors. All changes come slowly, as water goes into the earth.
/// </summary>
internal sealed partial class WetGround(SimWorld world, Relief relief, List<ShaderMaterial> materials) : Node
{
    private const float ChangeSeconds = 4;
    private const float RainSeconds = 12;
    private const float HelpSeconds = 0.25f;

    private byte[] _river = [];
    private byte[] _fertile = [];
    private byte[] _wet = [];
    private ImageTexture? _map;
    private IReadOnlyList<Cell> _canals = [];
    private long _seen = -1;
    private float _change = 1;
    private float? _rain;
    private float _help;

    /// <summary>The player chooses the place of a field or a canal.</summary>
    public bool IsHelp { get; set; }

    /// <summary>One more material that shows the wet ground.</summary>
    public void Paint(ShaderMaterial material)
    {
        materials.Add(material);
        material.SetShaderParameter("wet_map", _map!);
        material.SetShaderParameter("wet_change", _change);
        material.SetShaderParameter("rain", _rain ?? 1);
    }

    /// <summary>Looks at the whole land. Another thread does it before the ground is on the screen.</summary>
    public WetGround Prepare()
    {
        var size = relief.Size;
        var kind = WaterPlaces.Of(WaterPlaceType.River);
        _river = new byte[size * size];
        Parallel.For(0, _river.Length, i =>
        {
            var (x, z) = (((i % size) - Relief.Border) * 2_000, ((i / size) - Relief.Border) * 2_000);
            _river[i] = Byte(kind.At(relief.Land.FreshWaterDistance(x, z)));
        });
        _fertile = Fertile(relief);
        _wet = _river;
        _map = ImageTexture.CreateFromImage(Picture(_wet, _wet));
        return this;
    }

    // Not in the other thread, because two threads must not change one material.
    public override void _Ready() => Give("wet_map", _map!);

    public override void _Process(double delta)
    {
        Follow();
        if (_change < 1)
        {
            _change = Mathf.Min(1, _change + ((float)delta / ChangeSeconds));
            Give("wet_change", Mathf.SmoothStep(0, 1, _change));
        }
        var rain = Climate.Of(world).Rain(world.Now) / (float)Climate.Enough;
        if (rain != _rain)
        {
            // Nobody saw the ground before the first picture.
            _rain = _rain is { } last ? Mathf.MoveToward(last, rain, (float)delta / RainSeconds) : rain;
            Give("rain", _rain.Value);
        }
        var help = Mathf.MoveToward(_help, IsHelp ? 1 : 0, (float)delta / HelpSeconds);
        if (help != _help)
        {
            _help = help;
            Give("water_help", help);
        }
    }

    private void Follow()
    {
        // One change must end before the next one begins, or the ground jumps.
        if (world.Revision<Channel>() == _seen || _change < 1)
        {
            return;
        }
        var isFirst = _seen < 0;
        _seen = world.Revision<Channel>();
        var canals = WaterPlaces.Canals(world);
        if (canals.SequenceEqual(_canals))
        {
            return;
        }
        _canals = canals;
        var next = (byte[])_river.Clone();
        var kind = WaterPlaces.Of(WaterPlaceType.Canal);
        var reach = kind.Reach / 2_000;
        for (var i = 0; i < canals.Count; i++)
        {
            var (column, row) = (canals[i].C + Relief.Border, canals[i].R + Relief.Border);
            for (var r = row - reach; r <= row + reach; r++)
            {
                for (var c = column - reach; c <= column + reach; c++)
                {
                    // From the middle of the cell to the corner.
                    var apart = new Vector2(c - column - 0.5f, r - row - 0.5f).Length() * 2_000;
                    var place = (r * relief.Size) + c;
                    next[place] = Math.Max(next[place], Byte(kind.At((long)apart)));
                }
            }
        }
        _map!.Update(Picture(isFirst ? next : _wet, next));
        (_wet, _change) = (next, isFirst ? 1 : 0);
        Give("wet_change", _change);
    }

    private void Give(string name, Variant value)
    {
        foreach (var material in materials)
        {
            material.SetShaderParameter(name, value);
        }
    }

    private static byte Byte(int percent) => (byte)(percent * 255 / 100);

    // The green of the grass has more in it than the soil, so the help for a field cannot use it.
    internal static byte[] Fertile(Relief relief)
    {
        var (size, land) = (relief.Size, relief.Land);
        var fertile = new float[size * size];
        Parallel.For(0, land.Rows + 1, row =>
        {
            for (var column = 0; column <= land.Columns; column++)
            {
                fertile[((row + Relief.Border) * size) + column + Relief.Border] = land.FertilityAt(column * 2_000, row * 2_000) / 100f;
            }
        });
        Distances.Blur(fertile, size, 3);
        return LandTextures.Bytes(fertile);
    }

    private Image Picture(byte[] before, byte[] after)
    {
        var bytes = new byte[before.Length * 3];
        for (var i = 0; i < before.Length; i++)
        {
            (bytes[i * 3], bytes[(i * 3) + 1], bytes[(i * 3) + 2]) = (before[i], after[i], _fertile[i]);
        }
        return Image.CreateFromData(relief.Size, relief.Size, false, Image.Format.Rgb8, bytes);
    }
}
