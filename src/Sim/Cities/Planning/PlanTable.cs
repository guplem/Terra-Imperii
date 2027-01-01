using Terra.Sim.Buildings;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;

namespace Terra.Sim.Cities.Planning;

/// <summary>The wishes of a small town that wants to live well. All tables have the same rows. Only some numbers differ.</summary>
internal static class PlanTable
{
    /// <summary>First a safe life, and the temple and the market when the town has a good size.</summary>
    public static IReadOnlyList<Wish> Usual { get; } = Of(comfort: 50, comfortFrom: 30, moreWood: 50, schoolFrom: 20);

    /// <summary>Comfort comes late.</summary>
    public static IReadOnlyList<Wish> Simple { get; } = Of(comfort: 50, comfortFrom: 40, moreWood: 50, schoolFrom: 25);

    /// <summary>Comfort comes early, because new families like a happy city. A second camp waits, because its people can build. The school comes early, because its lessons take years.</summary>
    public static IReadOnlyList<Wish> Early { get; } = Of(comfort: 70, comfortFrom: 25, moreWood: 80, schoolFrom: 12);

    /// <summary>The same for a city that climbs, and so for the two others.</summary>
    public static IReadOnlyList<Wish> UsualClimb { get; } = [.. Usual, BetterHome(30)];

    public static IReadOnlyList<Wish> SimpleClimb { get; } = [.. Simple, BetterHome(40)];

    public static IReadOnlyList<Wish> EarlyClimb { get; } = [.. Early, BetterHome(20)];

    // It comes just after the beds for new families. A proud city wants to show good houses.
    private static Wish BetterHome(int from) => new(Want.BetterHome, 34) { From = from, Taste = Trait.Proud };

    private static IReadOnlyList<Wish> Of(int comfort, int comfortFrom, int moreWood, int schoolFrom) =>
    [
        new(Want.Wood, 40) { First = 100, Fear = Fear.Cold, FearPoints = 60, PeopleForOne = 45, MoreFrom = moreWood },
        new(Want.Wood, 45) { Fear = Fear.BareForest, FearPoints = 60, PeopleForOne = 45, MoreFrom = 50 },
        new(Want.Water, 45) { First = 60, Fear = Fear.FarWater, FearPoints = 20, PeopleForOne = 30 },
        new(Want.Field, 60) { First = 80, Fear = Fear.Hunger, FearPoints = 60, PeopleForOne = 16, Taste = Trait.Careful },
        new(Want.Craft, 65) { First = 50, Fear = Fear.Hunger, FearPoints = 20, PeopleForOne = 90 },
        new(Want.Meals, 64) { First = 50, Fear = Fear.Hunger, FearPoints = 20, PeopleForOne = 45 },
        new(Good.Stone, 50) { Fear = Fear.NoStone, FearPoints = 40, Taste = Trait.Greedy },
        new(Want.Beds, 35) { Fear = Fear.FullHomes, FearPoints = 40 },
        new(Role.Store, 45) { PeopleForOne = 45, Taste = Trait.Greedy },
        new(Role.Store, 44) { Keeps = GoodGroup.Building, From = 18, PeopleForOne = 90, Taste = Trait.Greedy },
        new(Role.Store, 43) { Keeps = GoodGroup.Food, From = 30, PeopleForOne = 90, Taste = Trait.Careful },
        new(Role.Store, 21) { Keeps = GoodGroup.Arms, From = 40, After = Role.Training }, // Without soldiers, it would only cost.
        new(Role.Market, comfort) { From = comfortFrom, Taste = Trait.Open },
        new(Role.Temple, comfort - 2) { From = comfortFrom, Taste = Trait.Proud },
        new(Role.School, 47) { From = schoolFrom },
        new(Role.Tools, 46) { From = 16 },
        new(Role.Square, 48) { From = 10, Taste = Trait.Open },
        new(Role.Gather, 66), // It brings the straw of the huts. Only a people with such huts has it.
        new(Role.Hunt, 30) { From = 26 }, // Meat is a second food, so it comes after the fields and the mill.
        new(Good.Pot, 24) { From = 40 },
        new(Good.Clothes, 22) { From = 55 },
        new(Good.Bricks, 26) { From = 30, First = 50 }, // The houses of brick have no wish of their own: they take the place of the older ones.
        new(Role.Stable, 20) { From = 60 },
        new(Good.Metal, 18) { From = 50 }, // The smithy takes the place of the tool bench then.
    ];
}
