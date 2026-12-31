using Godot;
using Terra.Game.Buildings;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each person who builds or takes down, and each who comes with goods, has an own place.</summary>
public sealed class BuilderPlaceTests
{
    // All builders, and one that the player leads.
    private const int Most = Construction.MostBuilders + 1;
    private const float Apart = 0.8f;

    // A usual body of a builder stands so far behind the place that the hammer hits.
    private static readonly Vector3 Stand = new(0, 0, -0.55f);

    // A bridge has its crew and its own animation.
    public static TheoryData<BuildingType, Civilization> AllSites => [.. Enum.GetValues<Civilization>()
        .SelectMany(builders => PeopleKinds.Of(builders).Buildings.Select(type => (type, builders)))
        .Where(item => BuildingKinds.Of(item.type, item.builders).Deck is null && HasModel(item.type, item.builders))
        .DistinctBy(item => (item.type, ModelNames.Of(item.type, item.builders)))];

    // A road is paint on the ground.
    private static bool HasModel(BuildingType type, Civilization builders)
    {
        try
        {
            return Glb.Names.Contains(ModelNames.Of(type, builders));
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    [Theory]
    [MemberData(nameof(AllSites))]
    public void Each_builder_has_an_own_place(BuildingType type, Civilization builders)
    {
        var (faces, ground, _) = Read(type, builders);
        var (places, beside) = BuilderPlaces.Of(faces, ground, 0.9f, Stand);
        var bodies = places.Select(place => place * Stand).ToArray();
        Assert.True(places.Length >= Most, $"{places.Length} places.");
        Assert.True(beside >= Construction.MostBuilders - 1, $"Only {beside} places are not at the front.");
        for (var i = 0; i < bodies.Length; i++)
        {
            for (var other = i + 1; other < bodies.Length; other++)
            {
                Assert.True(bodies[i].DistanceTo(bodies[other]) >= Apart, $"{i} and {other} stand {bodies[i].DistanceTo(bodies[other]):0.00} m apart.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllSites))]
    public void Two_who_bring_goods_do_not_stand_in_each_other(BuildingType type, Civilization builders)
    {
        var (faces, _, markers) = Read(type, builders);
        if (!markers.TryGet("Store", out var store))
        {
            return;
        }
        var places = BuilderPlaces.AtStore(faces, store.Value);
        Assert.True(places.Length >= 2, $"{places.Length} places.");
        Assert.Equal(store.Value.Origin, places[0].Origin);
        Assert.All(places.SelectMany((one, i) => places.Skip(i + 1).Select(other => one.Origin.DistanceTo(other.Origin))), far => Assert.True(far >= Apart - 0.001f));
    }

    private static (Faces Faces, Rect2 Ground, ModelPlaces Places) Read(BuildingType type, Civilization builders)
    {
        var (model, fit, ground, _) = StockPlaceTests.Read(type, builders);
        return (new([.. StockPlaceTests.Placed(model, fit, "Body").SelectMany(face => face)]), ground, new(model.Markers, fit));
    }
}
