using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// The buildings that give a people what a wish asks for, and of each role only the simplest one. The planner looks for a better
/// one. The kitchen of each people is another one.
/// </summary>
internal static class WishTypes
{
    public static IEnumerable<BuildingType> Of(PeopleKind people, Wish wish) => wish.Want switch
    {
        Want.Building => people.All(wish.Role).Where(type => wish.Keeps == GoodGroup.None ? people.Of(type).Keeps.Count == 0 : people.Of(type).Keeps.Contains(wish.Keeps)).Take(1),
        Want.Good => Workplaces(people, wish.Good),
        Want.Wood => [people.First(Role.Wood)],
        Want.Water => [people.First(Role.Water)],
        Want.Field => [people.First(Role.Farm)],
        Want.Meals => people.FoodChain.TakeLast(1).Where(role => role != Role.Farm).Select(people.First),
        Want.Craft => people.FoodChain.SkipLast(1).Where(role => role != Role.Farm).Select(people.First),
        _ => [people.First(Role.Home)],
    };

    // A field and a camp look for their place in another way, so they have wishes of their own.
    public static IEnumerable<BuildingType> Workplaces(PeopleKind people, Good good) =>
        people.Makers(good).Where(type => BuildingKinds.RoleOf(type) is not (Role.Farm or Role.Wood));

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
}
