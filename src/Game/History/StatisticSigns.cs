using Godot;
using Terra.Game.Interface;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>The picture of each statistic: a painted good when people make it, and a drawn sign for all others.</summary>
internal static class StatisticSigns
{
    /// <summary>The good on the picture, or None when it has a sign.</summary>
    public static Good GoodOf(Statistic statistic) => statistic switch
    {
        Statistic.SacksHarvested => Good.Grain,
        Statistic.WildFoodGathered => Good.Berries,
        Statistic.SacksMilled => Good.Flour,
        Statistic.LoavesBaked => Good.Bread,
        Statistic.WaterDrawn => Good.Water,
        Statistic.ClayDug => Good.Clay,
        Statistic.StonesDug => Good.Stone,
        _ => Good.None,
    };

    /// <summary>The picture in a line of words.</summary>
    public static Control Picture(IconStudio studio, Statistic statistic, float size)
    {
        var picture = GoodOf(statistic) is var good and not Good.None ? TopBar.Picture(studio.Of(good), size)
            : (Control)new Glyph(Of(statistic), size - 2, Style.SoftInk) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        picture.CustomMinimumSize = new(size, size);
        return picture;
    }

    public static Sign Of(Statistic statistic) => statistic switch
    {
        // The logs are the wood in the stores, and one tree gives many of them.
        Statistic.TreesCut => Sign.Woods,
        Statistic.StonesLaid => Sign.Home,
        Statistic.BuildingsFinished => Sign.Build,
        Statistic.LessonsGiven => Sign.Knowledge,
        Statistic.ChildrenBorn => Sign.Person,
        Statistic.PeopleArrived => Sign.People,
        Statistic.LoavesEaten => Sign.Food,
        Statistic.DealsKept => Sign.Trade,
        _ => Sign.None,
    };
}
