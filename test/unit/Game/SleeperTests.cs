using Godot;
using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Homes;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Nothing in a home goes through a person who lies there, and two people never lie in each other.</summary>
public sealed class SleeperTests
{
    // An adult on the back, as in the animation `Sleep`, from the back to the front.
    private static readonly (string Part, Vector3 Middle, Vector3 Half)[] Body =
    [
        ("head", new(0, 0.23f, -0.74f), new(0.15f, 0.17f, 0.15f)),
        ("trunk", new(0, 0.20f, -0.15f), new(0.20f, 0.14f, 0.40f)),
        ("legs", new(0, 0.21f, 0.42f), new(0.17f, 0.13f, 0.32f)),
    ];

    public static TheoryData<BuildingType, Civilization> AllHomes => [.. Enum.GetValues<BuildingType>().Where(type => BuildingKinds.RoleOf(type) == Role.Home)
        .SelectMany(type => Enum.GetValues<Civilization>().DistinctBy(builders => ModelNames.Of(type, builders)).Select(builders => (type, builders)))];

    [Theory]
    [MemberData(nameof(AllHomes))]
    public void Nothing_goes_through_a_sleeper(BuildingType type, Civilization builders)
    {
        var (model, fit, _, stock) = StockPlaceTests.Read(type, builders);
        var places = new ModelPlaces(model.Markers, fit);

        // The marker of a bed is at the top of its mattress, and a thing of the bed is measured from the floor.
        var floor = places["Store"].Origin.Y;
        var beds = Enumerable.Range(1, places.Count("Bed")).Select(bed => places[$"Bed{bed}"]).Select(bed => bed with { Origin = bed.Origin with { Y = floor } }).ToArray();
        var things = ((string[])["Body", "Interior", "Flame"])
            .SelectMany(part => Pieces([.. StockPlaceTests.Placed(model, fit, part)])).Where(piece => !beds.Any(bed => IsOf(bed, piece))).SelectMany(piece => piece).ToList();
        var goods = StockPlaceTests.Limits(type, builders, false).SelectMany(item => StockPlaceTests.Boxes(stock, builders, item.Good, item.Most, false)).ToList();
        List<string> found = [];
        for (var number = 0; number < BuildingKinds.Of(type, Civilization.Rome).Home!.Beds; number++)
        {
            foreach (var (part, box) in Lying(places, number))
            {
                found.AddRange(things.Where(box.Crosses).Take(1).Select(thing => $"The {part} of person {number} meets the model at {(thing[0] + thing[1] + thing[2]) / 3:0.00}"));
                found.AddRange(goods.Where(good => box.Crosses(good.Box)).Take(1).Select(good => $"The {part} of person {number} meets {good.Good}"));
                found.AddRange(Enumerable.Range(0, number).Where(other => Lying(places, other).Any(theirs => box.Crosses(theirs.Box)))
                    .Select(other => $"The {part} of person {number} meets person {other}"));
            }
        }
        Assert.True(found.Count == 0, $"{ModelNames.Of(type, builders)}\n{string.Join("\n", found)}");
    }

    // A mattress, a blanket or a pillow: a low thing with its middle on the middle line of the bed. A body sinks into it.
    private static bool IsOf(Transform3D bed, List<Vector3[]> piece)
    {
        var points = piece.SelectMany(face => face).Select(point => bed.AffineInverse() * point).ToArray();
        var (low, high) = (points.Aggregate((a, b) => a.Min(b)), points.Aggregate((a, b) => a.Max(b)));
        var middle = (low + high) / 2;
        return Math.Abs(middle.X) < 0.2f && Math.Abs(middle.Z) < 1 && high.Y < 0.7f && high.Z - low.Z < 2.6f;
    }

    // The faces that touch each other, as one thing.
    private static List<List<Vector3[]>> Pieces(List<Vector3[]> faces)
    {
        Dictionary<Vector3I, int> known = [];
        List<int> parent = [];
        int Root(int i)
        {
            while (parent[i] != i)
            {
                i = parent[i] = parent[parent[i]];
            }
            return i;
        }
        int Corner(Vector3 point)
        {
            var key = (Vector3I)(point * 2000).Round();
            if (!known.TryGetValue(key, out var i))
            {
                known[key] = i = parent.Count;
                parent.Add(i);
            }
            return i;
        }
        foreach (var face in faces)
        {
            parent[Root(Corner(face[1]))] = Root(Corner(face[0]));
            parent[Root(Corner(face[2]))] = Root(Corner(face[0]));
        }
        return [.. faces.GroupBy(face => Root(Corner(face[0]))).Select(piece => piece.ToList())];
    }

    private static IEnumerable<(string Part, Box Box)> Lying(ModelPlaces places, int number)
    {
        // A person has the own size, also in a home that is a little smaller.
        var place = HomePlaces.Bed(places, number).Orthonormalized();
        return Body.Select(part => (part.Part, new Box(place * new Transform3D(Basis.Identity, part.Middle), part.Half)));
    }
}
