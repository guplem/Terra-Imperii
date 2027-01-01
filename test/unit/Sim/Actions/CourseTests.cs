using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests;

// What F3 draws: it must be the way that the rules take, and asking for it must change nothing.
public sealed class CourseTests
{
    private readonly SmallTown _town = new();

    [Theory]
    [InlineData(null)]
    [InlineData(30)]
    public void The_course_is_the_way_that_the_person_takes(int? slant)
    {
        var hut = new Building(BuildingType.Store, 18, 16, 0) { Slant = slant is { } angle ? new(angle, 0, 0) : null };
        Construction.Found(_town.World, hut, true);
        var me = _town.Person(20, 8);
        _town.Run(1);
        Assert.Equal(Refusal.None, ActionRules.Start(_town.World, me, Act.WalkTo(SmallTown.At(21, 34))));
        var before = _town.World.StateHash();
        var course = Course.Of(_town.World, new Ways(), me, 100).ToList();
        Assert.Equal(before, _town.World.StateHash());
        Assert.Equal(_town.World.Get<Position>(me), course[0]);
        Assert.Equal(SmallTown.At(21, 34), course[^1]);

        // The body comes past each corner of the course, and it is never beside it.
        var feet = new List<Position>();
        _town.Until(() =>
        {
            feet.Add(_town.World.Get<Position>(me)!);
            return !_town.World.Has<Doing>(me);
        }, 2_000);
        Assert.All(course, corner => Assert.Contains(feet, at => Reach.Near(at, corner, 700)));
    }

    [Fact]
    public void Nobody_who_stands_has_a_course() => Assert.Empty(Course.Of(_town.World, new Ways(), _town.Person(20, 8), 100));

    [Fact]
    public void The_shelter_has_a_back_and_an_open_front()
    {
        var shelter = _town.Building(BuildingType.Shelter, 20, 20);
        var building = _town.World.Get<Building>(shelter)!;
        var parts = Stride.SolidParts(_town.World, shelter, building).ToList();
        bool IsSolid(int aside, int ahead) => building.Walls.Out(aside, ahead) is var at
            && parts.Any(part => at.X >= part.Min(corner => corner.X) && at.X <= part.Max(corner => corner.X) && at.Z >= part.Min(corner => corner.Z) && at.Z <= part.Max(corner => corner.Z));
        var deep = building.Walls.HalfDeep;
        Assert.True(IsSolid(0, 1_000 - deep));
        Assert.False(IsSolid(0, 4_300 - deep));
        Assert.False(IsSolid(0, 3_000 - deep));

        // The stakes of a site stop nobody.
        var site = _town.Site(BuildingType.Shelter, 40, 40);
        Assert.Empty(Stride.SolidParts(_town.World, site, _town.World.Get<Building>(site)!));
    }

    [Fact]
    public void A_trunk_stops_a_body_as_far_as_it_is_wide()
    {
        _town.Tree(20, 20);
        var (at, circle) = Assert.Single(Stride.SolidTrunks(_town.World));
        var wide = circle().Max(corner => corner.Z) - at.Z;
        var me = _town.Puppet(20, 21);
        var end = Stride.Slide(_town.World, new Ways(), me, new(at.X, at.Z + wide + 100), new(at.X, at.Z + 10));
        Assert.InRange(end.Z - at.Z, wide - 2, wide + 100);
    }
}
