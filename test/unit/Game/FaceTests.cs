using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>What stops a camera and a body in a quarry.</summary>
public sealed class FaceTests
{
    private const float ThinWall = 0.3f;
    private const float Room = 0.15f;

    private static readonly Glb Quarry = new("quarry");
    private static readonly Transform3D Fit = BuildingModel.Fitted(BuildingType.BlockQuarry, Civilization.Rome, Quarry.Whole, Quarry.Box("Roof"), Quarry.Markers);

    // The engine turns the triangles of a file around.
    private static readonly Faces Whole = new([.. Quarry.Triangles("Body").SelectMany(triangle => triangle.Reverse()).Select(corner => Fit * corner)]);
    private static readonly Faces Rock = Whole.Thick(ThinWall);

    // The body of the rules is a point, 25 cm from its skin. The front of the rock is not one flat wall.
    [Theory]
    [InlineData(BuildingType.BlockQuarry, "quarry", 4)]
    [InlineData(BuildingType.Quarry, "humble/stone-pit", 1.6f)]
    public void The_rules_stop_a_body_just_before_the_rock_of_the_model(BuildingType type, string file, float half)
    {
        var glb = new Glb(file);
        var fit = BuildingModel.Fitted(type, Civilization.Rome, glb.Whole, glb.Box("Roof"), glb.Markers);
        var rock = new Faces([.. glb.Triangles("Body").SelectMany(triangle => triangle.Reverse()).Select(corner => fit * corner)]).Thick(ThinWall);
        var kind = BuildingKinds.Of(type, Civilization.Rome);
        var line = (kind.Rock - (kind.Depth * SimLand.CellSize / 2)) / 1000f;
        var free = Enumerable.Range(-10, 20).Select(i => rock.FarTo(new(i * half / 10, 0.6f, line), Vector3.Forward) ?? 9).ToArray();
        Assert.InRange(free.Min(), 0.1f, 0.5f);
        Assert.InRange(free.Order().ElementAt(free.Length / 2), 0.1f, 0.8f);
    }

    [Fact]
    public void A_camera_meets_the_rock_but_no_rope_and_no_pole()
    {
        var rope = Fit * new Vector3(1.47f, 3, 4);
        Assert.InRange(Whole.FarTo(rope, Vector3.Forward)!.Value, 1, 4);
        Assert.Null(Rock.FarTo(rope, Vector3.Forward) is { } wall and < 4 ? wall : null);
        var before = new Vector3(-1, 0.6f, 0);
        var far = Rock.FarTo(before, Vector3.Forward)!.Value;
        Assert.InRange(Rock.FarTo(before, Vector3.Forward, Room)!.Value, far - 0.2f, far - 0.1f);

        // From inside, the way out is free.
        var inside = before + (Vector3.Forward * (far + 0.1f));
        Assert.True((Rock.FarTo(inside, Vector3.Back, Room) ?? 9) > 0.5f);
    }

    [Fact]
    public void A_line_along_a_wall_goes_almost_to_its_edge()
    {
        // The eyes are nearly in the plane of the wall, but the wall begins 1.45 m away.
        var wall = new Faces([new(1.45f, 0, 0), new(1.45f, 9, 0), new(9, 0, 0)]);
        var way = new Vector3(2, 0, -0.01f).Normalized();
        Assert.InRange(wall.FarTo(new(0, 1, 0.01f), way)!.Value, 1.9f, 2.1f);
        Assert.InRange(wall.FarTo(new(0, 1, 0.01f), way, Room)!.Value, 1.25f, 1.35f);
    }

    [Fact]
    public void Only_the_near_triangles_stay()
    {
        var from = new Vector3(-1, 0.6f, 0);
        var near = new Faces([]);
        near.Take(Rock, from, 4);
        Assert.Equal(Rock.FarTo(from, Vector3.Forward), near.FarTo(from, Vector3.Forward));
        near.Take(Rock, from + (Vector3.Back * 40), 4);
        Assert.Null(near.FarTo(from, Vector3.Forward));
    }

    [Fact]
    public void A_camera_that_follows_takes_no_new_memory_for_the_triangles()
    {
        // This happens in each picture.
        var near = new Faces([]);
        near.Take(Rock, Vector3.Zero, 6);
        var before = GC.GetAllocatedBytesForCurrentThread();
        near.Take(Rock, new(0.5f, 0, 0), 6);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
