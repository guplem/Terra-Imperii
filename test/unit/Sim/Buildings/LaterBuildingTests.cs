using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

// A player who pays for a later building always gets more. The reach is no gain here, because it only helps a wish.
public sealed class LaterBuildingTests
{
    // Each number that a player can feel. More is always better.
    private static Dictionary<string, long> Gifts(BuildingKind kind)
    {
        var gifts = new Dictionary<string, long>
        {
            ["beds"] = kind.Home?.Beds ?? 0,
            ["comfort"] = kind.Home?.Comfort ?? 0,
            ["jobs"] = kind.Jobs,
            ["room"] = kind.ShelfLimit,
            ["room for builders"] = kind.ShelfLimitOf(Good.Wood),
            ["room for its own goods"] = kind.OutputLimit,
            ["plots"] = kind.Role == Role.Farm ? kind.MostPlots : 0,
            ["ticks of a log"] = kind.LogTicks,
            ["wheels"] = kind.Deck is { TakesWheels: true } ? 1 : 0,
            ["guests"] = kind.Guests?.Places ?? 0,
            ["joy of a guest"] = kind.Guests?.Joy ?? 0,
            ["length"] = kind.Deck?.Most ?? 0,
        };
        foreach (var recipe in kind.Recipes.Where(recipe => recipe.Work > 0))
        {
            gifts[$"output of {recipe.Out}"] = 1_000_000L * recipe.Amount * Math.Max(1, kind.Jobs) / recipe.Work;
        }
        return gifts;
    }

    public static TheoryData<Civilization, BuildingType, BuildingType> Pairs()
    {
        TheoryData<Civilization, BuildingType, BuildingType> pairs = [];
        foreach (var civilization in Enum.GetValues<Civilization>())
        {
            var people = PeopleKinds.Of(civilization);
            foreach (var role in Enum.GetValues<Role>())
            {
                foreach (var later in people.All(role))
                {
                    foreach (var simple in people.Alike(later).Where(type => people.Of(type).Stage < people.Of(later).Stage))
                    {
                        pairs.Add(civilization, simple, later);
                    }
                }
            }
        }
        return pairs;
    }

    [Theory]
    [MemberData(nameof(Pairs))]
    public void A_later_building_gives_more_of_something_and_less_of_nothing(Civilization civilization, BuildingType simple, BuildingType later)
    {
        var people = PeopleKinds.Of(civilization);
        var (before, after) = (Gifts(people.Of(simple)), Gifts(people.Of(later)));
        Assert.Contains(after, gift => gift.Value > before[gift.Key]);
        Assert.DoesNotContain(after, gift => gift.Value < before[gift.Key]);
    }
}
