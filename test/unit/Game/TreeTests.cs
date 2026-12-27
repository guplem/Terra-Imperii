using Godot;
using Terra.Game.Land;
using Terra.Play.Details;
using Terra.Play.Pictures;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A tree next to the camera has many leaves, and nobody sees when it gets them.</summary>
public sealed class TreeTests
{
    // The part of the trees with all leaves, of all trees up to 48 m, when they stand evenly.
    private const float NearPart = NearLeaves.Whole * NearLeaves.Whole / (NearLeaves.End * NearLeaves.End);

    // Before it had leaves of its own, an oak had 960 triangles up to 48 m. Some views of a dense wood were then already near
    // the limit of `scripts/capture.ts`. `Scatter.Around` draws fewer tiles now, and that pays for the small rest.
    private const int Most = 1000;

    public static TheoryData<string> All => [.. Enum.GetNames<TreeShape>()];

    [Theory]
    [MemberData(nameof(All))]
    public void Only_a_near_tree_costs_many_triangles(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var sizes = Enumerable.Range(0, TreeMeshes.Details).Select(detail => TreeMeshes.Shape(shape, detail).Faces.Count / 3).ToArray();
        Assert.InRange((sizes[0] * NearPart) + (sizes[1] * (1 - NearPart)), 0, Most);

        // Far away, the second detail has small groups of leaves instead, and it is as heavy as the one before it.
        Assert.InRange(sizes[0], sizes[1] * 2, 1800);
        Assert.InRange(sizes[1], 280, 770);
        Assert.InRange(sizes[2], 0, 650);
        Assert.InRange(sizes[3], 0, 110);
        Assert.InRange(sizes[4], 0, 30);

        // A wood shows thousands of these at one time.
        Assert.InRange(sizes[5], 2, sizes[4]);
        Assert.InRange(sizes[6], 2, 14);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_shadow_of_a_tree_costs_less_when_it_is_farther(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var (near, middle) = (Size(shape, TreeMeshes.Shadow), Size(shape, TreeMeshes.MiddleShadow));
        Assert.InRange(near, 0, 110);
        Assert.InRange(middle, 0, near * 0.9f);
    }

    private static int Size(TreeShape shape, int detail) => TreeMeshes.Shape(shape, detail).Faces.Count / 3;

    [Theory]
    [MemberData(nameof(All))]
    public void A_tree_keeps_its_outline_and_its_color_when_it_comes_near(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        IsLike(Leaves(shape, 0), Leaves(shape, 1), 0.45f, 0.02f);
        IsLike(Leaves(shape, 1), Leaves(shape, 2), 0.55f, 0.05f);
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_leaves_of_a_farther_tree_stay_when_it_comes_near(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var near = TreeMeshes.Shape(shape, 0).Points.ToHashSet();

        // The last points of the mesh are the leaves. Each one is a triangle, and its first point is also in
        // the near leaf.
        var tips = TreeMeshes.Shape(shape, 1).Points.Reverse().Chunk(3).Take(100).Select(leaf => leaf[^1]).ToList();
        Assert.Equal(100, tips.Distinct().Count());
        Assert.All(tips, tip => Assert.Contains(tip, near));
    }

    [Theory]
    [MemberData(nameof(All))]
    public void The_cut_of_a_stump_fits_its_foot(string name)
    {
        var shape = Enum.Parse<TreeShape>(name);
        var (aside, radius) = TreeMeshes.TrunkAt(shape, StumpMeshes.Cut);
        var stump = StumpMeshes.StumpShape(shape);
        var bark = stump.Points.Where((_, i) => stump.Colors[i].A == 0).ToList();
        var rim = stump.Points.Where((point, i) => stump.Colors[i].A > 0 && new Vector2(point.X, point.Z).DistanceTo(aside) > radius * 0.99f).ToList();
        Assert.NotEmpty(rim);
        Assert.All(rim, corner => Assert.InRange(bark.Min(point => point.DistanceTo(corner)), 0, 0.065f));
    }

    // The crown can be so much nearer than the foot of its tree, when the camera looks down.
    private const float High = 13;

    [Theory]
    [InlineData(Quality.Low)]
    [InlineData(Quality.Medium)]
    [InlineData(Quality.High)]
    public void The_near_look_ends_before_a_tree_changes_to_the_plain_shader(Quality quality)
    {
        var reach = PictureDetails.Of(quality).PlantReach;
        var look = NearLeaves.LookAt(reach);
        Assert.InRange(look.X, 1, look.Y - 1);
        Assert.InRange(look.Y, 1, (NearLeaves.End * reach * (1 - DetailGroup.Margin)) - High);
    }

    private static void IsLike(List<(Vector3[] Points, Color Color)> near, List<(Vector3[] Points, Color Color)> next, float room, float tone)
    {
        foreach (var way in (Vector3[])[Vector3.Up, Vector3.Down, Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward])
        {
            Assert.InRange(near.Max(face => Reach(face, way)) - next.Max(face => Reach(face, way)), -room, room);
        }
        var (now, before) = (Average(near), Average(next));
        Assert.InRange(now.R - before.R, -tone, tone);
        Assert.InRange(now.G - before.G, -tone, tone);
        Assert.InRange(now.B - before.B, -tone, tone);
    }

    [Fact]
    public void The_leaves_of_a_cypress_stand_and_the_ones_of_an_ash_hang()
    {
        Assert.InRange(Rise(TreeShape.Cypress), 0.9f, 1);
        Assert.InRange(Rise(TreeShape.Ash), -1, -0.3f);
    }

    // The middle direction of the leaves, from the root to the tip: 1 is up. The last points of the mesh are the leaves,
    // and a pointed leaf has a tip, two corners and a root.
    private static float Rise(TreeShape shape)
    {
        var points = TreeMeshes.Shape(shape, 0).Points;
        return Enumerable.Range(1, 300).Average(i => (points[^(i * 4)] - points[^((i * 4) - 3)]).Normalized().Y);
    }

    private static float Reach((Vector3[] Points, Color Color) face, Vector3 way) => face.Points.Max(point => point.Dot(way));

    private static List<(Vector3[] Points, Color Color)> Leaves(TreeShape shape, int detail)
    {
        var sculpt = TreeMeshes.Shape(shape, detail);
        return
        [
            .. sculpt.Faces.Chunk(3).Where(face => face.All(i => sculpt.Colors[i].A > 0.5f))
                .Select(face => (face.Select(i => sculpt.Points[i]).ToArray(), (sculpt.Colors[face[0]] + sculpt.Colors[face[1]] + sculpt.Colors[face[2]]) / 3)),
        ];
    }

    private static Color Average(List<(Vector3[] Points, Color Color)> faces)
    {
        var (sum, all) = (new Color(0, 0, 0), 0f);
        foreach (var (points, color) in faces)
        {
            var area = (points[1] - points[0]).Cross(points[2] - points[0]).Length();
            (sum, all) = (sum + (color * area), all + area);
        }
        return sum / all;
    }
}
