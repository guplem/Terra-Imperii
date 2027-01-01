using Godot;
using Terra.Game.Buildings;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Homes;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each person of a home has a place to sleep, and a family can sit.</summary>
public sealed class HomePlaceTests
{
    public static TheoryData<BuildingType, Civilization> AllHomes => [.. Enum.GetValues<BuildingType>().Where(type => BuildingKinds.RoleOf(type) == Role.Home)
        .SelectMany(type => Enum.GetValues<Civilization>().DistinctBy(builders => ModelNames.Of(type, builders)).Select(builders => (type, builders)))];

    [Theory]
    [MemberData(nameof(AllHomes))]
    public void Each_person_of_a_home_has_an_own_place_to_sleep(BuildingType type, Civilization builders)
    {
        var places = new ModelPlaces(new Glb(ModelNames.Of(type, builders)).Markers, Transform3D.Identity);
        var sleepers = Enumerable.Range(0, BuildingKinds.Of(type, builders).Home!.Beds).Select(number => HomePlaces.Bed(places, number).Origin).ToArray();
        for (var i = 0; i < sleepers.Length; i++)
        {
            Assert.True(sleepers[i].Y > 0, $"Sleeper {i} lies on the land.");
            Assert.All(sleepers.Skip(i + 1), other => Assert.True(sleepers[i].DistanceTo(other) > 0.4f, $"Sleeper {i} shares a place."));
        }
        Assert.NotNull(HomePlaces.Seat(places, 1));
    }

    [Theory]
    [MemberData(nameof(AllHomes))]
    public void A_whole_family_eats_at_one_time(BuildingType type, Civilization builders)
    {
        var places = new ModelPlaces(new Glb(ModelNames.Of(type, builders)).Markers, Transform3D.Identity);
        var (people, seats) = (BuildingKinds.Of(type, builders).Home!.Beds, places.Count("Seat"));
        var eaters = Enumerable.Range(0, people).Select(number => (HomePlaces.Seat(places, number) ?? HomePlaces.Standing(places, number - seats)).Origin).ToArray();
        for (var i = 0; i < eaters.Length; i++)
        {
            Assert.All(eaters.Skip(i + 1), other => Assert.True(eaters[i].DistanceTo(other) > 0.59f, $"Person {i} stands in another one: {string.Join(' ', eaters)}."));
        }
    }

    [Fact]
    public void Two_share_a_bed_and_the_others_take_the_mats()
    {
        var places = Of(("Bed1", new(1, 0.5f, 0)), ("Mat1", new(4, 0, 0)), ("Mat2", new(6, 0, 0)));
        Assert.Equal([0.75f, 1.25f, 4, 6, 4], Enumerable.Range(0, 5).Select(number => HomePlaces.Bed(places, number).Origin.X));
        Assert.Equal([0.75f, 1.25f, 0.75f], Enumerable.Range(0, 3).Select(number => HomePlaces.Bed(Of(("Bed1", new(1, 0.5f, 0))), number).Origin.X));
    }

    [Fact]
    public void A_person_stands_when_all_seats_are_taken()
    {
        var places = Of(("Seat1", new(3, 0, 0)));
        Assert.Equal(3, HomePlaces.Seat(places, 0)?.Origin.X);
        Assert.Null(HomePlaces.Seat(places, 1));
    }

    [Fact]
    public void Smoke_comes_from_its_marker_or_through_the_top_of_the_roof()
    {
        Assert.Equal(new(1, 3, 2), HomePlaces.Smoke(Of(("Smoke", new(1, 3, 2))), 5));
        Assert.Equal(new(0, 4.85f, 0), HomePlaces.Smoke(Of(), 5));
    }

    private static ModelPlaces Of(params (string Name, Vector3 Place)[] places) =>
        new(places.ToDictionary(item => item.Name, item => new Transform3D(Basis.Identity, item.Place)), Transform3D.Identity);
}
