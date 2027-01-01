using Godot;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Land;

/// <summary>The pictures that the shaders of the land read. One pixel is one corner.</summary>
internal sealed class LandTextures
{
    private const int NoiseSize = 256;
    private readonly Relief _relief;
    private readonly Vector2[] _flow;

    // They are the same for each land.
    private static readonly Lazy<ImageTexture> Soft = new(PaintNoise);
    private static readonly Lazy<ImageTexture> Small = new(PaintRipples);

    private readonly LandCharacter _look;

    public LandTextures(Relief relief, GroundKinds kinds, LandCharacter look)
    {
        (_relief, _look, _flow) = (relief, look, new Vector2[relief.Size * relief.Size]);
        Ground = PaintGround(kinds);
        Kinds = Picture(Image.Format.Rgba8, Mix(kinds.Bare, kinds.High, kinds.Light, kinds.Gravel), relief.Size);
        (Shape, Flow) = PaintWater();
        (Noise, Ripples) = (Soft.Value, Small.Value);
        FordBed = PaintFords();
    }

    /// <summary>Red is sand, green is stone, blue is the distance to the water (1 is 16 metres) and alpha is how green the grass is.</summary>
    public ImageTexture Ground { get; }

    /// <summary>Red is dry earth, green is high grass, blue is the light of a ridge or a valley, and alpha is the stones of a hill.</summary>
    public ImageTexture Kinds { get; }

    /// <summary>
    /// Red is the depth of the water in metres, negative on dry ground. Green is the height of the ground. Blue is 1 over a
    /// river and goes to 0 far from it, and the mist uses it. Alpha is the depth that gives the water
    /// its color: see <see cref="WaterShapes.SeenBed"/>.
    /// </summary>
    public ImageTexture Shape { get; }

    /// <summary>Red and green are the direction of the river, blue is the distance to the shore, alpha is 1 in a river.</summary>
    public ImageTexture Flow { get; }

    /// <summary>Four soft noises that repeat with no seam.</summary>
    public ImageTexture Noise { get; }

    public ImageTexture Ripples { get; }

    /// <summary>1 on the stones of a ford, and 0 around it. See `fords.gdshaderinc`.</summary>
    public ImageTexture FordBed { get; }

    /// <summary>The direction of the river at each corner, or zero.</summary>
    public IReadOnlyList<Vector2> FlowWays => _flow;

    /// <summary>Tells all shaders the shape of the land and which area the pictures cover. The mist needs it on every thing.</summary>
    public void Share()
    {
        RenderingServer.GlobalShaderParameterSet("shape_map", Shape);
        RenderingServer.GlobalShaderParameterSet("mist_noise", Noise);
        RenderingServer.GlobalShaderParameterSet("map_origin", (-Relief.Border - 0.5f) * Relief.Cell);
        RenderingServer.GlobalShaderParameterSet("map_length", _relief.Size * Relief.Cell);
    }

    /// <summary>Gives a material the pictures.</summary>
    public void Give(ShaderMaterial material)
    {
        material.SetShaderParameter("ground_map", Ground);
        material.SetShaderParameter("kind_map", Kinds);
        material.SetShaderParameter("flow_map", Flow);
        material.SetShaderParameter("noise_map", Noise);
        material.SetShaderParameter("ripple_map", Ripples);
        foreach (var (name, color) in (ReadOnlySpan<(string, Tint)>)[("lush", _look.Lush), ("meadow", _look.Meadow), ("dry", _look.Dry), ("earth", _look.Earth), ("rock", _look.Rock)])
        {
            material.SetShaderParameter($"{name}_color", new Vector3(color.Red, color.Green, color.Blue) / 255);
        }
        material.SetShaderParameter("ford_map", FordBed);
    }

    private ImageTexture PaintGround(GroundKinds kinds)
    {
        var size = _relief.Size;
        var (sand, stone) = (new float[size * size], new float[size * size]);
        var bank = new float[size * size];
        Parallel.For(0, size, row =>
        {
            for (var column = 0; column < size; column++)
            {
                var place = (row * size) + column;
                (sand[place], stone[place]) = GroundOf(column - Relief.Border, row - Relief.Border);
            }
        });
        var toWater = Distances.To(size, size, i => _relief.Depth((i % size) - Relief.Border, (i / size) - Relief.Border) > 0);
        for (var i = 0; i < bank.Length; i++)
        {
            bank[i] = Mathf.Min(toWater[i] / 16, 1);
        }
        Distances.Blur(sand, size, 1);
        Distances.Blur(stone, size, 1);
        Distances.Blur(bank, size, 1);
        return Picture(Image.Format.Rgba8, Mix(Bytes(sand), Bytes(stone), Bytes(bank), kinds.Green), size);
    }

    private (float Sand, float Stone) GroundOf(int column, int row)
    {
        var land = _relief.Land;
        if (column >= 0 && row >= 0 && column <= land.Columns && row <= land.Rows)
        {
            var ground = land.GroundAt(column * SimLand.CellSize, row * SimLand.CellSize);
            return (ground is Terra.Sim.Terrain.Ground.Sand or Terra.Sim.Terrain.Ground.Sea ? 1 : 0, ground == Terra.Sim.Terrain.Ground.Stone ? 1 : 0);
        }
        return (1 - Mathf.SmoothStep(1.2f, 1.9f, _relief.Height(column, row)), 0);
    }

    private (ImageTexture Shape, ImageTexture Flow) PaintWater()
    {
        var size = _relief.Size;
        var (depth, height, wet) = (new float[size * size], new float[size * size], new bool[size * size]);
        for (var i = 0; i < wet.Length; i++)
        {
            var (column, row) = ((i % size) - Relief.Border, (i / size) - Relief.Border);
            (depth[i], height[i]) = (_relief.Depth(column, row), _relief.Height(column, row));
            wet[i] = depth[i] > 0;
        }
        WaterShapes.ContinueShore(depth, height, size);
        var shore = Distances.To(size, size, i => !wet[i]);

        // A river is never as wide as the sea, so its flow goes to the nearest wide water.
        var along = Distances.Along(size, i => shore[i] > 16, wet);
        var (east, south, river) = (new float[wet.Length], new float[wet.Length], new float[wet.Length]);
        for (var i = 0; i < wet.Length; i++)
        {
            if (along[i] is 0 or Distances.Unreached)
            {
                continue;
            }
            river[i] = Mathf.SmoothStep(8, 24, along[i]);
            float Slope(int step) =>
                i - step < 0 || i + step >= wet.Length || along[i - step] == Distances.Unreached || along[i + step] == Distances.Unreached
                    ? 0
                    : along[i - step] - along[i + step];
            (east[i], south[i]) = (Slope(1), Slope(size));
        }
        Distances.Blur(east, size, 3);
        Distances.Blur(south, size, 3);
        Distances.Blur(river, size, 1);
        var toRiver = Distances.To(size, size, i => river[i] > 0.3f);
        var inside = new float[wet.Length];
        for (var i = 0; i < wet.Length; i++)
        {
            inside[i] = river[i] > 0.5f ? Mathf.SmoothStep(2, 7, shore[i]) : 0;
            var flow = _flow[i] = new Vector2(east[i], south[i]).Normalized();
            (east[i], south[i]) = ((flow.X * 0.5f) + 0.5f, (flow.Y * 0.5f) + 0.5f);
            shore[i] = Mathf.Min(shore[i] / 64, 1);
        }
        Distances.Blur(shore, size, 1);
        var seen = WaterShapes.SeenBed(depth, inside, size);
        var shape = new Half[size * size * 4];
        for (var i = 0; i < wet.Length; i++)
        {
            (shape[i * 4], shape[(i * 4) + 1]) = ((Half)depth[i], (Half)height[i]);
            (shape[(i * 4) + 2], shape[(i * 4) + 3]) = ((Half)Mathf.Exp(-toRiver[i] / 38), (Half)seen[i]);
        }
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(shape.AsSpan()).ToArray();
        return (Picture(Image.Format.Rgbah, bytes, size), Picture(Image.Format.Rgba8, Mix(Bytes(east), Bytes(south), Bytes(shore), Bytes(river)), size));
    }

    private ImageTexture PaintFords()
    {
        var size = _relief.Size;
        var (bytes, clay, ore) = (new byte[size * size], new float[size * size], new float[size * size]);
        var land = _relief.Land;
        for (var i = 0; i < land.Columns * land.Rows; i++)
        {
            var (column, row) = (i % land.Columns, i / land.Columns);
            var (at, ground) = (((row + Relief.Border) * size) + column + Relief.Border, land.GroundAt(column * SimLand.CellSize, row * SimLand.CellSize));
            // Ore lies bare like clay, and it is darker.
            clay[at] = ground is Terra.Sim.Terrain.Ground.Clay or Terra.Sim.Terrain.Ground.Ore ? 1 : 0;
            ore[at] = ground is Terra.Sim.Terrain.Ground.Ore ? 1 : 0;
        }
        Distances.Blur(clay, size, 1);
        Distances.Blur(ore, size, 1);
        foreach (var ford in _relief.Fords)
        {
            var (column, row) = ((int)(ford.Middle.X / Relief.Cell) + Relief.Border, (int)(ford.Middle.Y / Relief.Cell) + Relief.Border);
            const int around = 18;
            for (var i = 0; i < (2 * around + 1) * (2 * around + 1); i++)
            {
                var (c, r) = (column - around + (i % (2 * around + 1)), row - around + (i / (2 * around + 1)));
                var at = ford.From(new System.Numerics.Vector2(c - Relief.Border, r - Relief.Border) * Relief.Cell);
                var share = Mathf.Min((ford.Reach + 2.5f - Mathf.Abs(at.X)) / 2.5f, (ford.Along + 2.5f + Relief.FordBend(ford, at) - Mathf.Abs(at.Y)) / 4);
                bytes[(r * size) + c] = Math.Max(bytes[(r * size) + c], (byte)(Mathf.Clamp(share, 0, 1) * 255));
            }
        }
        var (red, rust) = (Bytes(clay), Bytes(ore));
        return Picture(Image.Format.Rgb8, [.. Enumerable.Range(0, size * size).SelectMany(i => new[] { bytes[i], red[i], rust[i] })], size);
    }

    private static ImageTexture PaintNoise()
    {
        var channels = new float[4][];
        for (var i = 0; i < 4; i++)
        {
            using var noise = new FastNoiseLite { Seed = 31 + i, Frequency = 0.022f + (i * 0.009f), FractalOctaves = 3 };
            using var image = noise.GetSeamlessImage(NoiseSize, NoiseSize);
            image.Convert(Image.Format.L8);
            channels[i] = [.. image.GetData().Select(value => value / 255f)];
        }
        return Picture(Image.Format.Rgba8, Mix(Bytes(channels[0]), Bytes(channels[1]), Bytes(channels[2]), Bytes(channels[3])), NoiseSize, true);
    }

    private static ImageTexture PaintRipples()
    {
        using var noise = new FastNoiseLite { Seed = 9, Frequency = 0.02f, FractalOctaves = 3, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
        var image = noise.GetSeamlessImage(NoiseSize, NoiseSize);
        image.Convert(Image.Format.Rgba8);
        image.BumpMapToNormalMap(9);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>The values from 0 to 1 as bytes from 0 to 255.</summary>
    public static byte[] Bytes(float[] values)
    {
        var bytes = new byte[values.Length];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)Mathf.Clamp((values[i] * 255) + 0.5f, 0, 255);
        }
        return bytes;
    }

    // The four lists become the four colors of one picture.
    private static byte[] Mix(byte[] red, byte[] green, byte[] blue, byte[] alpha)
    {
        var bytes = new byte[red.Length * 4];
        for (var i = 0; i < red.Length; i++)
        {
            (bytes[i * 4], bytes[(i * 4) + 1]) = (red[i], green[i]);
            (bytes[(i * 4) + 2], bytes[(i * 4) + 3]) = (blue[i], alpha[i]);
        }
        return bytes;
    }

    private static ImageTexture Picture(Image.Format format, byte[] bytes, int size, bool small = false)
    {
        var image = Image.CreateFromData(size, size, false, format, bytes);
        if (small)
        {
            image.GenerateMipmaps();
        }
        return ImageTexture.CreateFromImage(image);
    }
}
