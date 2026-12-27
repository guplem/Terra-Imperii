using Godot;
using Terra.Game.Shell;

namespace Terra.Game.World;

/// <summary>
/// The sun, the moon, the sky and the color of the air. It reads the time in each frame and gives it to every shader,
/// as `global uniform` values. `World/air.gdshaderinc` explains them.
/// </summary>
public sealed partial class DayLight(WorldClock clock) : Node3D
{
    private const float MoonLight = 0.5f;
    private static readonly Color MoonColor = new("9cb6ff");

    // One light is the sun and then the moon. It changes its place when it gives no light, so nobody sees the change.
    private readonly DirectionalLight3D _light = new()
    {
        LightAngularDistance = 0,
        ShadowEnabled = true,
        ShadowBlur = 1.7f,
        ShadowNormalBias = 1.5f,
        ShadowOpacity = 0.94f,
        DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
        DirectionalShadowBlendSplits = false,
        DirectionalShadowFadeStart = 0.85f,
    };

    private readonly Godot.Environment _air = new()
    {
        BackgroundMode = Godot.Environment.BGMode.Color,
        AmbientLightSource = Godot.Environment.AmbientSource.Color,
        ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
        TonemapMode = Godot.Environment.ToneMapper.Filmic,
        TonemapWhite = 2.2f,
        SsaoEnabled = true,
        SsaoRadius = 2.2f,
        SsaoIntensity = 1.6f,
        FogEnabled = true,
        FogMode = Godot.Environment.FogModeEnum.Depth,
        FogDepthEnd = LastHaze,
        FogDepthCurve = 0.75f,
        FogSkyAffect = 0,
        GlowEnabled = true,
        GlowIntensity = 0.4f,
        GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
        GlowHdrThreshold = 1.25f,
        GlowHdrScale = 1.2f,
        AdjustmentEnabled = true,
        AdjustmentContrast = 1.04f,
    };

    private const float LastHaze = 4600;

    private static Task<ImageTexture>? _clouds;

    // The height of the eye, in metres, where one picture of the shadows takes the place of four.
    private const float HighestSplit = 24;

    // The height of the eye over the ground, in metres, where the four pictures of the shadows begin to blend. The space
    // between the two numbers stops a change at each step.
    private const float BlendsBelow = 7;
    private const float BlendsUntil = 9;
    private readonly ShaderMaterial _sky = new();

    public DayLight()
        : this(new(null))
    {
    }

    /// <summary>The time that the screen shows now.</summary>
    public WorldTime Now { get; private set; } = clock.Now();

    /// <summary>0 by day and 1 at night. It follows the light, not the clock.</summary>
    public float Night { get; private set; }

    /// <summary>0 with no snow, and 1 in the middle of the winter.</summary>
    public float Winter => Seasons.Winter(Now.Year);

    /// <summary>The gold of the leaves that fall, now, from 0 to 1.</summary>
    public float Gilded => Seasons.Gilded(Now.Year);

    /// <summary>The direction from the ground to the sun or the moon, and the distance from the camera that has shadows.</summary>
    public (Vector3 To, float Reach) Light => (_light.GlobalBasis.Z, _light.DirectionalShadowMaxDistance);

    /// <summary>The height of the ground at a place.</summary>
    public Func<float, float, float> Ground { get; set; } = (_, _) => 0;

    /// <summary>The picture of the clouds. It is the same in each city, and another thread makes it once.</summary>
    public static Task<ImageTexture> Clouds() => _clouds ??= Beside.Run(() =>
    {
        using var noise = new FastNoiseLite { Seed = 5, Frequency = 0.016f, FractalOctaves = 4 };
        var clouds = noise.GetSeamlessImage(256, 256);
        clouds.Convert(Image.Format.Rgba8);
        clouds.GenerateMipmaps();
        return ImageTexture.CreateFromImage(clouds);
    });

    public override void _Ready()
    {
        AddChild(_light);
        AddChild(new WorldEnvironment { Environment = _air });
        _sky.Shader = GD.Load<Shader>("res://World/sky.gdshader");
        _sky.SetShaderParameter("clouds", Clouds().Result);
        AddChild(new MeshInstance3D
        {
            Mesh = WholeScreen(),
            MaterialOverride = _sky,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(Vector3.One * -1e5f, Vector3.One * 2e5f),
        });
        Show(Now);
    }

    public override void _Process(double delta)
    {
        clock.Advance(delta);
        Now = clock.Now();
        Show(Now);
    }

    private void Show(WorldTime now)
    {
        var colors = DayColors.At(now.Hour);
        var sun = SkyPath.Sun(now.Hour, Winter);
        var moon = SkyPath.Moon(now.Hour);
        Night = now.Hour < 12 ? 1 - Mathf.SmoothStep(4.2f, 5.6f, now.Hour) : Mathf.SmoothStep(19.7f, 21.0f, now.Hour);
        var moonlight = MoonLight * (now.Hour < 12 ? 1 - Mathf.SmoothStep(3.6f, 4.6f, now.Hour) : Mathf.SmoothStep(20.25f, 21.5f, now.Hour));
        var isSun = moonlight <= 0;
        var from = SkyPath.Lifted(isSun ? sun : moon, isSun ? 10 : 20);
        _light.LookAtFromPosition(from, Vector3.Zero, Vector3.Up);
        _light.LightColor = isSun ? new(colors.Sun, 1) : MoonColor;
        _light.LightEnergy = isSun ? colors.Sun.A * Mathf.SmoothStep(4.6f, 5.4f, now.Hour) * Mathf.Lerp(1, 0.9f, Winter) : moonlight;
        _light.LightSpecular = isSun ? Mathf.Lerp(0.55f, 0.25f, Mathf.SmoothStep(0.08f, 0.35f, sun.Y)) : 1.6f;
        _light.ShadowOpacity = isSun ? 0.94f : 0.8f;
        _air.AmbientLightColor = new(colors.Shade, 1);
        _air.AmbientLightEnergy = colors.Shade.A;
        _air.AdjustmentSaturation = colors.Saturation;
        ShowSky(now, colors, sun, moon);
        FitToCamera(colors);
    }

    private void ShowSky(WorldTime now, DayColors colors, Vector3 sun, Vector3 moon)
    {
        static Vector3 Three(Color color) => new(color.R, color.G, color.B);
        static Vector4 Four(Color color) => new(color.R, color.G, color.B, color.A);
        Give("sky_top", Three(colors.Top));
        Give("sky_middle", Three(colors.Middle));
        Give("sky_low", Three(colors.Low));
        Give("sky_glow", Four(colors.Glow));
        Give("sun_way", sun);
        Give("moon_way", moon);
        Give("night", Night);
        Give("season", now.Year);
        Give("cloud_drift", (float)(now.Elapsed % 1000 * WorldClock.NormalDay));
        _sky.SetShaderParameter("cloud_bright", Three(colors.CloudBright));
        _sky.SetShaderParameter("cloud_dark", Three(colors.CloudDark));
        _sky.SetShaderParameter("halo", Four(colors.Halo));
    }

    private void FitToCamera(DayColors colors)
    {
        // From far, the shadows must reach far. From near, they must be sharp.
        var eye = GetViewport().GetCamera3D()?.GlobalPosition.Y ?? 0;
        _light.DirectionalShadowMaxDistance = Mathf.Clamp(130 + (eye * 2.6f), 150, 1300) * Picture.Details.ShadowReach;
        _air.SsaoEnabled = Picture.Details.HasSoftCorners;

        // The sun draws the city again for each picture of the shadows. From above, all places are at almost the same
        // distance, so one picture is as sharp as four. That takes away a quarter of all triangles of a town.
        // A part of four pictures has half the points in each direction. So before the change, the nearest part grows to
        // half of the way: there both kinds are equally sharp, and nobody sees the change.
        var isFour = _light.DirectionalShadowMode == DirectionalLight3D.ShadowMode.Parallel4Splits;
        _light.DirectionalShadowMode = eye < (isFour ? HighestSplit : HighestSplit * 0.94f)
            ? DirectionalLight3D.ShadowMode.Parallel4Splits
            : DirectionalLight3D.ShadowMode.Orthogonal;

        // Each picture has its own small error, so the shadow below a roof is wider in one than in the next one. A person
        // who walks sees it change on the whole wall in one step. The blend costs about 1 ms of each picture at High, so
        // only the eyes near the ground get it. The low quality is for slow computers, so it has no blend.
        var over = GetViewport().GetCamera3D()?.GlobalPosition is { } place ? place.Y - Ground(place.X, place.Z) : HighestSplit;
        _light.DirectionalShadowBlendSplits = Picture.Details.HasSoftShadowSteps && over < (_light.DirectionalShadowBlendSplits ? BlendsUntil : BlendsBelow);

        // One picture is about twice as deep, and the space that stops false shadows grows with the depth. With the same
        // value, the shadows of small things such as a cart go away.
        _light.ShadowBias = _light.DirectionalShadowMode == DirectionalLight3D.ShadowMode.Orthogonal ? 0.04f : 0.1f;
        var high = Mathf.SmoothStep(HighestSplit * 0.68f, HighestSplit * 0.94f, eye);
        _light.DirectionalShadowSplit1 = Mathf.Lerp(0.1f, 0.5f, high);
        _light.DirectionalShadowSplit2 = Mathf.Lerp(0.2f, 0.97f, high);
        _light.DirectionalShadowSplit3 = Mathf.Lerp(0.5f, 0.985f, high);

        // From far, the player wants to read the map, so the haze begins behind it.
        var begin = Mathf.Lerp(260, 120, colors.Haze) + (eye * 1.5f);
        var strength = Mathf.Lerp(0.8f, 1, colors.Haze);
        Give("haze_reach", new Vector4(begin, LastHaze, strength, colors.Mist * Mathf.Lerp(1, 0.4f, Mathf.Clamp((eye - 150) / 400, 0, 1))));

        // Other materials use the fog of Godot, with one color for all directions.
        _air.FogDepthBegin = begin;
        _air.FogDensity = strength;
        _air.FogLightColor = colors.Low.Lerp(colors.Middle, 0.3f).LinearToSrgb();
    }

    private static void Give(StringName name, Variant value) => RenderingServer.GlobalShaderParameterSet(name, value);

    // One triangle that is larger than the screen.
    private static ArrayMesh WholeScreen()
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(-1, -1, 0), new(3, -1, 0), new(-1, 3, 0) };
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
