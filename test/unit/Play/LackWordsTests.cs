using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class LackWordsTests
{
    private static readonly Texts Texts = Texts.Load("en");
    private readonly SmallTown _town = new();

    // The watch counts from its first look.
    private LackSign[] SignsAfter(int ticks)
    {
        LackWords.Signs(_town.World, Texts);
        _town.Run(ticks);
        return [.. LackWords.Signs(_town.World, Texts)];
    }

    [Fact]
    public void ASignComesAfterAQuarterDayAndGoesWithTheGrain()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        Assert.Empty(SignsAfter(100));
        var sign = Assert.Single(SignsAfter(Calendar.TicksPerDay / 4));
        Assert.Equal((mill.Id, Good.Grain), (sign.Place, sign.Good));
        Assert.Equal("Missing grain. You do not have enough", sign.Tip);
        _town.World.Set(mill, new Stock(Amounts.Of((Good.Grain, 3))));
        Assert.Empty(LackWords.Signs(_town.World, Texts));
    }

    [Fact]
    public void NearPlacesShareASignAndOneRow()
    {
        _town.Building(BuildingType.Mill, 10, 10);
        _town.Building(BuildingType.Mill, 17, 10);
        Assert.Single(SignsAfter(Calendar.TicksPerDay / 4));
        _town.Run(90 * World.TicksPerSecond);
        var row = Assert.Single(LackWords.Notices(_town.World, Texts));
        Assert.Equal("Missing grain: 2 places wait", row.Line);
        Assert.True(row.IsLack);
    }
}
