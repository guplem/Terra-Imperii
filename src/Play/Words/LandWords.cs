using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Herding;
using Terra.Sim.Paths;
using Terra.Sim.Work;
using Terra.Sim.Water;

namespace Terra.Play.Words;

/// <summary>What the land gives to a building in its place, in one short line.</summary>
/// <param name="Text">The line.</param>
/// <param name="IsGood">There is no better kind of ground for this building.</param>
/// <param name="Brief">The same in at most four words, for a panel and for the pointer.</param>
public sealed record LandWord(string Text, bool IsGood, string Brief)
{
    // In percent of the usual speed.
    private const int GoodPace = 90;

    /// <summary>The panel of this building can have such a line.</summary>
    public static bool HasOne(World world, Building building) =>
        building.Role is Role.Wood or Role.Hunt || (building.Role == Role.Water && GroundWater.Of(world) is not null) || building.Kind.Digs != Sim.Goods.Good.None;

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
    /// <param name="wild">Finds what people gather.</param>
    public static LandWord? Of(World world, Texts texts, Building building, WoodAnswers wood, Entity self = default, WildAnswers? wild = null) => building.Role switch
    {
        Role.Water when GroundWater.Of(world) is null => null,
        Role.Water => LandGifts.WaterUnder(world, building) == WaterBelow.Near ? new(texts["land.water-near"], true, texts["land.water-near.brief"]) : new(texts["land.water-deep"], false, texts["land.water-deep.brief"]),
        Role.Wood => OfWood(texts, wood.Of(world, building, self)),
        Role.Gather => OfGather(world, texts, building, wild ?? new(), self),
        Role.Herd => OfGrazing(world, texts, building),
        Role.Hunt => HuntWords.Land(world, texts, building),
        _ => DigWords.Ground(world, texts, building) is { } ground ? new(ground.Text, LandGifts.Percent(world, building) >= GoodPace, ground.Brief) : null,
    };

    private static LandWord OfGather(World world, Texts texts, Building camp, WildAnswers wild, Entity self) =>
        WildWords.Land(texts, wild.Of(world, camp, self), wild.Lacking(world));

    private static LandWord OfGrazing(World world, Texts texts, Building fold)
    {
        var (grass, water) = new Pastures(new Ways()).Around(world, fold, Ownership.FirstCity);
        var key = !grass ? "land.grass-none" : water ? "land.grazing" : "land.grazing-dry";
        return new(texts[key], grass && water, texts[$"{key}.brief"]);
    }

    private static LandWord OfWood(Texts texts, WoodSupply wood) => wood switch
    {
        { IsEmpty: true } => new(texts["land.wood-none"], false, texts["land.wood-none.brief"]),
        { IsGood: true } => new(texts["land.wood-good"], true, texts["land.wood-good.brief"]),
        { IsLasting: true } => new(texts["land.wood-far"], false, texts["land.wood-far.brief"]),
        { Tenths: < 10 } => new(texts["land.wood-least"], false, texts["land.wood-least.brief"]),
        _ => new(texts["land.wood-few", texts["dig.years", (wood.Tenths + 5) / 10]], false, texts["land.wood-few.brief"]),
    };
}
