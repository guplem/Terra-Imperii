using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Cities.Planning;

/// <summary>The buildings that give a people what a wish asks for. The kitchen of each people is another one.</summary>
internal static class WishTypes
{
    public static IEnumerable<BuildingType> Of(PeopleKind people, Wish wish) => wish.Want switch
    {
        Want.Building => [wish.Building],
        Want.Good => Workplaces(people, wish.Good),
        Want.Wood => [BuildingType.WoodCamp],
        Want.Water => [BuildingType.Well],
        Want.Field => [BuildingType.Farm],
        Want.Meals => people.FoodChain.TakeLast(1).Where(type => type != BuildingType.Farm),
        Want.Craft => people.FoodChain.SkipLast(1).Where(type => type != BuildingType.Farm),
        _ => Homes(people),
    };

    // A field and a camp look for their place in another way, so they have wishes of their own.
    public static IEnumerable<BuildingType> Workplaces(PeopleKind people, Good good) =>
        people.Makers(good).Where(type => type is not (BuildingType.Farm or BuildingType.WoodCamp));

    /// <summary>The workplaces of the goods that a building costs, and of the goods that those workplaces cost.</summary>
    /// <param name="people">Who builds it.</param>
    /// <param name="wanted">The building.</param>
    /// <param name="isShort">Only these goods of the building count. Without it, all do.</param>
    public static IReadOnlyList<BuildingType> ForCost(PeopleKind people, BuildingType wanted, Func<Good, bool>? isShort = null)
    {
        List<BuildingType> found = [];
        void Follow(BuildingType building, Func<Good, bool>? counts)
        {
            foreach (var type in GoodKinds.All.Where(good => people.Of(building).Cost[good] > 0 && counts?.Invoke(good) != false).SelectMany(good => Workplaces(people, good)))
            {
                if (type != wanted && !found.Contains(type))
                {
                    found.Add(type);
                    Follow(type, null);
                }
            }
        }
        Follow(wanted, isShort);
        return found;
    }

    /// <summary>The simplest home comes first.</summary>
    public static IEnumerable<BuildingType> Homes(PeopleKind people) =>
        people.Buildings.Where(type => HomeKinds.Of(type) != null).OrderBy(type => HomeKinds.Of(type)!.Comfort);
}
