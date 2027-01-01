using Terra.Play.Panels;
using Xunit;

namespace Terra.Play.Tests.Panels;

public sealed class BarZonesTests
{
    private static readonly float[] Goods = [380, 100];
    private static readonly float[] People = [200, 150, 90];

    private static BarPlaces Of(float room, float[]? left = null, float time = 300, float[]? right = null) =>
        BarZones.Of(room, left ?? Goods, time, right ?? People, 8, 28);

    [Fact]
    public void OnAWideScreenEachZoneStandsAtItsPlace()
    {
        var places = Of(1900);

        Assert.Equal([new(0, 0), new(388, 0)], places.Left);
        Assert.Equal(new(800, 0), places.Middle);
        Assert.Equal([new(1444, 0), new(1652, 0), new(1810, 0)], places.Right);
    }

    [Fact]
    public void TheTimeMovesOnlyAsFarAsTheLeftZoneReaches()
    {
        var places = Of(1280, right: [90]);

        Assert.Equal(new(516, 0), places.Middle);
        Assert.Equal(new(1190, 0), places.Right[0]);
    }

    [Fact]
    public void TheTimeMovesForTheRightZoneToo()
    {
        var places = Of(1460, right: [400, 200]);

        // The right zone begins at 852, and the time ends 28 before it.
        Assert.Equal(new(524, 0), places.Middle);
    }

    [Fact]
    public void ALongerNumberInOneZoneMovesNothingInTheOthersWhileThereIsRoom()
    {
        var before = Of(1900);
        var goods = Of(1900, left: [410, 100]);
        var people = Of(1900, right: [200, 150, 120]);

        Assert.Equal((before.Middle, before.Right[0], before.Right[2]), (goods.Middle, goods.Right[0], goods.Right[2]));
        Assert.Equal(before.Left, people.Left);
        Assert.Equal(before.Middle, people.Middle);
    }

    [Fact]
    public void ANarrowScreenPutsOnlyTheRightZoneIntoASecondRow()
    {
        var places = Of(1066);

        Assert.All(places.Left, place => Assert.Equal(0, place.Row));
        Assert.Equal(new(516, 0), places.Middle);
        Assert.Equal([new(610, 1), new(818, 1), new(976, 1)], places.Right);
    }

    [Fact]
    public void WithNoRoomBesideTheGoodsTheTimeGoesToTheSecondRowToo()
    {
        var places = Of(800);

        Assert.Equal(1, places.Middle.Row);
        Assert.True(places.Middle.X + 300 + 28 <= places.Right[0].X);
        Assert.True(places.Middle.X >= 0);
    }

    [Fact]
    public void OneRowNeedsClearRoomBetweenTwoZones()
    {
        Assert.Equal(488 + 28 + 300 + 28 + 456, BarZones.OneRow(Goods, 300, People, 8, 28));
        Assert.Equal(488 + 28 + 300, BarZones.FirstRow(Goods, 300, 8, 28));
    }
}
