using System.Collections.Immutable;
using Terra.Sim.Goods;

namespace Terra.Play.Goods;

/// <summary>The signs of the top bar, in their order. A new good is in one of them with no other change.</summary>
public enum BarGroup
{
    Food,

    /// <summary>The player asks for it all the time, so it stands alone.</summary>
    Wood,

    /// <summary>It stands alone too.</summary>
    Stone,

    /// <summary>All other things to build with, and what a workshop makes something else from.</summary>
    Materials,
    Tools,
    Arms,
}

/// <summary>Which goods stand together on the screen: in the top bar, in its lists, and in the panel of a store.</summary>
public static class BarGroups
{
    private static readonly ImmutableArray<ImmutableArray<Good>> Goods =
        [.. Enum.GetValues<BarGroup>().Select(group => GoodKinds.All.Where(good => Of(good) == group).ToImmutableArray())];

    public static ImmutableArray<Good> GoodsOf(BarGroup group) => Goods[(int)group];

    public static BarGroup Of(Good good) => good switch
    {
        Good.Wood => BarGroup.Wood,
        Good.Stone => BarGroup.Stone,
        _ => GoodKinds.Of(good).Group switch
        {
            GoodGroup.Food => BarGroup.Food,
            GoodGroup.Tools => BarGroup.Tools,
            GoodGroup.Arms => BarGroup.Arms,
            _ => BarGroup.Materials,
        },
    };

    /// <summary>The sign has only this good, so it needs no list.</summary>
    public static bool IsAlone(BarGroup group) => group is BarGroup.Wood or BarGroup.Stone;
}
