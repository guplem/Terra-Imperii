using Godot;
using Terra.Game.Buildings;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Visitors walk around the things of a building, and each one stands at an own place.</summary>
public sealed class IndoorsTests
{
    public static TheoryData<BuildingType, Civilization, int> Places => new()
    {
        { BuildingType.Market, Civilization.Rome, 12 },
        { BuildingType.Market, Civilization.Egypt, 12 },
        { BuildingType.Temple, Civilization.Rome, 9 },
        { BuildingType.Temple, Civilization.Egypt, 9 },
    };

    private static (Indoors Inside, Vector3 Door, Vector3[] Works) Read(BuildingType type, Civilization builders, int places)
    {
        var model = new Glb(ModelNames.Of(type, builders));
        var fit = BuildingModel.Fitted(type, builders, model.Whole, model.Box("Roof"), model.Markers);
        Vector3[] corners = [.. ((string[])["Body", "Interior"]).SelectMany(model.Triangles).SelectMany(triangle => triangle).Select(corner => fit * corner)];
        var door = fit * model.Markers["Door"].Origin;
        return (new(corners, door), door, [.. Enumerable.Range(1, places).Select(i => fit * model.Markers[$"Work{i}"].Origin)]);
    }

    // A place can lie exactly on the line between a free part and one that is not.
    private static readonly Vector2[] Edge = [new(0.02f, 0.02f), new(-0.02f, 0.02f), new(0.02f, -0.02f), new(-0.02f, -0.02f)];

    private static Vector2 Flat(Vector3 place) => new(place.X, place.Z);

    [Theory]
    [MemberData(nameof(Places))]
    public void There_is_a_free_way_to_each_place_and_between_them(BuildingType type, Civilization builders, int places)
    {
        var (inside, door, works) = Read(type, builders, places);
        Vector3[] all = [door, .. works];
        foreach (var from in all)
        {
            foreach (var to in all.Where(to => to != from))
            {
                var at = Flat(from);
                foreach (var corner in inside.Route(at, Flat(to)))
                {
                    for (var part = 0f; part <= 1; part += 0.1f)
                    {
                        var place = at.Lerp(corner, part);
                        var isNearEnd = Math.Min((place - Flat(from)).Length(), (place - Flat(to)).Length()) < 0.5f;
                        Assert.True(isNearEnd || Edge.Any(aside => inside.IsFree(place + aside)), $"{from:0.0} to {to:0.0} goes through something at {place:0.0}");
                    }
                    at = corner;
                }
                Assert.Equal(Flat(to), at);
            }
        }
        Assert.All(works, work => Assert.InRange(inside.Floor(Flat(work)), work.Y - 0.2f, work.Y + 0.2f));
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void Nobody_stands_in_another_one(BuildingType type, Civilization builders, int places)
    {
        var (_, _, works) = Read(type, builders, places);
        Assert.All(works, one => Assert.All(works.Where(other => other != one), other => Assert.True((one - other).Length() > 0.75f, $"{one:0.0} and {other:0.0}")));
    }

    [Fact]
    public void A_way_goes_around_a_wall()
    {
        Vector3[] wall = [new(-2, 0, 0), new(2, 0, 0), new(2, 2, 0), new(-2, 0, 0), new(2, 2, 0), new(-2, 2, 0)];
        var inside = new Indoors(wall, new(0, 0, 1));
        var way = inside.Route(new(0, 1), new(0, -1));
        Assert.True(way.Count > 1);
        Assert.All(way.SkipLast(1), corner => Assert.True(Math.Abs(corner.X) > 2, $"{corner}"));
        Assert.Equal([new(1, 1)], inside.Route(new(0, 1), new(1, 1)));

        // Somebody stands on the straight line.
        var around = inside.Route(new(-1, 1), new(1, 1), [new(0, 1)]);
        Assert.True(around.Count > 1 && around.SkipLast(1).All(corner => (corner - new Vector2(0, 1)).Length() > 0.4f), string.Join(' ', around));
    }

    [Theory]
    [InlineData(0, -4)]
    [InlineData(-5, 0)]
    [InlineData(5, -1)]
    [InlineData(1, 4)]
    public void A_visitor_who_leaves_goes_around_the_building(float x, float z)
    {
        Vector3[] floor = [new(-3, 0, -2), new(3, 0, -2), new(3, 0, 2), new(-3, 0, -2), new(3, 0, 2), new(-3, 0, 2)];
        var inside = new Indoors(floor, new(0, 0, 2));
        var (at, goal, steps) = (new Vector2(0, 1.9f), new Vector2(x, z), 0);
        while (at != goal)
        {
            var next = inside.Outside(at, goal);
            Assert.True(++steps <= 4, $"No end at {at}");
            for (var part = 0f; part <= 1; part += 0.05f)
            {
                var place = at.Lerp(next, part);
                Assert.False(Math.Abs(place.X) < 2.9f && Math.Abs(place.Y) < 1.85f, $"{place} is in the building");
            }
            at = next;
        }
    }
}
