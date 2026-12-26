using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// The panel of a person shows only what is wrong, and never more than two lines of it.
public sealed class PersonTroubleTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    [Fact]
    public void What_is_good_stays_behind_the_arrow_and_the_worst_comes_first()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        var me = _town.Person(10, 10);
        _town.World.Set(me, Needs.Fresh);
        string[] Words() => [.. PersonTroubles.Of(_town.World, English, me.Id).Select(trouble => trouble.Words)];
        Assert.Equal(["Has no home"], Words());

        _town.World.Set(me, new Resident(hut.Id));
        _town.World.Set(me, new Mood(5, new([new(MoodCause.Bread, 10), new(MoodCause.Porridge, -5)])));
        Assert.Equal(["Eats only porridge"], Words());

        _town.World.Set(me, new Mood(-20, new([new(MoodCause.Porridge, -5), new(MoodCause.Hungry, -20), new(MoodCause.WaterFar, -10)]), LowSince: 0));
        Assert.Equal(["Thinks of leaving", "Is hungry"], Words());
        Assert.Contains("Goes away with the family", PersonTroubles.Of(_town.World, English, me.Id)[0].More, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bad_health_is_said_once()
    {
        var me = _town.Person(10, 10);
        _town.World.Set(me, new Resident(_town.Building(BuildingType.Hut, 20, 20).Id));
        _town.World.Set(me, Needs.Fresh with { Health = 300 });
        _town.World.Set(me, new Mood(-9, new([new(MoodCause.Ill, -9)])));
        var trouble = Assert.Single(PersonTroubles.Of(_town.World, English, me.Id));
        Assert.Equal(("The health is bad: 30 %", true), (trouble.Words, trouble.IsDanger));
    }
}
