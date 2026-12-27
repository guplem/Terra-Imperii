using System.Text.Json;
using Terra.Game.People;
using Terra.Sim.Citizens;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A person keeps one walk, and neighbors do not walk like copies.</summary>
public sealed class MannerTests
{
    private static readonly Dictionary<string, float> Strides = ReadStrides();

    [Fact]
    public void Women_and_men_never_have_the_same_way()
    {
        var men = Enumerable.Range(1, 500).Select(id => Manners.Of(Figure.Man, id)).ToHashSet();
        var women = Enumerable.Range(1, 500).Select(id => Manners.Of(Figure.Woman, id)).ToHashSet();
        Assert.Equal(3, men.Count);
        Assert.Equal(3, women.Count);
        Assert.Empty(men.Select(way => way.Rest).Intersect(women.Select(way => way.Rest)));
        Assert.Empty(men.Select(way => way.Walk).Intersect(women.Select(way => way.Walk)));
    }

    [Theory]
    [InlineData(Figure.Man)]
    [InlineData(Figure.Woman)]
    public void Each_walk_is_common(object figure)
    {
        var shares = Enumerable.Range(1, 900).GroupBy(id => Manners.Of((Figure)figure, id)).Select(group => group.Count());
        Assert.All(shares, count => Assert.InRange(count, 270, 330));
    }

    [Fact]
    public void Only_the_age_changes_the_way()
    {
        Assert.Equal(Manners.Of(Figure.Boy, 7), Manners.Of(Figure.Girl, 12));
        Assert.Equal(Manners.Of(Figure.OldMan, 7), Manners.Of(Figure.OldWoman, 12));
        Assert.NotEqual(Manners.Of(Figure.Boy, 7), Manners.Of(Figure.Man, 7));
        Assert.NotEqual(Manners.Of(Figure.OldMan, 7), Manners.Of(Figure.Man, 7));
    }

    // The speeds are those of the rules. A demo with slower people once hid old people with six steps in a second.
    [Theory]
    [InlineData(4, 4.25f, 5.05f)]
    [InlineData(10, 4.25f, 4.8f)]
    [InlineData(13, 4.25f, 4.8f)]
    [InlineData(25, 3.55f, 4.25f)]
    [InlineData(55, 3.05f, 3.8f)]
    [InlineData(75, 3.05f, 3.8f)]
    public void Nobody_takes_quick_little_steps(int age, float onGrass, float onRoad)
    {
        const long Now = 1_000_000_000;
        const float Road = 10 / 6f;
        var pace = Body.Pace(new Citizen(Sex.Male, Body.BornFor(age, Now), 50, 50, 50), Hands.Empty, Now) * Terra.Sim.Core.World.TicksPerSecond / 1000f;
        foreach (var isMale in new[] { true, false })
        {
            var figure = LookParts.FigureOf(isMale, age);
            var scale = LookParts.HeightOf(figure, age) / Person.ModelHeight;
            foreach (var manner in Enumerable.Range(1, 60).Select(id => Manners.Of(figure, id)).Distinct())
            {
                foreach (var walk in new[] { "Walk", "WalkTool", "CarryShoulder", "CarryArms", "Pull" })
                {
                    Assert.InRange(Steps(pace, walk), 1.5f, onGrass);
                    Assert.InRange(Steps(pace * Road, walk), 1.5f, walk[0] == 'W' ? onRoad : onRoad + 0.3f); // with a light load
                }

                float Steps(float speed, string walk)
                {
                    var (near, far) = (Strides[walk + manner.Walk], Strides["Brisk" + walk + manner.Walk]);
                    return 2 * speed / scale / float.Lerp(near, far, Manners.Hurry(speed / scale, near, far, manner.Steps));
                }
            }
        }
    }

    // The brisk walk is for a road.
    [Fact]
    public void The_walks_are_long_enough_for_grass()
    {
        foreach (var way in Manners.All)
        {
            var (age, scale) = way.Rest switch { "Child" => (10, 0.78f), "Old" => (55, 0.94f), "Woman" => (25, 0.947f), _ => (25, 1f) };
            var pace = Body.Pace(new Citizen(Sex.Male, Body.BornFor(age, 1_000_000_000), 50, 50, 50), Hands.Empty, 1_000_000_000) / 100f;
            Assert.InRange(Manners.Hurry(pace / scale, Strides["Walk" + way.Walk], Strides["BriskWalk" + way.Walk], way.Steps), 0, 0.03f);
        }
    }

    // A family or a group of workers has numbers near each other.
    [Fact]
    public void Two_people_with_near_numbers_have_another_walk_or_land_their_feet_at_other_moments()
    {
        for (var id = 1; id < 400; id++)
        {
            for (var other = id + 1; other < id + 13; other++)
            {
                var apart = MathF.Abs(Manners.FirstStep(Person.ChanceOf(id)) - Manners.FirstStep(Person.ChanceOf(other)));
                Assert.True(MathF.Min(apart, 0.5f - apart) > 0.025f || Manners.Of(Figure.Man, id) != Manners.Of(Figure.Man, other), $"{id} and {other}");
            }
        }
    }

    // The metres of one turn of each animation, from the model file.
    private static Dictionary<string, float> ReadStrides()
    {
        var clips = Glb.FactOf("People", "people", "clips");
        return JsonDocument.Parse(clips).RootElement.EnumerateObject().ToDictionary(clip => clip.Name, clip => clip.Value.GetProperty("stride").GetSingle());
    }
}
