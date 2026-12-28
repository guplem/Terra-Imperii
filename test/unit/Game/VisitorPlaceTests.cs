using Godot;
using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>When a temple is full, each person who prays has room. Nobody stands in a column, in a step or in another person.</summary>
public sealed class VisitorPlaceTests
{
    // A soft edge of the clothes can touch.
    private const float Step = 0.06f;

    public static TheoryData<BuildingType, Civilization> AllTemples => [.. Enum.GetValues<Civilization>()
        .SelectMany(builders => PeopleKinds.Of(builders).Buildings.Where(type => BuildingKinds.RoleOf(type) == Role.Temple).Select(type => (type, builders)))
        .DistinctBy(item => (item.type, ModelNames.Of(item.type, item.builders)))];

    [Theory]
    [MemberData(nameof(AllTemples))]
    public void Each_person_who_prays_has_an_own_place(BuildingType type, Civilization builders)
    {
        var (model, fit, _, _) = StockPlaceTests.Read(type, builders);
        var places = new ModelPlaces(model.Markers, fit);
        var things = ((string[])["Body", "Interior", "Roof"]).SelectMany(part => StockPlaceTests.Placed(model, fit, part)).ToList();
        var most = BuildingKinds.Of(type, builders).Guests!.Places;
        Assert.True(places.Count("Work") >= most, $"{most} people come, and there are {places.Count("Work")} places.");
        var people = Enumerable.Range(1, most).Select(number => Body(places[$"Work{number}"])).ToArray();
        List<string> found = [];
        for (var i = 0; i < most; i++)
        {
            foreach (var part in people[i])
            {
                found.AddRange(things.Where(part.Crosses).Take(1).Select(thing => $"{i + 1} at {part.Middle:0.00} stands in the model at {(thing[0] + thing[1] + thing[2]) / 3:0.00}"));
                found.AddRange(Enumerable.Range(i + 1, most - i - 1).Where(other => people[other].Any(part.Crosses)).Select(other => $"{i + 1} at {part.Middle:0.00} touches {other + 1}"));
            }
            var foot = places[$"Work{i + 1}"].Origin;
            var floor = things.Where(thing => IsUnder(thing, foot)).Select(thing => thing.Average(point => point.Y)).Where(high => high < foot.Y + 0.1f).DefaultIfEmpty(0).Max();
            if (Math.Abs(foot.Y - floor) > 0.08f)
            {
                found.Add($"{i + 1} stands at {foot.Y:0.00}, and the floor is at {floor:0.00}");
            }
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    // The body, and the open hands before it. The movement is `pray` in `art/people/moves/daily.py`.
    private static Box[] Body(Transform3D place)
    {
        var turn = place.Basis.Orthonormalized();
        Box At(Vector3 middle, Vector3 half) => new(new(turn, place.Origin + (turn * middle)), half);
        return [At(new(0, Step + 0.8f, 0), new(0.2f, 0.8f, 0.15f)), At(new(0, 1.4f, 0.22f), new(0.42f, 0.15f, 0.12f))];
    }

    private static bool IsUnder(Vector3[] face, Vector3 at)
    {
        var sides = Enumerable.Range(0, 3).Select(i => ((face[(i + 1) % 3].X - face[i].X) * (at.Z - face[i].Z)) - ((face[(i + 1) % 3].Z - face[i].Z) * (at.X - face[i].X))).ToArray();
        return sides.All(side => side > 1e-6f) || sides.All(side => side < -1e-6f);
    }
}
