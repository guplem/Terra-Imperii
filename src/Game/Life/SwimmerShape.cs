using Godot;

namespace Terra.Game.Life;

/// <summary>The meshes of the animals that jump out of the water. Each one is one metre long.</summary>
internal static class SwimmerShape
{
    private static readonly Ring[] DolphinBody =
    [
        new(-0.500f, -0.030f, 0.004f, 0.004f, 0.004f), new(-0.490f, -0.030f, 0.017f, 0.011f, 0.012f), new(-0.430f, -0.027f, 0.023f, 0.015f, 0.018f),
        new(-0.395f, -0.014f, 0.044f, 0.040f, 0.032f), new(-0.350f, 0.000f, 0.068f, 0.070f, 0.054f), new(-0.240f, 0.004f, 0.094f, 0.092f, 0.086f),
        new(-0.080f, 0.000f, 0.108f, 0.108f, 0.110f), new(0.080f, 0.000f, 0.094f, 0.100f, 0.096f), new(0.230f, 0.004f, 0.060f, 0.074f, 0.064f),
        new(0.350f, 0.008f, 0.030f, 0.048f, 0.040f), new(0.440f, 0.010f, 0.015f, 0.024f, 0.022f), new(0.490f, 0.010f, 0.004f, 0.006f, 0.006f),
    ];

    private static readonly Ring[] FishBody =
    [
        new(-0.420f, 0.000f, 0.004f, 0.006f, 0.006f), new(-0.400f, 0.000f, 0.026f, 0.030f, 0.030f), new(-0.300f, 0.004f, 0.060f, 0.082f, 0.080f),
        new(-0.120f, 0.004f, 0.078f, 0.122f, 0.124f), new(0.080f, 0.000f, 0.062f, 0.100f, 0.104f), new(0.260f, 0.000f, 0.030f, 0.050f, 0.052f),
        new(0.340f, 0.000f, 0.014f, 0.036f, 0.036f), new(0.380f, 0.000f, 0.003f, 0.030f, 0.030f),
    ];

    public static ArrayMesh Dolphin()
    {
        var (back, side, belly) = (new Color("3f586c"), new Color("8fa6b4"), new Color("eef2f2"));
        var shape = new Shape();

        // A dark back, a grey side that comes down behind the head, and a white belly.
        shape.Body(DolphinBody, 12, 2, (at, up) =>
        {
            var line = 0.30f + (0.45f * Mathf.Sin((at.Z + 0.25f) * 6));
            return belly.Lerp(side, Mathf.SmoothStep(-0.45f, -0.15f, up)).Lerp(back, Mathf.SmoothStep(line - 0.18f, line + 0.12f, up));
        });
        for (var i = -1; i <= 1; i += 2)
        {
            shape.Fin([(new(i * 0.070f, -0.055f, -0.235f), new(i * 0.070f, -0.062f, -0.130f), 0.014f), (new(i * 0.150f, -0.105f, -0.170f), new(i * 0.140f, -0.105f, -0.085f), 0.008f), (new(i * 0.215f, -0.145f, -0.060f), new(i * 0.205f, -0.145f, -0.040f), 0.001f)], Vector3.Up, back);
            shape.Fin([(new(0, 0.010f, 0.405f), new(0, 0.010f, 0.500f), 0.014f), (new(i * 0.080f, 0.010f, 0.445f), new(i * 0.080f, 0.010f, 0.525f), 0.008f), (new(i * 0.165f, 0.010f, 0.530f), new(i * 0.160f, 0.010f, 0.565f), 0.001f)], Vector3.Up, back);
            shape.Fin([(new(i * 0.072f, 0.024f, -0.352f), new(i * 0.072f, 0.024f, -0.334f), 0.006f), (new(i * 0.073f, 0.012f, -0.350f), new(i * 0.073f, 0.012f, -0.336f), 0.006f)], Vector3.Right, new("10161b"));
        }
        shape.Fin([(new(0, 0.085f, -0.060f), new(0, 0.085f, 0.085f), 0.016f), (new(0, 0.140f, 0.000f), new(0, 0.140f, 0.085f), 0.010f), (new(0, 0.190f, 0.075f), new(0, 0.188f, 0.105f), 0.001f)], Vector3.Right, back);
        return shape.Build();
    }

    public static ArrayMesh Fish()
    {
        var (back, belly, fin) = (new Color("4f7a80"), new Color("f0ead8"), new Color("7a9a94"));
        var shape = new Shape();
        shape.Body(FishBody, 10, 1, (_, up) => belly.Lerp(back, Mathf.SmoothStep(-0.2f, 0.6f, up)));
        for (var i = -1; i <= 1; i += 2)
        {
            // The tail stands up, and a dolphin has a flat one.
            shape.Fin([(new(0, 0, 0.330f), new(0, 0, 0.440f), 0.010f), (new(0, i * 0.070f, 0.390f), new(0, i * 0.070f, 0.480f), 0.006f), (new(0, i * 0.150f, 0.510f), new(0, i * 0.145f, 0.550f), 0.001f)], Vector3.Right, fin);
            shape.Fin([(new(i * 0.066f, -0.030f, -0.220f), new(i * 0.066f, -0.050f, -0.170f), 0.004f), (new(i * 0.130f, -0.070f, -0.130f), new(i * 0.120f, -0.090f, -0.090f), 0.001f)], Vector3.Up, fin);
        }
        shape.Fin([(new(0, 0.105f, -0.140f), new(0, 0.085f, 0.100f), 0.008f), (new(0, 0.175f, -0.040f), new(0, 0.120f, 0.130f), 0.001f)], Vector3.Right, fin);
        return shape.Build();
    }
}
