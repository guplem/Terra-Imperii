using Godot;
using Terra.Game.Buildings;
using Terra.Game.Life;
using Terra.Play.Build;
using Terra.Play.Herding;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;
using Flat = System.Numerics.Vector2;

namespace Terra.Game.Tests;

/// <summary>The numbers of the yard in `Pen` are the ones of the model.</summary>
public sealed class SheepYardTests
{
    // A sheep walks over the straw, and its back is lower than the roof.
    private const float Low = 0.25f;
    private const float High = 0.9f;
    private const float Body = 0.2f;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void No_sheep_can_stand_in_a_part_of_the_sheepfold(int turn)
    {
        var model = new Glb(ModelNames.Of(BuildingType.Sheepfold, Civilization.Rome));
        var fit = BuildingModel.Fitted(BuildingType.Sheepfold, Civilization.Rome, model.Whole, model.Box("Roof"), model.Markers);
        var size = (fit * model.Whole).Size;
        var place = new Transform3D(new Basis(Vector3.Up, turn * Mathf.Pi / 2), new(30, 0, 50));
        var pen = FlockView.PenOf(place, fit, new(size.X, size.Z));
        var things = ((string[])["Body", "Interior"]).SelectMany(part => model.Triangles(part))
            .Select(triangle => triangle.Select(point => place * (fit * point)).ToArray())
            .Where(triangle => triangle.Min(point => point.Y) < High && triangle.Max(point => point.Y) > Low)
            .Select(triangle => triangle.Select(point => new Flat(point.X, point.Z)).ToArray()).ToList();

        var free = 0;
        for (var x = -8f; x <= 8; x += 0.2f)
        {
            for (var z = -8f; z <= 8; z += 0.2f)
            {
                var at = new Flat(30 + x, 50 + z);
                if (pen.Covers(at) && pen.IsFree(at))
                {
                    free++;
                    Assert.DoesNotContain(things, thing => Distance(at, thing) < Body);
                }
            }
        }
        Assert.InRange(free * 0.04f, 30, 120);
        Assert.All(Enumerable.Range(0, Pen.Places), i => Assert.True(pen.IsFree(pen.Spot(i))));
    }

    private static float Distance(Flat at, Flat[] thing)
    {
        var sides = Enumerable.Range(0, 3).Select(i => (From: thing[i], To: thing[(i + 1) % 3])).ToArray();
        var turns = sides.Select(side => ((side.To.X - side.From.X) * (at.Y - side.From.Y)) - ((side.To.Y - side.From.Y) * (at.X - side.From.X))).ToArray();
        return turns.All(turn => turn > 0) || turns.All(turn => turn < 0) ? 0 : sides.Min(side =>
        {
            var way = side.To - side.From;
            var share = Math.Clamp(Flat.Dot(at - side.From, way) / Math.Max(way.LengthSquared(), 1e-9f), 0, 1);
            return Flat.Distance(at, side.From + (way * share));
        });
    }
}
