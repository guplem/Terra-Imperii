using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Work;
using Terra.Sim.Water;

namespace Terra.Play.Words;

/// <summary>What the land gives to a building in its place, in one short line.</summary>
/// <param name="Text">The line.</param>
/// <param name="IsGood">There is no better kind of ground for this building.</param>
public sealed record LandWord(string Text, bool IsGood)
{
    // In percent of the usual speed.
    private const int GoodPace = 90;

    /// <summary>The panel of this building can have such a line.</summary>
    public static bool HasOne(World world, Building building) =>
        building.Role == Role.Wood || (building.Role == Role.Water && GroundWater.Of(world) is not null) || building.Kind.Digs != Sim.Goods.Good.None;

    /// <summary>For the panel. A good well and a good camp say nothing there, and the state of a camp already tells that all trees are gone.</summary>
    public static LandWord? OfBuilding(World world, Texts texts, Building building, WoodAnswers wood, Entity self) =>
        building.Role == Role.Wood && wood.Of(world, building, self).IsEmpty ? null
        : Of(world, texts, building, wood, self) is { } word && (!word.IsGood || building.Role is not (Role.Wood or Role.Water)) ? word : null;

    /// <summary>For a plan and for a building, or null when each place is equal for it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The language of the player.</param>
    /// <param name="building">The plan or the building.</param>
    /// <param name="wood">Counts the trees.</param>
    /// <param name="self">The entity of a building that stands already.</param>
    public static LandWord? Of(World world, Texts texts, Building building, WoodAnswers wood, Entity self = default) => building.Role switch
    {
        Role.Water when GroundWater.Of(world) is null => null,
        Role.Water => LandGifts.WaterUnder(world, building) == WaterBelow.Near ? new(texts["land.water-near"], true) : new(texts["land.water-deep"], false),
        Role.Wood => OfWood(texts, wood.Of(world, building, self)),
        Role.Gather => WildWords.KnowsSomeNear(world, building.Entrance.Center) ? null : new(texts["land.wild-none"], false),
        _ => DigWords.Ground(world, texts, building) is { } ground ? new(ground, LandGifts.Percent(world, building) >= GoodPace) : null,
    };

    private static LandWord OfWood(Texts texts, WoodSupply wood) => wood switch
    {
        { IsEmpty: true } => new(texts["land.wood-none"], false),
        { IsGood: true } => new(texts["land.wood-good"], true),
        { IsLasting: true } => new(texts["land.wood-far"], false),
        { Tenths: < 10 } => new(texts["land.wood-least"], false),
        _ => new(texts["land.wood-few", texts["dig.years", (wood.Tenths + 5) / 10]], false),
    };
}
