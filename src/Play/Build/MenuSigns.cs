using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Wilds;

namespace Terra.Play.Build;

/// <summary>
/// The sign on the button of a building: what it gives. A good comes from the work in the building, and the rest from its
/// role. So a new building of an old kind has its sign at once.
/// </summary>
public static class MenuSigns
{
    /// <summary>The good or the sign, with no words.</summary>
    public static CardItem Of(World world, Design design)
    {
        var kind = BuildMenu.KindOf(world, design);
        var good = kind.Recipes is [var first, ..] ? first.Out : kind.Role == Role.Gather ? WildKinds.Goods[0] : kind.Keeps is [var group, ..] ? Of(group) : kind.Gathers;
        return new("") { Good = good, Sign = good == Good.None ? Of(kind.Role) : CardSign.None };
    }

    // The sign of a special store is its most important good.
    private static Good Of(GoodGroup group) => group switch
    {
        GoodGroup.Food => Good.Grain,
        GoodGroup.Building => Good.Wood,
        GoodGroup.Tools => Good.Shield,
        _ => Good.None,
    };

    private static CardSign Of(Role role) => role switch
    {
        Role.Home => CardSign.Bed,
        Role.Store => CardSign.Store,
        Role.School => CardSign.Knowledge,
        Role.Temple or Role.Market => CardSign.Mood,
        Role.Road => CardSign.Road,
        Role.Bridge => CardSign.Bridge,
        Role.Stable => CardSign.Animals,
        Role.Square => CardSign.Deal,

        // Not a drop: nobody drinks from it.
        Role.Canal => CardSign.Canal,
        _ => CardSign.None,
    };
}
