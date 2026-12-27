using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Buildings;

/// <summary>
/// What the land gives to a building in its place. The click, the mayor, the words and the work of the people all ask here.
/// A building that lives from the things around it, such as a wood camp, fits everywhere: <see cref="Work.WoodNear"/> says
/// how much it finds.
/// </summary>
public static class LandGifts
{
    /// <summary>The place gives all that a building of this kind needs, at the usual speed.</summary>
    private const int Usual = 100;

    /// <summary>The rope is long, so each bucket takes more time, and the hole too.</summary>
    private const int DeepWater = 60;

    /// <summary>Why the building cannot live from this ground, or none.</summary>
    internal static Refusal Problem(World world, Land land, Building building) =>
        building.Role == Role.Water ? (WaterUnder(world, building) == WaterBelow.None ? Refusal.NoGroundWater : Refusal.None)
        : Digging.Check(world, land, building);

    /// <summary>The speed of the work here, in percent of the usual one.</summary>
    public static int Percent(World world, Building building) =>
        building.Role == Role.Water ? (WaterUnder(world, building) == WaterBelow.Near ? Usual : DeepWater)
        : building.Kind.Digs != Good.None ? Digging.Pace(world, building)
        : Usual;

    /// <summary>The work to build it here. Only a well goes down to the water.</summary>
    public static int WorkToBuild(World world, Building building) =>
        building.Role == Role.Water ? building.Kind.Work * Usual / Percent(world, building) : building.Kind.Work;

    public static WaterBelow WaterUnder(World world, Building building) => GroundWater.At(world, building.Middle);
}
